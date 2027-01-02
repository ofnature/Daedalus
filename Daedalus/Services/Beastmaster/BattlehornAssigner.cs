using System;
using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;

namespace Daedalus.Services.Beastmaster;

public interface IBattlehornGame
{
    /// <summary>The three horns as Bestiary numbers (0 = empty), or null when unreadable.</summary>
    int[]? ReadHorns();

    /// <summary>The Master's Bestiary window (XBMMonsterNotebook) is open.</summary>
    bool IsBestiaryOpen();

    /// <summary>Fires the Bestiary's own callback with two Int values.</summary>
    bool FireBestiary(int command, int value);

    /// <summary>Empty when no context menu is open.</summary>
    IReadOnlyList<string> ContextMenuEntries();

    bool PickContextMenu(int index);

    /// <summary>Opens the Master's Bestiary as its Character menu entry does.</summary>
    bool OpenBestiary();

    void CloseBestiary();
}

/// <summary>
/// Puts a team's beasts on the Battlehorns through the Master's Bestiary, one horn at a time:
/// turn to the beast's page (<c>3, page</c>), right-click its tile (<c>8, tile</c>), pick
/// "Assign to First / Second / Third Battlehorn", then read the horn back about a second later,
/// since the assignment round-trips the server.
///
/// <para>
/// Out of combat only. On a mismatch it opens the Bestiary once, assigns and closes it. If the
/// player closes it part-way or a step fails, it does not open it again until the horns have
/// matched once or the team changes. The player opening it by hand always runs it.
/// </para>
///
/// <para>
/// Picking the horn a beast is already on frees it, so a horn that already holds the wanted beast
/// is never touched. A failed step stops the assigner for that team until the Bestiary is reopened;
/// the usual cause is the Bestiary's filter or sort moving tiles out of number order. A failed
/// Bestiary is left open so the player sees why.
/// </para>
/// </summary>
public sealed class BattlehornAssigner
{
    public const int PerPage = 25;
    public const double PageTurnSeconds = 0.3;
    public const double MenuTimeoutSeconds = 3;
    public const double ConfirmSeconds = 1;
    public const double OpenTimeoutSeconds = 3;

    /// <summary>How often to look for a mismatch while the Bestiary is closed.</summary>
    public const double ClosedCheckSeconds = 1;

    public const int MaxAssignmentsPerOpening = 6;

    private static readonly string[] HornNames = ["first", "second", "third"];

    /// <summary>Last message, for the settings window. Static because the rotation owns the assigner.</summary>
    public static string Status { get; private set; } = "Waiting — the horns are set out of combat.";

    public string Message { get; private set; } = Status;

    private enum Stage { Idle, TurningPage, MenuRequested, Picked }

    private readonly IBattlehornGame _game;
    private readonly bool _oneShot;
    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    // One-shot mode: the request finished; nothing more until Restart().
    private bool _done;

    private Stage _stage = Stage.Idle;
    private DateTime _since;
    private int _slot = -1;
    private int _row;
    private int _assignments;
    private string? _stoppedFor;
    private bool _wasOpen;

    // The team the Bestiary was already opened for, cleared once the horns match.
    private string? _openedFor;
    private bool _weOpened;
    private DateTime _openRequestedAt = DateTime.MinValue;
    private DateTime _nextClosedCheck = DateTime.MinValue;

    /// <param name="oneShot">
    /// Carry out one request, then stop until <see cref="Restart"/>, and do not write
    /// <see cref="Status"/>. Used by the hand-picked horn setter.
    /// </param>
    public BattlehornAssigner(IBattlehornGame game, bool oneShot = false)
    {
        _game = game;
        _oneShot = oneShot;

        // Idle until Restart: with no request, a live one-shot would open the Bestiary to load captures.
        _done = oneShot;
    }

    public bool Busy => _oneShot && !_done;

    /// <summary>Starts a fresh request, forgetting earlier failures.</summary>
    public void Restart()
    {
        _done = false;
        _stoppedFor = null;
        _openedFor = null;
        _assignments = 0;
        _openRequestedAt = DateTime.MinValue;
        _nextClosedCheck = DateTime.MinValue;
    }

    /// <summary>The first horn whose wanted beast (non-zero) is not on it; null when all match.</summary>
    public static (int Slot, int Row)? NextStep(IReadOnlyList<int> wanted, IReadOnlyList<int> horns)
    {
        for (var slot = 0; slot < 3 && slot < wanted.Count && slot < horns.Count; slot++)
            if (wanted[slot] != 0 && horns[slot] != wanted[slot])
                return (slot, wanted[slot]);
        return null;
    }

    /// <summary>
    /// <paramref name="allowed"/> is false in combat or with the feature off.
    /// <paramref name="wantedSource"/> gives the Bestiary number per horn (0 = leave alone), or null
    /// while the captured list has not loaded; opening the Bestiary loads it.
    /// </summary>
    public void Tick(Func<int[]?> wantedSource, bool allowed)
    {
        if (_oneShot && _done)
            return;
        if (_oneShot && wantedSource() == null)
        {
            _done = true;
            return;
        }

        var open = _game.IsBestiaryOpen();
        if (!allowed)
        {
            if (_stage != Stage.Idle)
                Stop("Stopped: combat started or auto-set was turned off.");
            _wasOpen = open;
            _weOpened &= open;
            _openRequestedAt = DateTime.MinValue;
            return;
        }

        if (!open)
        {
            var inFlight = _stage != Stage.Idle;
            if (inFlight)
                Stop("Stopped: the Bestiary was closed.");
            if (_oneShot && inFlight)
            {
                _done = true;
                _wasOpen = false;
                _weOpened = false;
                return;
            }
            if (_wasOpen)
            {
                // Closing the Bestiary is the retry.
                _stoppedFor = null;
                _assignments = 0;
                _weOpened = false;

                // Closed part-way with the horns still off: do not reopen it for this team.
                if (!_oneShot && wantedSource() is { } w && _game.ReadHorns() is { } h && NextStep(w, h) != null)
                    _openedFor = string.Join(",", w);
            }
            _wasOpen = false;
            TryOpen(wantedSource);
            return;
        }
        _wasOpen = true;
        _openRequestedAt = DateTime.MinValue;

        var wanted = wantedSource();
        if (wanted == null)
            return; // the captured list is still loading
        var key = string.Join(",", wanted);
        if (_stoppedFor == key)
            return;
        if (_stoppedFor != null)
        {
            _stoppedFor = null;
            _assignments = 0;
        }

        var elapsed = (UtcNow() - _since).TotalSeconds;
        switch (_stage)
        {
            case Stage.Idle:
                StartNext(wanted, key);
                break;

            case Stage.TurningPage when elapsed >= PageTurnSeconds:
                if (!_game.FireBestiary(8, (_row - 1) % PerPage))
                {
                    Fail(key, "The Bestiary did not take the right-click.");
                    return;
                }
                Enter(Stage.MenuRequested);
                break;

            case Stage.MenuRequested:
                var menu = _game.ContextMenuEntries();
                if (menu.Count > _slot && menu[_slot].Contains("Battlehorn", StringComparison.OrdinalIgnoreCase))
                {
                    _game.PickContextMenu(_slot);
                    Enter(Stage.Picked);
                }
                else if (menu.Count > 0)
                    Fail(key, $"The menu for {Name(_row)} did not offer the {HornNames[_slot]} battlehorn "
                              + $"([{string.Join(" | ", menu)}]). Is {Name(_row)} captured?");
                else if (elapsed >= MenuTimeoutSeconds)
                    Fail(key, $"No menu opened for {Name(_row)} — not captured yet?");
                break;

            case Stage.Picked when elapsed >= ConfirmSeconds:
                var horns = _game.ReadHorns();
                if (horns != null && horns[_slot] == _row)
                {
                    _assignments++;
                    Say($"{Name(_row)} is on the {HornNames[_slot]} battlehorn.");
                    _stage = Stage.Idle;
                }
                else
                {
                    var got = horns == null ? "unreadable" : horns[_slot] == 0 ? "empty" : Name(horns[_slot]);
                    Fail(key, $"{Name(_row)} did not land on the {HornNames[_slot]} battlehorn (it holds {got}). "
                              + "Clear the Bestiary's filter and sort, then reopen it.");
                }
                break;
        }
    }

    private void StartNext(int[] wanted, string key)
    {
        var horns = _game.ReadHorns();
        if (horns == null)
            return;

        if (NextStep(wanted, horns) is not { } step)
        {
            Say(wanted.All(w => w == 0)
                ? "None of this team's beasts are captured yet."
                : "Battlehorns match the team.");
            _openedFor = null;
            _done = true;
            if (_weOpened)
            {
                _weOpened = false;
                _game.CloseBestiary();
            }
            return;
        }

        if (_assignments >= MaxAssignmentsPerOpening)
        {
            Fail(key, "Gave up after several assignments without the horns matching. Reopen the Bestiary to retry.");
            return;
        }

        _slot = step.Slot;
        _row = step.Row;
        if (!_game.FireBestiary(3, (_row - 1) / PerPage))
        {
            Fail(key, "The Bestiary did not take the page turn.");
            return;
        }
        Say($"Assigning {Name(_row)} to the {HornNames[_slot]} battlehorn…");
        Enter(Stage.TurningPage);
    }

    private void TryOpen(Func<int[]?> wantedSource)
    {
        var now = UtcNow();
        if (_openRequestedAt != DateTime.MinValue)
        {
            if ((now - _openRequestedAt).TotalSeconds >= OpenTimeoutSeconds)
            {
                _openRequestedAt = DateTime.MinValue;
                _weOpened = false;
                _done = true;
                Say("Could not open the Master's Bestiary. Open it from the Character menu and the horns are set.");
            }
            return;
        }

        if (now < _nextClosedCheck)
            return;
        _nextClosedCheck = now.AddSeconds(ClosedCheckSeconds);

        // Unknown captures also open it, since opening is what loads the list.
        var wanted = wantedSource();
        var key = wanted == null ? "?" : string.Join(",", wanted);
        if (key == _openedFor)
        {
            if (_oneShot)
            {
                _done = true;
                Say("Stopped: the Bestiary was closed.");
            }
            return;
        }
        if (wanted != null)
        {
            if (_game.ReadHorns() is not { } horns)
                return;
            if (NextStep(wanted, horns) == null)
            {
                if (_oneShot)
                {
                    _done = true;
                    Say("Already on that horn.");
                }
                return;
            }
        }

        _openedFor = key;
        if (!_game.OpenBestiary())
        {
            _done = true;
            Say("Could not open the Master's Bestiary. Open it from the Character menu and the horns are set.");
            return;
        }
        _weOpened = true;
        _openRequestedAt = now;
        Say("Opening the Master's Bestiary to set the horns…");
    }

    private void Enter(Stage stage)
    {
        _stage = stage;
        _since = UtcNow();
    }

    private void Fail(string key, string why)
    {
        _stoppedFor = key;
        _done = true;
        Stop(why);
    }

    private void Stop(string why)
    {
        Say(why);
        _stage = Stage.Idle;
        _slot = -1;
    }

    private void Say(string message)
    {
        Message = message;
        if (!_oneShot)
            Status = message;
    }

    private static string Name(int row) => BstFamiliars.ByBestiaryNo((uint)row)?.Name ?? $"beast #{row}";
}

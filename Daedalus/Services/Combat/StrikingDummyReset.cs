using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Ipc;

namespace Daedalus.Services.Combat;

/// <summary>
/// Ends a fight on a striking dummy with the "Reset Striking Dummy Enmity" command, which clears enmity toward this
/// character only. The rotation, lingering DoTs and pets pull the dummy back in, so the rotation is held, the reset and
/// companion orders are resent while in combat, and the hold ends after <see cref="QuietNeeded"/> out of combat.
/// </summary>
public sealed class StrikingDummyReset
{
    /// <summary>ExecuteCommand 319 with the dummy's entity id (<c>ResetStrikingDummy</c> in OmenTools).</summary>
    public const int ResetStrikingDummyCommand = 319;

    public const float Range = 50f;

    /// <summary>PetAction 2. A Beastmaster familiar does not obey it.</summary>
    public const uint PetHeel = 2;

    /// <summary>PetAction 1, the fallback when Heel is not obeyed.</summary>
    public const uint PetAway = 1;

    /// <summary>BuddyAction 2; the chocobo stays summoned.</summary>
    public const uint ChocoboWithdraw = 2;

    public static readonly TimeSpan QuietNeeded = TimeSpan.FromSeconds(2);

    public static readonly TimeSpan ResendEvery = TimeSpan.FromSeconds(1.5);

    public static readonly TimeSpan AwayAfter = TimeSpan.FromSeconds(4);

    public static readonly TimeSpan MaxHold = TimeSpan.FromSeconds(30);

    private readonly IObjectTable _objects;
    private readonly ITargetManager _targets;
    private readonly Action<string> _log;
    private DateTime? _holdStartUtc;
    private DateTime _lastSentUtc;
    private DateTime? _quietSinceUtc;
    private bool _awaySent;
    private int _rounds;

    internal Func<int, int, bool> ExecuteCommand { get; set; } =
        (command, param1) => FFXIVClientStructs.FFXIV.Client.Game.GameMain.ExecuteCommand(command, param1);

    internal Func<FFXIVClientStructs.FFXIV.Client.Game.ActionType, uint, bool> UseCommand { get; set; } = UseCommandInGame;

    private static unsafe bool UseCommandInGame(FFXIVClientStructs.FFXIV.Client.Game.ActionType type, uint id)
    {
        var am = FFXIVClientStructs.FFXIV.Client.Game.ActionManager.Instance();
        return am != null && am->UseAction(type, id);
    }

    public StrikingDummyReset(IObjectTable objects, ITargetManager targets, Action<string> log)
    {
        _objects = objects;
        _targets = targets;
        _log = log;
    }

    public readonly record struct Candidate(uint EntityId, uint NameId, float Distance);

    /// <param name="Kind">BattleNpcSubKind.</param>
    public readonly record struct Companion(uint OwnerId, byte Kind);

    public readonly record struct HoldStep(bool Release, bool Resend, bool SendAway);

    /// <summary>The rotation does nothing while true.</summary>
    public bool Holding => _holdStartUtc.HasValue;

    /// <summary>Nearest first.</summary>
    public static IReadOnlyList<uint> Select(IEnumerable<Candidate> nearby) =>
        nearby.Where(c => RsrCompatIpc.IsTrainingDummy(c.NameId) && c.Distance <= Range && c.EntityId != 0)
              .OrderBy(c => c.Distance)
              .Select(c => c.EntityId)
              .ToList();

    /// <summary>Pet is BattleNpcSubKind 2, chocobo is Buddy (3).</summary>
    public static (bool Pet, bool Chocobo) Companions(IEnumerable<Companion> objects, uint playerId)
    {
        var mine = objects.Where(o => o.OwnerId == playerId && playerId != 0).ToList();
        return (mine.Any(o => o.Kind == (byte)Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Pet),
                mine.Any(o => o.Kind == (byte)Dalamud.Game.ClientState.Objects.Enums.BattleNpcSubKind.Buddy));
    }

    /// <param name="quietFor">Unbroken time out of combat; null while in combat.</param>
    public static HoldStep Decide(TimeSpan sinceStart, TimeSpan? quietFor, TimeSpan sinceSent, bool petOut, bool awaySent)
    {
        if (quietFor >= QuietNeeded || sinceStart >= MaxHold)
            return new HoldStep(Release: true, Resend: false, SendAway: false);

        var inCombat = quietFor == null;
        return new HoldStep(
            Release: false,
            Resend: inCombat && sinceSent >= ResendEvery,
            SendAway: inCombat && petOut && !awaySent && sinceStart >= AwayAfter);
    }

    public bool DummyTargeted() => _targets.Target is IBattleNpc npc && RsrCompatIpc.IsTrainingDummy(npc.NameId);

    /// <summary>In combat the target may have been dropped, so any dummy in range counts.</summary>
    public bool ShouldShowButton(bool inCombat) => Holding || DummyTargeted() || (inCombat && DummiesInRange().Count > 0);

    /// <summary>Returns how many dummies were reset. Framework thread only.</summary>
    public int Reset()
    {
        if (_objects.LocalPlayer == null)
            return 0;

        var ids = DummiesInRange();
        if (ids.Count == 0)
        {
            _log("Striking dummy: none within range to reset.");
            return 0;
        }

        var now = DateTime.UtcNow;
        _holdStartUtc = now;
        _quietSinceUtc = null;
        _awaySent = false;
        _rounds = 0;

        var (reset, note) = SendRound(ids, now);
        _log($"Striking dummy: reset enmity on {reset} of {ids.Count} dummy(s) in range{note}; rotation held until combat ends.");
        return reset;
    }

    public void Update(bool inCombat)
    {
        if (_holdStartUtc is not { } start)
            return;

        var now = DateTime.UtcNow;
        if (inCombat)
            _quietSinceUtc = null;
        else
            _quietSinceUtc ??= now;

        var petOut = OwnCompanions().Pet;
        var step = Decide(now - start, _quietSinceUtc is { } q ? now - q : null, now - _lastSentUtc, petOut, _awaySent);

        if (step.Release)
        {
            _holdStartUtc = null;
            _log(_quietSinceUtc != null
                ? $"Striking dummy: out of combat - rotation released after {(now - start).TotalSeconds:0.0}s and {_rounds} round(s)."
                : $"Striking dummy: still in combat after {MaxHold.TotalSeconds:0}s and {_rounds} round(s) - rotation released anyway.");
            return;
        }

        if (step.SendAway)
        {
            _awaySent = true;
            var sent = UseCommand(FFXIVClientStructs.FFXIV.Client.Game.ActionType.PetAction, PetAway);
            _log(sent
                ? "Striking dummy: pet still out and fighting - sent Away."
                : "Striking dummy: pet still out and fighting - Away was refused.");
        }

        if (step.Resend)
        {
            var (reset, note) = SendRound(DummiesInRange(), now);
            _log($"Striking dummy: still in combat - round {_rounds}: reset {reset}{note}.");
        }
    }

    private (int Reset, string Note) SendRound(IReadOnlyList<uint> ids, DateTime now)
    {
        _lastSentUtc = now;
        _rounds++;

        var reset = 0;
        foreach (var id in ids)
        {
            if (ExecuteCommand(ResetStrikingDummyCommand, unchecked((int)id)))
                reset++;
        }

        if (DummyTargeted())
            _targets.Target = null;

        var (hasPet, hasChocobo) = OwnCompanions();
        var note = "";
        if (hasPet)
            note += UseCommand(FFXIVClientStructs.FFXIV.Client.Game.ActionType.PetAction, PetHeel) ? ", pet told to heel" : ", pet heel refused";
        if (hasChocobo)
            note += UseCommand(FFXIVClientStructs.FFXIV.Client.Game.ActionType.BuddyAction, ChocoboWithdraw) ? ", chocobo withdrawn" : ", chocobo withdraw refused";
        return (reset, note);
    }

    private (bool Pet, bool Chocobo) OwnCompanions()
    {
        var player = _objects.LocalPlayer;
        return player == null
            ? (false, false)
            : Companions(_objects.OfType<IBattleNpc>().Select(o => new Companion(o.OwnerId, (byte)o.BattleNpcKind)), player.EntityId);
    }

    private IReadOnlyList<uint> DummiesInRange()
    {
        var player = _objects.LocalPlayer;
        if (player == null)
            return [];

        return Select(_objects
            .OfType<IBattleNpc>()
            .Select(o => new Candidate(o.EntityId, o.NameId, System.Numerics.Vector3.Distance(o.Position, player.Position))));
    }
}

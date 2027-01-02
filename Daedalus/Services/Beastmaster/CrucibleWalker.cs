using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Daedalus.Data;
using Daedalus.Services.Positional.Navigation;
using Dalamud.Game.ClientState.Objects.SubKinds;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// Walks the Crucible board from space to space; a fork is just which way you go. Follows the board's map where it was
/// read (the Second Master's Board cannot be walked without it), else a row north at a time. Moves only on the strip,
/// out of combat, with no board screen open, and pauses after reaching a space so its screen can open.
/// </summary>
public sealed class CrucibleWalker
{
    private static readonly TimeSpan MoveEvery = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan HoldAfterArriving = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan HoldAfterScreen = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan StuckAfter = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);
    private const int MaxAttempts = 3;
    private const float ArrivedYalms = 0.5f;

    /// <summary>While any of these is up, nobody walks.</summary>
    private static readonly string[] Screens =
    [
        "XBMStageDetailList", "XBMPetParty", "XBMContentsBooty", "XBMContentsTreasure", "XBMContentsItemShop",
        "XBMResult", "XBMBattleMonsterDetail", "SelectYesno", "SelectString", "SelectIconString",
    ];

    private readonly CrucibleIndex _index;
    private readonly IMovementArbiter _move;
    private readonly Action<string> _log;
    private readonly HashSet<int> _flipped = new();
    private CrucibleStage? _target;
    private int _lastMove = -1; // the move reached (no map) or the space's node (map): a change is an arrival
    private CrucibleStage? _reached;
    private int _reachedBoard = -1;
    private DateTime _holdUntilUtc;
    private DateTime _nextMoveUtc;
    private DateTime _progressUtc;
    private float _bestDistance;
    private bool _moving;
    private bool _stuck;
    private int _attempts;
    private VNavMoveResult _lastResult = VNavMoveResult.Queued;

    private readonly Func<List<string>>? _flippedForks;
    private readonly System.Action? _save;

    /// <param name="flippedForks">Persisted "board:move" keys of forks learned to sit the other way round.</param>
    public CrucibleWalker(CrucibleIndex index, IMovementArbiter move, Action<string> log,
        Func<List<string>>? flippedForks = null, System.Action? save = null)
    {
        _index = index;
        _move = move;
        _log = log;
        _flippedForks = flippedForks;
        _save = save;
    }

    private bool ForkFlipped(CrucibleBoard board, int move) =>
        CrucibleWalkPlan.IsForkFlipped(CrucibleWalkPlan.ForkKey(board.Index, move), _flippedForks?.Invoke());

    public string Status { get; private set; } = "";

    private string? _lastFork;

    /// <summary>Logs each side's space type and position and the side taken, once per distinct decision.</summary>
    private void LogFork(IReadOnlyList<CrucibleStage> fork, int side, bool legendary, bool flipped)
    {
        var line = string.Join(" | ", fork.Select(s =>
            $"{s.Move}{s.SideLabel}={s.Type}{(s.At is { } p ? $"@({p.X:0.0},{p.Z:0.0})" : "@unplaced")}"));
        var key = $"{line} -> {side}{(legendary ? " legendary" : "")}{(flipped ? " flipped" : "")}";
        if (key == _lastFork)
            return;
        _lastFork = key;
        _log($"Crucible: fork {line} -> side {side}{(legendary ? " (Legendary)" : "")}{(flipped ? " (layout flipped: walking to the other side's spot)" : "")}");
    }

    /// <summary>Framework thread, every frame.</summary>
    /// <param name="busy">In combat, casting, between areas or in an event.</param>
    public void Update(
        bool enabled, CrucibleBoard? board, IPlayerCharacter? player, bool busy, Func<int, bool> isCaptured, bool legendary = false)
    {
        if (!enabled || board == null || player == null)
        {
            Halt();
            if (board == null)
            {
                _lastMove = -1;
                _reached = null;
            }

            return;
        }

        if (board.Index != _reachedBoard)
        {
            _reachedBoard = board.Index;
            _reached = null;
        }

        var now = DateTime.UtcNow;
        if (_moving && now >= _nextMoveUtc && !_move.IsPathRunning && !_move.IsPathfindInProgress)
            _moving = false; // our path finished on its own

        var screenOpen = Screens.Any(IsOpen);
        CheckForkSides(board, screenOpen, player.Position);
        if (busy || screenOpen)
        {
            Halt();
            if (screenOpen)
                _holdUntilUtc = now + HoldAfterScreen;
            return;
        }

        var route = board.Route;
        var position = player.Position;
        if (!CrucibleWalkPlan.OnStrip(route, position))
        {
            Halt();
            return;
        }

        // On reaching a space, give its screen time to open.
        var mapped = CrucibleWalkPlan.HasMap(route);
        if (mapped)
            _reached = CrucibleWalkPlan.CurrentSpace(route, position, _reached);
        var move = mapped ? _reached?.Node ?? 0 : CrucibleWalkPlan.CurrentMove(route, position);
        if (move != _lastMove)
        {
            _lastMove = move;
            _holdUntilUtc = now + HoldAfterArriving;
            Halt();
        }

        if (now < _holdUntilUtc)
            return;

        int ChooseSide(IReadOnlyList<CrucibleStage> fork)
        {
            // A degree plan with a team for one side's battle only goes that way.
            var planned = fork.All(s => s.IsBattle)
                ? CrucibleDegreeTeams.PlannedBattle(CrucibleHints.Degree, fork.Select(s => s.Battle).ToList())
                : null;
            var side = planned is { } battle
                ? fork.First(s => s.Battle == battle).Side
                : CrucibleRoutePlan.SuggestedSide(_index, board, fork, isCaptured, legendary, route);
            LogFork(fork, side, legendary, _flipped.Contains(board.Index) != ForkFlipped(board, fork[0].Move));
            return side;
        }

        var next = mapped
            ? CrucibleWalkPlan.NextOnMap(route, _reached, ChooseSide)
            : CrucibleWalkPlan.Next(route, position, ChooseSide, stage => TargetPosition(board, route, stage));
        if (next == null)
        {
            Halt();
            Status = route.Any(s => s.At != null) ? "Board walked." : "This board's spaces could not be placed — walk it yourself.";
            return;
        }

        var at = TargetPosition(board, route, next);
        var distance = Vector2.Distance(new Vector2(position.X, position.Z), new Vector2(at.X, at.Z));
        if (next != _target)
        {
            _target = next;
            _bestDistance = distance;
            _progressUtc = now;
            _stuck = false;
            _attempts = 0;
        }
        else if (distance < _bestDistance - 0.3f || _lastResult != VNavMoveResult.Queued)
        {
            // Closer, or not actually trying (navmesh building, held for the boss engine): not stuck.
            _bestDistance = Math.Min(_bestDistance, distance);
            _progressUtc = now;
        }

        if (distance <= ArrivedYalms || _stuck)
            return;

        if (now - _progressUtc > StuckAfter)
        {
            _attempts++;
            Halt();
            var snapshot = _move.Snapshot;
            _log($"Crucible: no progress towards move {next.Move}{next.SideLabel} for {StuckAfter.TotalSeconds:0} s "
                 + $"(try {_attempts}/{MaxAttempts}; {distance:F1}y left; last path request {_lastResult}; path running {_move.IsPathRunning}; "
                 + $"movement owner {snapshot.Owner}, held: {snapshot.Suppression}).");
            if (_attempts >= MaxAttempts)
            {
                _stuck = true;
                Status = $"Stuck on the way to move {next.Move}{next.SideLabel} — walk it yourself.";
                return;
            }

            _progressUtc = now;
            _nextMoveUtc = now + RetryAfter;
            Status = $"No progress towards move {next.Move}{next.SideLabel} — trying again…";
            return;
        }

        if (_move.IsPathRunning || _move.IsPathfindInProgress || now < _nextMoveUtc)
            return;

        _nextMoveUtc = now + MoveEvery;
        // PositionalArc, not MaxMelee: the boss engine's AI holds position on the board and would refuse every step.
        // Without the map, cross to the target's lane first so this lane's next space is not walked into.
        var result = _move.PathfindAndMoveCloseTo(mapped ? at : CrucibleWalkPlan.LaneWaypoint(position, at), 0.3f, MovementIntent.PositionalArc);
        if (result != _lastResult)
        {
            var snapshot = _move.Snapshot;
            _log($"Crucible: walk to move {next.Move}{next.SideLabel} — {result}"
                 + (result == VNavMoveResult.Queued ? "" : $" (owner {snapshot.Owner}, held: {snapshot.Suppression})"));
        }

        _lastResult = result;
        _moving = result == VNavMoveResult.Queued;
        Status = result switch
        {
            VNavMoveResult.Queued => $"Walking to move {next.Move}{next.SideLabel}: {Describe(next)}.",
            VNavMoveResult.NavmeshNotReady => "Waiting for vnavmesh to build this board…",
            VNavMoveResult.PluginUnavailable => "vnavmesh is not installed — walk the board yourself.",
            VNavMoveResult.Suppressed => "Movement held for the boss engine…",
            _ => Status,
        };
    }

    /// <summary>
    /// If the battle that opened belongs to the other side of the fork walked to, swaps this board's left and right for
    /// the session.
    /// </summary>
    private void CheckForkSides(CrucibleBoard board, bool screenOpen, Vector3 player)
    {
        if (screenOpen && _target is { IsBattle: false, Side: > 0 } space)
        {
            // A non-battle fork can be flipped while the board's battle forks are not, so this is remembered per fork.
            var opened = CrucibleWalkPlan.OpenedSpace(
                IsOpen("XBMContentsTreasure"), IsOpen("XBMContentsItemShop"), IsOpen("XBMPetParty"), IsOpen("XBMStageDetailList"));
            var key = CrucibleWalkPlan.ForkKey(board.Index, space.Move);
            if (opened is { } type && _flippedForks?.Invoke() is { } forks)
            {
                var sibling = CrucibleWalkPlan.Sibling(board.Route, space);
                if (CrucibleWalkPlan.ForkIsFlipped(board.Route, space, type)
                    && sibling is { At: not null } && space.At is not null
                    && !CrucibleWalkPlan.OpenedAtTarget(player, TargetPosition(board, board.Route, space), TargetPosition(board, board.Route, sibling)))
                {
                    _log($"Crucible: {board.Name} — a {type.ToString().ToLowerInvariant()} opened on the way to the "
                         + $"{space.Type.ToString().ToLowerInvariant()} at move {space.Move}: its space was crossed (not a flipped fork).");
                }
                else if (CrucibleWalkPlan.ForkIsFlipped(board.Route, space, type))
                {
                    if (!forks.Remove(key))
                        forks.Add(key);
                    _save?.Invoke();
                    _log($"Crucible: {board.Name} — aimed for the {space.Type.ToString().ToLowerInvariant()} at move {space.Move} "
                         + $"but a {type.ToString().ToLowerInvariant()} opened; this fork is the other way round (remembered).");
                }
            }

            _target = null; // judged once per arrival
            return;
        }

        if (!screenOpen || _target is not { IsBattle: true, Side: > 0 } walkedTo2 || _flipped.Contains(board.Index))
            return;
        var walkedToBattle = walkedTo2;
        if (CrucibleHornSetter.UpcomingBattles() is not [var shown] || shown == walkedToBattle.Battle)
            return;
        if (CrucibleWalkPlan.Sibling(board.Route, walkedToBattle) is { IsBattle: true } other && other.Battle == shown)
        {
            _flipped.Add(board.Index);
            _log($"Crucible: {board.Name} — walked to move {walkedToBattle.Move}{walkedToBattle.SideLabel} but {other.SideLabel}'s battle opened; "
                 + "swapping left and right for this board.");
        }
    }

    private Vector3 TargetPosition(CrucibleBoard board, IReadOnlyList<CrucibleStage> route, CrucibleStage stage)
    {
        // Flipped when the whole board or this one fork is, but not both.
        if (_flipped.Contains(board.Index) != ForkFlipped(board, stage.Move)
            && CrucibleWalkPlan.Sibling(route, stage) is { At: { } swapped })
            return swapped;
        return stage.At!.Value;
    }

    private string Describe(CrucibleStage stage) => stage.Type switch
    {
        CrucibleStageType.Enemy or CrucibleStageType.Elite or CrucibleStageType.Boss =>
            $"{stage.Type.ToString().ToLowerInvariant()} {_index.EnemiesInBattle(stage.Battle).FirstOrDefault()?.Name ?? ""}".Trim(),
        _ => stage.Type.ToString().ToLowerInvariant(),
    };

    private void Halt()
    {
        if (!_moving)
            return;
        _move.Stop();
        _moving = false;
    }

    private static unsafe bool IsOpen(string name) => CrucibleAddons.Visible(name) != null;
}

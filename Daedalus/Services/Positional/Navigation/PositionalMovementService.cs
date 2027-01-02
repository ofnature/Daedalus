using System;
using System.Numerics;
using Daedalus.Services.Action;

namespace Daedalus.Services.Positional.Navigation;

public sealed class PositionalMovementService : IPositionalMovementService
{
    private readonly IMovementArbiter _vNav;
    private readonly IBossModSafetyService _bossModSafety;

    public PositionalMovementService(IMovementArbiter vNav, IBossModSafetyService bossModSafety)
    {
        _vNav = vNav;
        _bossModSafety = bossModSafety;
    }

    public PositionalMovementState State { get; private set; }

    // Test seam.
    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    private DateTime _lastArcQueuedUtc = DateTime.MinValue;

    public void Update(in PositionalMovementUpdateRequest request)
    {
        _bossModSafety.BeginUpdateSnapshot();

        if (_vNav.IsPathRunning && _bossModSafety.ShouldAbortMovement())
        {
            Cancel("new mechanic telegraph");
            return;
        }

        if (!request.InCombat || request.Target is not { } target)
        {
            SetSkipped(null);
            return;
        }

        // The user just picked a target themselves: issue nothing until the grace expires.
        if (Daedalus.Services.Targeting.ManualControlGrace.IsActive)
        {
            if (_vNav.IsPathRunning)
                Cancel("manual control grace");
            else
                SetSkipped("manual control grace");
            return;
        }

        // Moving cancels a cast. AllowMovementDuringActionLock covers animation lock only, never a cast.
        if (request.ActionService.IsCasting)
        {
            SetSkipped("casting");
            return;
        }

        string? idleReason = null;

        if (request.EnableMovement
            && request.AnticipationProvider?.GetAnticipatedPositional(request.AnticipationContext) is { } anticipation)
        {
            if (target.HasPositionalImmunity)
            {
                idleReason = "target positional immunity";
            }
            else if (IsAlreadyCorrect(anticipation.Required, request.AnticipationContext))
            {
                // An arc path toward the same zone runs to completion; re-checking the clip gate each frame
                // would stop it mid-hop as the GCD runs down.
                if ((_vNav.IsPathRunning || _vNav.IsPathfindInProgress)
                    && State.Phase == PositionalMovementPhase.Moving
                    && State.TargetZone == anticipation.Required
                    && State.SkipReason != MaxMeleeMaintenanceReason)
                {
                    State = new PositionalMovementState(
                        PositionalMovementPhase.Moving, anticipation.Required, State.Destination);
                    return;
                }

                // With boundary camping, drift back to the anchor so the next swap stays a short hop.
                // Never when it would clip the GCD; the cooldown stops chasing a turning target.
                var canDrift = request.PositionalBoundaryBiasRadians > 0f
                    && (UtcNow() - _lastArcQueuedUtc).TotalSeconds
                        >= PositionalMovementConstants.AnchorDriftMinIntervalSeconds
                    && ComputeAnchorDistance(in request, target, anticipation.Required)
                        > PositionalMovementConstants.AnchorDriftToleranceYalms
                    && (request.AllowMovementDuringActionLock || !WouldClipGcd(
                        request.ActionService,
                        request.PlayerPosition,
                        request.PlayerHitboxRadius,
                        target,
                        anticipation.Required,
                        false,
                        request.PositionalBoundaryBiasRadians));

                if (canDrift && TryQueuePositionalArc(in request, target, anticipation.Required))
                    return;

                idleReason = request.PositionalBoundaryBiasRadians > 0f
                    ? "at anchor"
                    : "already at positional";
            }
            else if (!request.AllowMovementDuringActionLock && WouldClipGcd(
                request.ActionService,
                request.PlayerPosition,
                request.PlayerHitboxRadius,
                target,
                anticipation.Required,
                false,
                request.PositionalBoundaryBiasRadians))
            {
                SetSkipped("would clip GCD");
                return;
            }
            else if (TryQueuePositionalArc(in request, target, anticipation.Required))
            {
                return;
            }
            else
            {
                // TryQueuePositionalArc already set the skip reason.
                return;
            }
        }

        if (TryMaintainMaxMelee(in request, request.MaxMeleeTarget ?? target))
            return;

        SetSkipped(idleReason);
    }

    /// <summary>True when a move was queued or an owned path already runs toward it; false sets the skip reason.</summary>
    private bool TryQueuePositionalArc(
        in PositionalMovementUpdateRequest request,
        PositionalMovementTarget target,
        PositionalType required)
    {
        var standRequest = new PositionalStandRequest(
            PlayerPosition: request.PlayerPosition,
            PlayerHitboxRadius: request.PlayerHitboxRadius,
            TargetPosition: target.Position,
            TargetHitboxRadius: target.HitboxRadius,
            TargetRotationRadians: target.RotationRadians,
            RequiredPositional: required,
            GcdRemainingSeconds: ResolveGcdBudgetSeconds(request.ActionService.GcdRemaining),
            StandRadiusOffset: ArcStandRadiusOffset(request.PlayerHitboxRadius),
            BoundaryBiasRadians: request.PositionalBoundaryBiasRadians);

        // The primary anchor can sit in a hazard, so the mirror anchor and arc centres are tried in turn.
        var candidates = PositionalStandCalculator.CalculateCandidates(in standRequest);
        Vector3? chosen = null;
        string? firstRejection = null;
        foreach (var candidate in candidates)
        {
            var snapped = _vNav.SnapToFloor(candidate);

            var safety = _bossModSafety.QueryPositionSafety(snapped);
            if (safety is PositionSafety.Unsafe or PositionSafety.Imminent)
            {
                firstRejection ??= $"unsafe destination ({safety})";
                continue;
            }

            if (!_bossModSafety.IsSegmentSafe(request.PlayerPosition, snapped))
            {
                firstRejection ??= "dash segment unsafe";
                continue;
            }

            chosen = snapped;
            break;
        }

        if (chosen is not { } destination)
        {
            SetSkipped(candidates.Length > 1
                ? $"{firstRejection} — all {candidates.Length} arc spots hazarded"
                : firstRejection);
            return false;
        }

        if (_vNav.IsPathRunning || _vNav.IsPathfindInProgress)
        {
            if (ShouldHoldPositionalPath(required, destination))
            {
                State = new PositionalMovementState(PositionalMovementPhase.Moving, required, destination);
                return true;
            }

            // A max-melee or foreign path is active: stop it for the arc.
            if (_vNav.IsPathRunning)
                _vNav.Stop();
        }

        var moveResult = _vNav.PathfindAndMoveCloseTo(
            destination,
            PositionalMovementConstants.PositionalArrivalToleranceYalms,
            MovementIntent.PositionalArc);
        if (moveResult != VNavMoveResult.Queued)
        {
            SetSkipped(moveResult == VNavMoveResult.Suppressed
                ? "movement yielded to BossMod"
                : $"vNav unavailable ({moveResult})");
            return false;
        }

        _lastArcQueuedUtc = UtcNow();
        State = new PositionalMovementState(PositionalMovementPhase.Moving, required, destination);
        return true;
    }

    private const string MaxMeleeMaintenanceReason = "max melee maintenance";

    /// <summary>Walks in to the max-melee stand ring when outside it; true when a move was queued or held.</summary>
    private bool TryMaintainMaxMelee(in PositionalMovementUpdateRequest request, PositionalMovementTarget target)
    {
        if (!request.MaintainMaxMelee)
            return false;

        // Hold an owned maintenance path, including the async pathfind, until it completes; re-issuing every
        // frame makes vNav twitch.
        if ((_vNav.IsPathRunning || _vNav.IsPathfindInProgress)
            && State.Phase == PositionalMovementPhase.Moving
            && State.SkipReason == MaxMeleeMaintenanceReason)
        {
            State = new PositionalMovementState(
                PositionalMovementPhase.Moving, null, State.Destination, MaxMeleeMaintenanceReason);
            return true;
        }

        var standDistance = PositionalStandCalculator.MaxMeleeStandDistance(target.HitboxRadius, request.PlayerHitboxRadius);
        var distance = HorizontalDistanceTo(request.PlayerPosition, target.Position);
        var flex = System.MathF.Max(0f, request.VNavFlex);

        // Only move in, never away: backing off oscillates against every mob.
        if (distance <= standDistance + flex)
            return false;

        var standRequest = new MeleeApproachStandRequest(
            PlayerPosition: request.PlayerPosition,
            PlayerHitboxRadius: request.PlayerHitboxRadius,
            TargetPosition: target.Position,
            TargetHitboxRadius: target.HitboxRadius);

        var destination = _vNav.SnapToFloor(PositionalStandCalculator.CalculateMaxMeleeBackoff(in standRequest));

        var safety = _bossModSafety.QueryPositionSafety(destination);
        if (safety is PositionSafety.Unsafe or PositionSafety.Imminent)
            return false;

        if (!_bossModSafety.IsSegmentSafe(request.PlayerPosition, destination))
            return false;

        // After a long dodge, teleport to the checked stand point (NIN Shukuchi); any miss falls through to walking.
        if (request.ReturnGapCloser is { } dash
            && distance - standDistance >= PositionalMovementConstants.GapCloserMinDistanceYalms
            && System.Numerics.Vector3.Distance(request.PlayerPosition, destination) <= dash.Range
            && request.ActionService.CanExecuteOgcd
            && request.ActionService.GetCurrentCharges(dash.ActionId) > 0
            && request.ActionService.ExecuteGroundTargetedOgcd(dash, destination))
        {
            if (_vNav.IsPathRunning || _vNav.IsPathfindInProgress)
                _vNav.Stop();
            State = new PositionalMovementState(
                PositionalMovementPhase.Moving, null, destination, MaxMeleeMaintenanceReason);
            return true;
        }

        if (_vNav.IsPathRunning || _vNav.IsPathfindInProgress)
        {
            // Adopt the running path as the maintenance path so the hold branch keeps it alive.
            State = new PositionalMovementState(
                PositionalMovementPhase.Moving, null, destination, MaxMeleeMaintenanceReason);
            return true;
        }

        var moveResult = _vNav.PathfindAndMoveCloseTo(
            destination,
            fly: false,
            toleranceYalms: PositionalMovementConstants.PositionalArrivalToleranceYalms);
        if (moveResult == VNavMoveResult.Suppressed)
        {
            // No SetSkipped here: its Stop() would churn against what the arbiter protects.
            State = new PositionalMovementState(
                PositionalMovementPhase.Skipped, SkipReason: "movement yielded to BossMod");
            return true;
        }

        if (moveResult != VNavMoveResult.Queued)
            return false;

        State = new PositionalMovementState(
            PositionalMovementPhase.Moving, null, destination, MaxMeleeMaintenanceReason);
        return true;
    }

    private static float HorizontalDistanceTo(System.Numerics.Vector3 from, System.Numerics.Vector3 to)
    {
        var dx = from.X - to.X;
        var dz = from.Z - to.Z;
        return System.MathF.Sqrt((dx * dx) + (dz * dz));
    }

    public void Cancel(string reason)
    {
        _vNav.Stop();
        State = new PositionalMovementState(
            PositionalMovementPhase.Aborted,
            State.TargetZone,
            State.Destination,
            reason);
    }

    private void SetSkipped(string? reason)
    {
        StopOwnedPathIfActive();

        State = new PositionalMovementState(
            PositionalMovementPhase.Skipped,
            SkipReason: reason);
    }

    private void StopOwnedPathIfActive()
    {
        if (State.Phase == PositionalMovementPhase.Moving && _vNav.IsPathRunning)
            _vNav.Stop();
    }

    private bool ShouldHoldPositionalPath(PositionalType required, Vector3 destination)
    {
        if (State.Phase != PositionalMovementPhase.Moving || State.TargetZone != required)
            return false;

        if (State.SkipReason == MaxMeleeMaintenanceReason)
            return false;

        if (!State.Destination.HasValue)
            return _vNav.IsPathRunning || _vNav.IsPathfindInProgress;

        return HorizontalDistanceTo(State.Destination.Value, destination)
            <= PositionalMovementConstants.PositionalHoldDestinationToleranceYalms;
    }

    private static float ComputeAnchorDistance(
        in PositionalMovementUpdateRequest request,
        PositionalMovementTarget target,
        PositionalType required)
    {
        var standRequest = new PositionalStandRequest(
            PlayerPosition: request.PlayerPosition,
            PlayerHitboxRadius: request.PlayerHitboxRadius,
            TargetPosition: target.Position,
            TargetHitboxRadius: target.HitboxRadius,
            TargetRotationRadians: target.RotationRadians,
            RequiredPositional: required,
            StandRadiusOffset: ArcStandRadiusOffset(request.PlayerHitboxRadius),
            BoundaryBiasRadians: request.PositionalBoundaryBiasRadians);

        // Min over both anchors: a toon on the mirror anchor (primary hazarded) is home.
        return PositionalStandCalculator.ComputeMinAnchorDistance(in standRequest);
    }

    private static bool IsAlreadyCorrect(PositionalType required, in PositionalAnticipationContext context)
    {
        return required switch
        {
            PositionalType.Rear => context.IsAtRear,
            PositionalType.Flank => context.IsAtFlank,
            _ => false,
        };
    }

    private static bool WouldClipGcd(
        IActionService actionService,
        Vector3 playerPosition,
        float playerHitboxRadius,
        PositionalMovementTarget target,
        PositionalType required,
        bool allowMovementDuringActionLock,
        float boundaryBiasRadians = 0f)
    {
        // GCD ready: the rotation is holding for the positional.
        if (actionService.GcdRemaining <= PositionalMovementConstants.GcdClipBufferSeconds)
            return false;

        if (!allowMovementDuringActionLock
            && (actionService.IsCasting
                || actionService.AnimationLockRemaining
                    > PositionalMovementConstants.MovementStartMaxAnimationLockSeconds))
            return true;

        var standRequest = new PositionalStandRequest(
            PlayerPosition: playerPosition,
            PlayerHitboxRadius: playerHitboxRadius,
            TargetPosition: target.Position,
            TargetHitboxRadius: target.HitboxRadius,
            TargetRotationRadians: target.RotationRadians,
            RequiredPositional: required,
            GcdRemainingSeconds: actionService.GcdRemaining,
            StandRadiusOffset: ArcStandRadiusOffset(playerHitboxRadius),
            BoundaryBiasRadians: boundaryBiasRadians);

        var distToIdeal = PositionalStandCalculator.ComputeIdealHorizontalDistance(in standRequest);
        var maxMove = PositionalStandCalculator.ComputeMaxHorizontalMoveYalms(distToIdeal, actionService.GcdRemaining);
        if (maxMove < 1e-3f)
            return true;

        var moveDuration = PositionalStandCalculator.EstimateMoveDurationSeconds(maxMove);

        // The capped (possibly partial) move must finish before the GCD queue window.
        return moveDuration > actionService.GcdRemaining - PositionalMovementConstants.GcdClipBufferSeconds;
    }

    /// <summary>
    /// Arc ring matched to the max-melee maintenance ring, so a finished hop does not trigger a walk-in.
    /// </summary>
    private static float ArcStandRadiusOffset(float playerHitboxRadius)
        => playerHitboxRadius
            + PositionalMovementConstants.MeleeActionRangeYalms
            - PositionalMovementConstants.MaxMeleeSafetyBufferYalms;

    // NaN means no budget cap: with the GCD queue window open the full arc is allowed.
    private static float ResolveGcdBudgetSeconds(float gcdRemainingSeconds)
    {
        if (gcdRemainingSeconds <= PositionalMovementConstants.GcdClipBufferSeconds)
            return float.NaN;

        return gcdRemainingSeconds;
    }
}

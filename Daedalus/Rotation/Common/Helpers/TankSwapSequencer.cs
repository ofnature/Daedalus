using System;

namespace Daedalus.Rotation.Common.Helpers;

public enum TankSwapPhase
{
    Idle,

    /// <summary>Taker: request sent, waiting for the giver's confirm.</summary>
    AwaitingConfirm,

    /// <summary>Giver: confirmed, holding Shirk until aggro flips.</summary>
    AwaitingFlip,
}

public enum TankSwapDecision
{
    None,

    /// <summary>Taker: use a personal mitigation and broadcast the take request.</summary>
    PreMitigateAndRequest,

    /// <summary>Taker: confirmed or timed out.</summary>
    Provoke,

    /// <summary>Giver: confirm a take request.</summary>
    Confirm,

    /// <summary>Giver: aggro has flipped to the taker.</summary>
    Shirk,
}

public readonly struct TankSwapInputs
{
    public bool SwapEnabled { get; init; }

    public uint TargetEntityId { get; init; }

    public bool LocalHoldsAggro { get; init; }

    public bool CoTankHoldsAggro { get; init; }

    /// <summary>Another Daedalus tank is present to coordinate with.</summary>
    public bool HasRemoteTank { get; init; }

    /// <summary>Tiebreaker when neither tank holds aggro.</summary>
    public bool IsDesignatedOffTank { get; init; }

    /// <summary>Operator pressed "Swap tanks"; bypasses the recent-giver hold.</summary>
    public bool ManualTriggerActive { get; init; }

    /// <summary>Buster stacks or prediction; respects the recent-giver hold so automation cannot ping-pong.</summary>
    public bool AutoTriggerActive { get; init; }

    /// <summary>The co-tank asked to take aggro from us.</summary>
    public bool PendingTakeRequestFromCoTank { get; init; }

    public bool HasConfirmation { get; init; }

    public bool WasRecentGiver { get; init; }

    /// <summary>A local or remote swap reservation exists for this target.</summary>
    public bool SwapInProgress { get; init; }

    public bool ProvokeReady { get; init; }
    public bool ShirkReady { get; init; }
}

/// <summary>
/// Per-target state machine for a deliberate tank swap, ordered so the tanks never cross-Provoke.
/// Taker: trigger, mitigation and take request, wait for confirm, Provoke.
/// Giver: see request, confirm, wait for the boss to flip, Shirk.
/// </summary>
public sealed class TankSwapSequencer
{
    /// <summary>Taker Provokes anyway after this, for a co-tank that never confirms.</summary>
    public static readonly TimeSpan ConfirmTimeout = TimeSpan.FromSeconds(2.0);

    /// <summary>Giver Shirks anyway after this, for a missed aggro read.</summary>
    public static readonly TimeSpan FlipTimeout = TimeSpan.FromSeconds(3.0);

    /// <summary>A sequence older than this resets.</summary>
    public static readonly TimeSpan PhaseExpiry = TimeSpan.FromSeconds(6.0);

    private TankSwapPhase _phase = TankSwapPhase.Idle;
    private uint _target;
    private DateTime _phaseSince = DateTime.MinValue;

    public TankSwapPhase Phase => _phase;
    public uint Target => _target;

    public bool IsActive => _phase != TankSwapPhase.Idle;

    /// <summary>
    /// Advances only through the Notify* calls the caller makes after dispatching, so an action not ready is retried.
    /// </summary>
    public TankSwapDecision Evaluate(in TankSwapInputs x, DateTime now)
    {
        if (_phase != TankSwapPhase.Idle && (x.TargetEntityId != _target || now - _phaseSince > PhaseExpiry))
            Reset();

        if (!x.SwapEnabled || !x.HasRemoteTank || x.TargetEntityId == 0)
        {
            Reset();
            return TankSwapDecision.None;
        }

        switch (_phase)
        {
            case TankSwapPhase.Idle:
                // Confirm is a broadcast, so it is not gated on Shirk readiness.
                if (x.PendingTakeRequestFromCoTank && x.LocalHoldsAggro)
                    return TankSwapDecision.Confirm;

                // The manual arm is consumed on swap completion, so it cannot bounce.
                if (!x.SwapInProgress
                    && AmTaker(x)
                    && (x.ManualTriggerActive || (x.AutoTriggerActive && !x.WasRecentGiver)))
                    return TankSwapDecision.PreMitigateAndRequest;

                return TankSwapDecision.None;

            case TankSwapPhase.AwaitingConfirm:
                if (!x.ProvokeReady)
                    return TankSwapDecision.None;
                if (x.HasConfirmation || now - _phaseSince >= ConfirmTimeout)
                    return TankSwapDecision.Provoke;
                return TankSwapDecision.None;

            case TankSwapPhase.AwaitingFlip:
                if (!x.ShirkReady)
                    return TankSwapDecision.None;
                if (x.CoTankHoldsAggro || now - _phaseSince >= FlipTimeout)
                    return TankSwapDecision.Shirk;
                return TankSwapDecision.None;

            default:
                return TankSwapDecision.None;
        }
    }

    private static bool AmTaker(in TankSwapInputs x)
        => !x.LocalHoldsAggro && (x.CoTankHoldsAggro || x.IsDesignatedOffTank);

    public void NotifyRequested(uint target, DateTime now)
    {
        _phase = TankSwapPhase.AwaitingConfirm;
        _target = target;
        _phaseSince = now;
    }

    public void NotifyConfirmed(uint target, DateTime now)
    {
        _phase = TankSwapPhase.AwaitingFlip;
        _target = target;
        _phaseSince = now;
    }

    public void NotifyProvoked() => Reset();

    public void NotifyShirked() => Reset();

    public void Reset()
    {
        _phase = TankSwapPhase.Idle;
        _target = 0;
        _phaseSince = DateTime.MinValue;
    }
}

namespace Daedalus.Services.Interaction;

public readonly record struct MechanicInteractSituation(
    bool Enabled,
    ulong TargetId,
    bool TargetFound,
    bool InRange,
    bool SelfAlive,
    bool SelfCasting,
    bool AnimationLocked,
    double SecondsSinceLastAttempt);

/// <summary>Why the interact did or did not happen this frame; the first thing that would have to change.</summary>
public enum MechanicInteractDecision
{
    Interact,
    Disabled,
    NoTarget,
    TargetMissing,
    Dead,
    OutOfRange,
    Busy,
    Throttled,
}

/// <summary>
/// Clicks the object a fight needs clicked, as named by <c>Minerva.Hints.InteractTarget</c>.
/// Targetability is not checked because some of these objects spawn untargetable.
/// </summary>
public static class MechanicInteractPolicy
{
    /// <summary>Seconds between attempts, as BossmodReborn throttles: many interactions start their own cast a
    /// round trip later, and a second click cancels it.</summary>
    public const double RetrySeconds = 1.1;

    public static MechanicInteractDecision Decide(in MechanicInteractSituation s)
        => !s.Enabled ? MechanicInteractDecision.Disabled
            : s.TargetId == 0 ? MechanicInteractDecision.NoTarget
            : !s.TargetFound ? MechanicInteractDecision.TargetMissing
            : !s.SelfAlive ? MechanicInteractDecision.Dead
            : !s.InRange ? MechanicInteractDecision.OutOfRange
            : s.SelfCasting || s.AnimationLocked ? MechanicInteractDecision.Busy
            : s.SecondsSinceLastAttempt < RetrySeconds ? MechanicInteractDecision.Throttled
            : MechanicInteractDecision.Interact;
}

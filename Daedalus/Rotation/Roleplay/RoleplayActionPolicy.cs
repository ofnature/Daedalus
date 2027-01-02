using System.Numerics;

namespace Daedalus.Rotation.Roleplay;

/// <summary>
/// One action the boss engine wants the character you are playing to use (<c>Minerva.Hints.RoleplayActions</c>): the
/// action, who it is for (0 for none), Minerva's priority, where to aim a ground-targeted one, and a facing in radians
/// (NaN for none). Minerva sends them best first.
/// </summary>
public readonly record struct RoleplayRequest(uint ActionId, ulong TargetId, float Priority, Vector3 TargetPos, float FacingRad)
{
    public bool GroundTargeted => TargetPos != default;
}

/// <summary>What the layer knows about a request's action this frame, from the game's Action sheet and action manager.</summary>
public readonly record struct RoleplayActionFacts(bool IsGcd, float CastTime, bool Ready);

/// <summary>
/// Presses the actions Minerva names while the player plays another character in a quest battle, when the job's own
/// actions are gone from the bar.
/// </summary>
public static class RoleplayActionPolicy
{
    /// <summary>
    /// True when the layer owns the frame, in or out of combat; the job's modules then stand down even if nothing is
    /// ready. Minerva names actions only inside a quest duty.
    /// </summary>
    public static bool TakesOver(bool enabled, int requestCount)
        => enabled && requestCount > 0;

    /// <summary>Job movement is off while a kit is played: Minerva moves for the kit.</summary>
    public static bool JobMovementAllowed(bool jobAllows, bool kitActive) => jobAllows && !kitActive;

    /// <summary>Minerva's order is the kit's preference, and the scheduler dispatches ascending.</summary>
    public static int SchedulerPriority(int index) => index;

    /// <summary>
    /// Why this request is not queued this frame, or null to queue it. Range, a dead target and the GCD are left to
    /// the scheduler.
    /// </summary>
    public static string? Reject(in RoleplayRequest request, in RoleplayActionFacts facts, bool isMoving)
    {
        if (request.ActionId == 0)
            return "no action";
        if (request.TargetId == 0 && !request.GroundTargeted)
            return "no target";
        if (facts.CastTime > 0f && isMoving)
            return "needs a hard cast (moving)";
        // oGCDs are not ready-checked by the scheduler; GCDs are, through the queue window
        if (!facts.IsGcd && !facts.Ready)
            return "on cooldown";
        // the scheduler places ground targets for oGCDs only
        if (request.GroundTargeted && facts.IsGcd)
            return "ground-targeted GCD (not yet supported)";
        return null;
    }
}

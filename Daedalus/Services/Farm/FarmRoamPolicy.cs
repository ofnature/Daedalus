namespace Daedalus.Services.Farm;

public enum FarmRoamAction
{
    /// <summary>In transit, or waiting for respawns at the spot.</summary>
    Stay,

    MoveToSpot,

    AdvanceSpot,
}

/// <summary>Farm loop decisions, free of Dalamud types.</summary>
public static class FarmRoamPolicy
{
    public const float ArriveToleranceYalms = 5f;

    /// <summary>For when there is nothing to fight.</summary>
    public static FarmRoamAction Decide(
        bool navBusy,
        float distanceToSpotYalms,
        double secondsIdleAtSpot,
        double respawnWaitSeconds,
        int spotCount)
    {
        if (distanceToSpotYalms > ArriveToleranceYalms)
            return navBusy ? FarmRoamAction.Stay : FarmRoamAction.MoveToSpot;

        // Spend respawn downtime at the next spot; single-spot profiles just wait.
        if (spotCount > 1 && secondsIdleAtSpot >= respawnWaitSeconds)
            return FarmRoamAction.AdvanceSpot;

        return FarmRoamAction.Stay;
    }

    public static int NextSpotIndex(int current, int spotCount)
        => spotCount <= 0 ? 0 : (current + 1) % spotCount;

    public static bool IsComplete(uint itemCount, int targetCount)
        => targetCount > 0 && itemCount >= (uint)targetCount;

    /// <summary>Edge distance inside every job's 25y ranged reach.</summary>
    public const float TagRangeYalms = 18f;

    public const float MeleeStopYalms = 2.5f;

    /// <summary>Wait at tag range before walking to melee, for kits with no ranged attack (MNK) or tanks with ranged pulls off.</summary>
    public const double TagWindowSeconds = 4.0;

    /// <summary>
    /// Farm-only pull: stop at tag range, let the rotation tag the mob and let it run in, and walk to melee only when
    /// the tag window passes without the mob engaging.
    /// </summary>
    public static FarmApproachAction DecideApproach(
        bool targetEngagedOnUs,
        float edgeDistanceYalms,
        double secondsAtTagRange)
    {
        if (targetEngagedOnUs)
            return FarmApproachAction.Hold;

        if (edgeDistanceYalms > TagRangeYalms)
            return FarmApproachAction.MoveToTagRange;

        if (edgeDistanceYalms <= MeleeStopYalms)
            return FarmApproachAction.Hold;

        return secondsAtTagRange >= TagWindowSeconds
            ? FarmApproachAction.MoveToMelee
            : FarmApproachAction.Hold;
    }
}

public enum FarmApproachAction
{
    /// <summary>Tagged mob incoming, inside the tag window, or already in reach.</summary>
    Hold,

    MoveToTagRange,

    MoveToMelee,
}

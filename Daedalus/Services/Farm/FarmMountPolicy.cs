using Daedalus.Config;

namespace Daedalus.Services.Farm;

public enum FarmTravelAction
{
    /// <summary>No travel action; the normal ground logic runs.</summary>
    Walk,

    CastMount,

    /// <summary>Hold still until the mounted condition lands or times out.</summary>
    AwaitMount,

    /// <summary>Fly where legal.</summary>
    Ride,

    /// <summary>A mid-air dismount means fall damage or floating stuck, so descend first.</summary>
    LandThenDismount,

    Dismount,
}

/// <summary>Travel decisions for farm mode's mounted movement, free of Dalamud types.</summary>
public static class FarmMountPolicy
{
    /// <summary>
    /// Combat always wins: mounted combat dismounts, unmounted combat never mounts. Mob destinations dismount at
    /// <paramref name="dismountRangeYalms"/>; spot destinations keep the mount for the next mob.
    /// </summary>
    /// <param name="inCombat">Check again at cast time too.</param>
    /// <param name="mountSuppressed">Mount casts gave up recently; walk this leg.</param>
    /// <param name="distanceYalms">Edge distance for mobs.</param>
    public static FarmTravelAction Decide(
        bool mounted,
        bool inFlight,
        bool inCombat,
        bool mountCastPending,
        bool mountSuppressed,
        float distanceYalms,
        float mountThresholdYalms,
        float dismountRangeYalms,
        bool destinationIsMob,
        float arriveToleranceYalms = FarmRoamPolicy.ArriveToleranceYalms)
    {
        if (inCombat)
            return mounted ? FarmTravelAction.Dismount : FarmTravelAction.Walk;

        if (mounted)
        {
            if (destinationIsMob && distanceYalms <= dismountRangeYalms)
                return inFlight ? FarmTravelAction.LandThenDismount : FarmTravelAction.Dismount;

            // At a patrol spot: stay mounted, the next acquired mob handles the dismount.
            if (!destinationIsMob && distanceYalms <= arriveToleranceYalms)
                return FarmTravelAction.Walk;

            return FarmTravelAction.Ride;
        }

        if (mountCastPending)
            return FarmTravelAction.AwaitMount;

        if (!mountSuppressed && distanceYalms > mountThresholdYalms)
            return FarmTravelAction.CastMount;

        return FarmTravelAction.Walk;
    }

    /// <summary>Specific mode needs a picked mount that is unlocked; otherwise the Roulette is used.</summary>
    public static bool UseSpecificMount(FarmMountMode mode, uint specificMountId, bool specificUnlocked)
        => mode == FarmMountMode.Specific && specificMountId != 0 && specificUnlocked;
}

namespace Daedalus.Rotation.NikeCore.Helpers;

/// <summary>What Samurai does with a GCD when the target is not in melee range.</summary>
public enum NikeOutOfMeleeAction
{
    Melee,

    /// <summary>Dash in with Gyoten (oGCD) and let the melee combo land after it.</summary>
    Gyoten,

    /// <summary>Closing and about to arrive: push the melee combo and let the scheduler hold it.</summary>
    HoldForApproach,

    Enpi,
}

public readonly record struct NikeOutOfMeleeSituation(
    bool InMelee,
    bool GyotenUsable,
    bool Closing,
    float SecondsToMelee,
    float GcdSeconds,
    float SecondsAlreadyHeld,
    bool EnpiUsable);

/// <summary>Samurai's out-of-melee priority: Gyoten, then hold for an approach, then Enpi.</summary>
public static class NikeOutOfMeleePolicy
{
    public static NikeOutOfMeleeAction Decide(in NikeOutOfMeleeSituation s)
    {
        if (s.InMelee)
            return NikeOutOfMeleeAction.Melee;

        if (s.GyotenUsable)
            return NikeOutOfMeleeAction.Gyoten;

        // The hold is capped at one GCD so a bad approach estimate cannot idle the GCD longer.
        if (s.Closing
            && s.SecondsToMelee <= s.GcdSeconds
            && s.SecondsAlreadyHeld < s.GcdSeconds)
            return NikeOutOfMeleeAction.HoldForApproach;

        return s.EnpiUsable ? NikeOutOfMeleeAction.Enpi : NikeOutOfMeleeAction.Melee;
    }
}

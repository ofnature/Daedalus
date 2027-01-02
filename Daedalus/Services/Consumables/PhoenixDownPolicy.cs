namespace Daedalus.Services.Consumables;

public readonly record struct PhoenixDownSituation(
    bool Enabled,
    bool InCombat,
    bool SelfAlive,
    bool SelfCasting,
    bool SelfIsTank,
    bool SelfIsDesignatedOffTank,
    int LivingOthers,
    bool HealersPresent,
    bool AllHealersDead,
    bool TargetFound,
    float TargetDistanceYalms,
    uint ItemCount,
    double SecondsSinceOwnUse,
    double SecondsSinceOwnAttempt,
    double SecondsSinceForeignClaim,
    bool IsMoving);

/// <summary>
/// When every healer is dead, a toon hardcasts Phoenix Down (item 4570) on the nearest dead healer. Ordered so the
/// reason names the first thing that would have to change.
/// </summary>
public static class PhoenixDownPolicy
{
    /// <summary>Action row 43336.</summary>
    public const float RangeYalms = 15f;

    /// <summary>Medicine recast group, tracked locally.</summary>
    public const float RecastSeconds = 360f;

    /// <summary>After the game refuses a use (blocked duty, unseen recast).</summary>
    public const float RetryBackoffSeconds = 10f;

    /// <summary>After another toon announces its cast: the 8s cast plus slack, so only one item is spent.</summary>
    public const float ClaimHoldOffSeconds = 12f;

    /// <summary>A cancelled cast spent nothing, so retry sooner than the refusal backoff.</summary>
    public const double CancelledRetrySeconds = 2.0;

    /// <summary>The 8s cast is planted, so this is longer than the rotation's cast grace to skip BMR micro-pauses.</summary>
    public const float MovementGraceSeconds = 0.5f;

    /// <summary>Inside the cast range so a step on arrival keeps the corpse in reach.</summary>
    public const float ApproachRangeYalms = 12f;

    /// <summary>
    /// The gates of <see cref="Decide"/> that say whether this toon should cast at all, without range, movement,
    /// casting or the refusal backoff.
    /// </summary>
    public static bool WantsApproach(in PhoenixDownSituation s)
        => s.Enabled
           && s.SelfAlive
           && s.InCombat
           && s.HealersPresent
           && s.AllHealersDead
           && !(s.SelfIsTank && !s.SelfIsDesignatedOffTank && s.LivingOthers > 0)
           && s.ItemCount > 0
           && s.SecondsSinceOwnUse >= RecastSeconds
           && s.SecondsSinceForeignClaim >= ClaimHoldOffSeconds
           && s.TargetFound;

    public static (bool Fire, string Reason) Decide(in PhoenixDownSituation s)
    {
        if (!s.Enabled)
            return (false, "disabled in settings");
        if (!s.SelfAlive)
            return (false, "self dead");
        if (!s.InCombat)
            return (false, "not in combat — normal raises own this");
        if (!s.HealersPresent)
            return (false, "no healers in party");
        if (!s.AllHealersDead)
            return (false, "a healer lives");

        // The main tank never hardcasts this while anyone else lives; a designated off-tank may.
        if (s.SelfIsTank && !s.SelfIsDesignatedOffTank && s.LivingOthers > 0)
            return (false, "tank holds Phoenix Down unless last alive");

        if (s.ItemCount == 0)
            return (false, "no Phoenix Down in inventory");
        if (s.SecondsSinceOwnUse < RecastSeconds)
            return (false, $"item recast rolling ({RecastSeconds - s.SecondsSinceOwnUse:F0}s)");
        if (s.SecondsSinceOwnAttempt < RetryBackoffSeconds)
            return (false, "backing off after a refused use");
        if (s.SecondsSinceForeignClaim < ClaimHoldOffSeconds)
            return (false, "another toon is casting one");
        if (!s.TargetFound)
            return (false, "no raisable dead healer (raise already pending?)");
        if (s.TargetDistanceYalms > RangeYalms)
            return (false, $"dead healer {s.TargetDistanceYalms:F0}y away — out of {RangeYalms:F0}y range");
        if (s.SelfCasting)
            return (false, "already casting");
        if (s.IsMoving)
            return (false, "moving — the 8s hardcast needs stillness");

        return (true, "firing");
    }
}

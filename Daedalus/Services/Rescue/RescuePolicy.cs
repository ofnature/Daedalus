namespace Daedalus.Services.Rescue;

/// <summary>
/// Healer-side state. The target's danger is the sender's call, since only its hints leave out assigned
/// soaks; the healer checks only what it knows locally.
/// </summary>
/// <param name="ActivationRemainingSeconds">Sender's time to activation minus the request age.</param>
/// <param name="SecondsSinceClaimByOther">MaxValue when no claim was seen.</param>
/// <param name="TargetKnockbackImmune">The healer's own status read; the sender's flag is only a hint.</param>
/// <param name="SelfActivationInSeconds">Soonest activation in the healer's own hints.</param>
/// <param name="HeightDeltaYalms">Absolute Y difference; BMR models zones, not ledges.</param>
/// <param name="SecondsSinceTargetLastPulled">MaxValue when never pulled.</param>
public readonly record struct RescueSituation(
    bool AutoRescueEnabled,
    bool SelfAlive,
    bool RescueLearned,
    bool RescueReady,
    float RequestAgeSeconds,
    float ActivationRemainingSeconds,
    float SecondsSinceClaimByOther,
    bool ElectionSatisfied,
    bool TargetAlive,
    bool TargetInLocalParty,
    float TargetDistanceYalms,
    bool TargetKnockbackImmune,
    bool SelfPositionSafe,
    float SelfActivationInSeconds,
    float HeightDeltaYalms,
    float SecondsSinceTargetLastPulled);

/// <summary>Gating for the Rescue pull; the reason names the first check that failed.</summary>
public static class RescuePolicy
{
    /// <summary>1y inside Rescue's 30y so server-side position drift cannot void the cast.</summary>
    public const float MaxPullRangeYalms = 29f;

    /// <summary>The server takes the target's position when the effect applies, so a later pull lands after the hit.</summary>
    public const float AbortSeconds = 0.4f;

    /// <summary>The healer's own spot is the destination and must not activate within this.</summary>
    public const float DestSafetyActivationSeconds = 2.5f;

    public const float MaxHeightDeltaYalms = 3f;

    public const float PerTargetRepullCooldownSeconds = 10f;

    public const float ClaimHoldOffSeconds = 3f;

    /// <summary>Senders repeat every 0.25s, so a live request is never older than one dropped datagram.</summary>
    public const float RequestTtlSeconds = 0.75f;

    public static (bool Fire, string Reason) Decide(in RescueSituation s)
    {
        if (!s.AutoRescueEnabled)
            return (false, "auto rescue disabled");
        if (!s.SelfAlive)
            return (false, "self dead");
        if (!s.RescueLearned)
            return (false, "Rescue not learned");
        if (!s.RescueReady)
            return (false, "Rescue on cooldown");
        if (s.RequestAgeSeconds > RequestTtlSeconds)
            return (false, "request stale — toon escaped or died");
        if (s.SecondsSinceClaimByOther < ClaimHoldOffSeconds)
            return (false, "another healer claimed this pull");
        if (!s.ElectionSatisfied)
            return (false, "holding for a higher-ranked healer");
        if (!s.TargetAlive)
            return (false, "target died");
        if (!s.TargetInLocalParty)
            return (false, "target not in this party");
        if (s.TargetKnockbackImmune)
            return (false, "target knockback-immune — the pull would no-op");
        if (s.TargetDistanceYalms > MaxPullRangeYalms)
            return (false, $"target {s.TargetDistanceYalms:F0}y away — beyond {MaxPullRangeYalms:F0}y");
        if (s.HeightDeltaYalms > MaxHeightDeltaYalms)
            return (false, "height gap — ledge guard");
        if (!s.SelfPositionSafe)
            return (false, "own position unsafe — nowhere good to pull to");
        if (s.SelfActivationInSeconds <= DestSafetyActivationSeconds)
            return (false, $"own spot activates in {s.SelfActivationInSeconds:F1}s — not a destination");
        if (s.ActivationRemainingSeconds <= AbortSeconds)
            return (false, "too late — the pull would land after the hit");
        if (s.SecondsSinceTargetLastPulled < PerTargetRepullCooldownSeconds)
            return (false, "target was pulled seconds ago — not chain-yanking");

        return (true, "firing");
    }
}

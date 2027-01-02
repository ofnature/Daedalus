using Daedalus.Config;

namespace Daedalus.Rotation.Phantom;

public enum VariantRaiseDecision
{
    None,
    RaiseHealer,
    RaiseOther,
}

/// <summary>Decision predicates for the variant duty-action layer.</summary>
public static class VariantBandRules
{
    /// <summary>Reapply Spirit Dart when our Sustained Damage has this many seconds left.</summary>
    public const float DartRefreshSeconds = 3f;

    /// <summary>The 30s DoT is not worth it on a target dying sooner than this.</summary>
    public const float DartMinTtkSeconds = 8f;

    /// <summary>Anyone below the threshold qualifies; the caller picks the lowest.</summary>
    public static bool ShouldCure(VariantConfig cfg, float hpPct)
        => hpPct < cfg.CureHpPct;

    public static bool CureTargetAllowed(VariantConfig cfg, bool isSelf)
        => isSelf || !cfg.CureSelfOnly;

    /// <summary>Refresh only near expiry, and skip targets about to die (float.MaxValue is unknown and fires).</summary>
    public static bool ShouldMaintainDart(VariantConfig cfg, float dotRemainingSeconds, float targetTtkSeconds)
        => cfg.UseSpiritDart
           && dotRemainingSeconds < DartRefreshSeconds
           && targetTtkSeconds >= DartMinTtkSeconds;

    /// <summary>
    /// The layer takes the GCD ahead of the job, so it yields while the job has a raise to cast or the job's
    /// raise never goes out.
    /// </summary>
    public static bool ShouldYieldGcdForRaise(bool jobCanRaise, bool raisableCorpseInRange)
        => jobCanRaise && raisableCorpseInRange;

    public static bool ShouldRampart(VariantConfig cfg, bool inCombat, bool buffActive)
        => cfg.UseRampart && inCombat && (cfg.RampartSpamOnCooldown || !buffActive);

    /// <summary>
    /// Seconds a dead non-healer is left to a living healer before the variant raise steps in: long enough for
    /// a Swiftcast raise or an 8s hardcast, short enough that the body has not released.
    /// </summary>
    public const float LivingHealerGraceSeconds = 10f;

    /// <summary>
    /// A dead healer is always raised (healers cannot slot Variant Raise). Dead non-healers are left to a living
    /// healer; only with no healer alive does the variant raise take them.
    /// </summary>
    public static VariantRaiseDecision DecideRaise(
        VariantConfig cfg, bool deadHealerPresent, bool deadOtherPresent, bool livingHealerPresent)
    {
        if (!cfg.UseRaise)
            return VariantRaiseDecision.None;
        if (deadHealerPresent)
            return VariantRaiseDecision.RaiseHealer;
        if (deadOtherPresent && !livingHealerPresent)
            return VariantRaiseDecision.RaiseOther;
        return VariantRaiseDecision.None;
    }
}

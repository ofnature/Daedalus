using System;

namespace Daedalus.Config;

/// <summary>Preset triage strategies for choosing healing targets.</summary>
public enum TriagePreset
{
    Balanced,
    TankFocus,
    /// <summary>Whoever is taking the most damage.</summary>
    SpreadDamage,
    /// <summary>Lowest HP members, for raid-wide damage.</summary>
    RaidWide,
    /// <summary>Lower priority for shielded or mitigated targets.</summary>
    ShieldAware,
    /// <summary>Targets about to die (low time-to-death).</summary>
    UrgencyBased,
    /// <summary>Uses CustomTriageWeights.</summary>
    Custom
}

/// <summary>Triage scoring weights; the core four should sum to about 1.0.</summary>
public sealed class TriageWeights
{
    private float _damageRate = 0.35f;
    public float DamageRate
    {
        get => _damageRate;
        set => _damageRate = Math.Clamp(value, 0f, 1f);
    }

    private float _tankBonus = 0.25f;
    public float TankBonus
    {
        get => _tankBonus;
        set => _tankBonus = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Weight for missing HP fraction.</summary>
    private float _missingHp = 0.30f;
    public float MissingHp
    {
        get => _missingHp;
        set => _missingHp = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Weight for rising damage intake.</summary>
    private float _damageAcceleration = 0.10f;
    public float DamageAcceleration
    {
        get => _damageAcceleration;
        set => _damageAcceleration = Math.Clamp(value, 0f, 1f);
    }


    /// <summary>Lowers priority of shielded targets.</summary>
    private float _shieldPenalty = 0f;
    public float ShieldPenalty
    {
        get => _shieldPenalty;
        set => _shieldPenalty = Math.Clamp(value, 0f, 0.5f);
    }

    /// <summary>Lowers priority of mitigated targets.</summary>
    private float _mitigationPenalty = 0f;
    public float MitigationPenalty
    {
        get => _mitigationPenalty;
        set => _mitigationPenalty = Math.Clamp(value, 0f, 0.5f);
    }

    /// <summary>Raises priority of healers, to keep the co-healer alive.</summary>
    private float _healerBonus = 0f;
    public float HealerBonus
    {
        get => _healerBonus;
        set => _healerBonus = Math.Clamp(value, 0f, 0.5f);
    }

    /// <summary>Weight for time-to-death urgency.</summary>
    private float _ttdUrgency = 0f;
    public float TtdUrgency
    {
        get => _ttdUrgency;
        set => _ttdUrgency = Math.Clamp(value, 0f, 0.5f);
    }

    public static TriageWeights Balanced => new()
        { DamageRate = 0.35f, TankBonus = 0.25f, MissingHp = 0.30f, DamageAcceleration = 0.10f };

    public static TriageWeights TankFocus => new()
        { DamageRate = 0.25f, TankBonus = 0.45f, MissingHp = 0.20f, DamageAcceleration = 0.10f };

    public static TriageWeights SpreadDamage => new()
        { DamageRate = 0.45f, TankBonus = 0.10f, MissingHp = 0.30f, DamageAcceleration = 0.15f };

    public static TriageWeights RaidWide => new()
        { DamageRate = 0.20f, TankBonus = 0.10f, MissingHp = 0.50f, DamageAcceleration = 0.20f };

    public static TriageWeights ShieldAware => new()
    {
        DamageRate = 0.30f, TankBonus = 0.20f, MissingHp = 0.25f, DamageAcceleration = 0.05f,
        ShieldPenalty = 0.10f, MitigationPenalty = 0.05f, HealerBonus = 0.05f
    };

    public static TriageWeights UrgencyBased => new()
    {
        DamageRate = 0.25f, TankBonus = 0.15f, MissingHp = 0.20f, DamageAcceleration = 0.10f,
        ShieldPenalty = 0.05f, MitigationPenalty = 0.05f, HealerBonus = 0.05f, TtdUrgency = 0.15f
    };

    public static TriageWeights FromPreset(TriagePreset preset) => preset switch
    {
        TriagePreset.Balanced => Balanced,
        TriagePreset.TankFocus => TankFocus,
        TriagePreset.SpreadDamage => SpreadDamage,
        TriagePreset.RaidWide => RaidWide,
        TriagePreset.ShieldAware => ShieldAware,
        TriagePreset.UrgencyBased => UrgencyBased,
        _ => Balanced
    };
}

/// <summary>WHM healing spells and thresholds.</summary>
public sealed class HealingConfig
{
    public bool EnableCure { get; set; } = true;
    public bool EnableCureII { get; set; } = true;

    public bool EnableMedica { get; set; } = true;
    public bool EnableMedicaII { get; set; } = true;
    public bool EnableMedicaIII { get; set; } = true;
    public bool EnableCureIII { get; set; } = true;

    public bool EnableAfflatusSolace { get; set; } = true;
    public bool EnableAfflatusRapture { get; set; } = true;

    public LilyGenerationStrategy LilyStrategy { get; set; } = LilyGenerationStrategy.Balanced;

    /// <summary>With the Conservative lily strategy, lily heals are preferred only below this HP fraction.</summary>
    private float _conservativeLilyHpThreshold = 0.75f;
    public float ConservativeLilyHpThreshold
    {
        get => _conservativeLilyHpThreshold;
        set => _conservativeLilyHpThreshold = Math.Clamp(value, 0.1f, 0.95f);
    }

    /// <summary>
    /// At 2 Blood Lilies, use lily heals more freely to build the third for Afflatus Misery (1240p AoE) before
    /// combat ends.
    /// </summary>
    public bool EnableAggressiveLilyFlush { get; set; } = true;

    /// <summary>At 3/3 Lilies, use a lily heal on anyone with any damage so regeneration (1 per 20s) is not wasted.</summary>
    public bool EnableLilyCapPrevention { get; set; } = true;

    public bool EnableRegen { get; set; } = true;

    /// <summary>Apply Regen at a higher HP threshold during heavy damage so it ticks before the damage lands.</summary>
    public bool EnableDynamicRegenThreshold { get; set; } = true;

    /// <summary>HP fraction at which Regen goes on during heavy damage, instead of the normal 0.90.</summary>
    private float _regenHighDamageThreshold = 0.95f;
    public float RegenHighDamageThreshold
    {
        get => _regenHighDamageThreshold;
        set => _regenHighDamageThreshold = Math.Clamp(value, 0.85f, 1f);
    }

    /// <summary>Damage per second on the target at or above which <see cref="RegenHighDamageThreshold"/> applies.</summary>
    private float _regenHighDamageDpsThreshold = 300f;
    public float RegenHighDamageDpsThreshold
    {
        get => _regenHighDamageDpsThreshold;
        set => _regenHighDamageDpsThreshold = Math.Clamp(value, 0f, 2000f);
    }

    public bool EnableTetragrammaton { get; set; } = true;
    public bool EnableBenediction { get; set; } = true;
    public bool EnableAssize { get; set; } = true;
    public bool EnableAsylum { get; set; } = true;

    /// <summary>Use Assize as a healing oGCD in weave windows when the party needs healing, not only for damage.</summary>
    public bool EnableAssizeHealing { get; set; } = true;

    /// <summary>Injured party members needed for Assize as healing.</summary>
    private int _assizeHealingMinTargets = 3;
    public int AssizeHealingMinTargets
    {
        get => _assizeHealingMinTargets;
        set => _assizeHealingMinTargets = Math.Clamp(value, 1, 8);
    }

    /// <summary>Party average HP fraction below which Assize is used as healing.</summary>
    private float _assizeHealingHpThreshold = 0.85f;
    public float AssizeHealingHpThreshold
    {
        get => _assizeHealingHpThreshold;
        set => _assizeHealingHpThreshold = Math.Clamp(value, 0.5f, 0.95f);
    }

    /// <summary>Weigh damage intake with current HP when picking targets (see TriagePreset and CustomTriageWeights).</summary>
    public bool UseDamageIntakeTriage { get; set; } = true;

    public TriagePreset TriagePreset { get; set; } = TriagePreset.Balanced;

    /// <summary>Used when TriagePreset is Custom.</summary>
    public TriageWeights CustomTriageWeights { get; set; } = new();

    public TriageWeights GetEffectiveTriageWeights() => TriagePreset == TriagePreset.Custom
        ? CustomTriageWeights
        : TriageWeights.FromPreset(TriagePreset);

    /// <summary>
    /// Party members below the AoE threshold needed for an AoE heal. With
    /// <see cref="AutoAdjustAoEHealMinTargetsByPartySize"/> on, parties of 4 or fewer use 2 and parties of 8 or
    /// more use 3, whatever this says.
    /// </summary>
    private int _aoEHealMinTargets = 3;
    public int AoEHealMinTargets
    {
        get => _aoEHealMinTargets;
        set => _aoEHealMinTargets = Math.Clamp(value, 1, 8);
    }

    /// <summary>
    /// AoE heal targets follow party size (2 up to 4 members, 3 from 8). <see cref="AoEHealMinTargets"/> applies
    /// when off or for parties of 5 to 7.
    /// </summary>
    public bool AutoAdjustAoEHealMinTargetsByPartySize { get; set; } = true;

    /// <summary>Predicted HP fraction below which a member counts toward the AoE heal minimum.</summary>
    private float _aoEHealHpThreshold = 0.85f;
    public float AoEHealHpThreshold
    {
        get => _aoEHealHpThreshold;
        set => _aoEHealHpThreshold = Math.Clamp(value, 0.5f, 1.0f);
    }

    /// <summary>Target HP fraction below which Benediction is used.</summary>
    private float _benedictionEmergencyThreshold = 0.30f;
    public float BenedictionEmergencyThreshold
    {
        get => _benedictionEmergencyThreshold;
        set => _benedictionEmergencyThreshold = Math.Clamp(value, 0.1f, 0.9f);
    }


    /// <summary>Allow Benediction at a higher HP threshold when the target takes sustained heavy damage.</summary>
    public bool EnableProactiveBenediction { get; set; } = true;

    /// <summary>HP fraction for proactive Benediction, once the damage rate passes ProactiveBenedictionDamageRate.</summary>
    private float _proactiveBenedictionHpThreshold = 0.60f;
    public float ProactiveBenedictionHpThreshold
    {
        get => _proactiveBenedictionHpThreshold;
        set => _proactiveBenedictionHpThreshold = Math.Clamp(value, 0.1f, 0.9f);
    }

    /// <summary>Target damage per second at or above which proactive Benediction is allowed.</summary>
    private float _proactiveBenedictionDamageRate = 500f;
    public float ProactiveBenedictionDamageRate
    {
        get => _proactiveBenedictionDamageRate;
        set => _proactiveBenedictionDamageRate = Math.Clamp(value, 0f, 5000f);
    }


    /// <summary>Allow more Tetragrammaton overheal during damage spikes.</summary>
    public bool EnableDynamicTetragrammatonOverheal { get; set; } = true;

    /// <summary>
    /// Tetragrammaton overheal limit during spikes, as a multiple of missing HP. Outside spikes the limit is 1.5x.
    /// </summary>
    private float _tetragrammatonSpikeOverhealMultiplier = 2.0f;
    public float TetragrammatonSpikeOverhealMultiplier
    {
        get => _tetragrammatonSpikeOverhealMultiplier;
        set => _tetragrammatonSpikeOverhealMultiplier = Math.Clamp(value, 1.0f, 5.0f);
    }

    /// <summary>HP fraction below which emergency oGCD heals (Tetragrammaton) are prioritised.</summary>
    private float _ogcdEmergencyThreshold = 0.65f;
    public float OgcdEmergencyThreshold
    {
        get => _ogcdEmergencyThreshold;
        set => _ogcdEmergencyThreshold = Math.Clamp(value, 0.1f, 0.9f);
    }


    /// <summary>Factor current MP and conservation status into heal selection.</summary>
    public bool EnableMpAwareSpellSelection { get; set; } = true;

    /// <summary>In MP conservation mode, prefer lily heals over MP heals, overriding the lily strategy.</summary>
    public bool PreferLiliesInConservationMode { get; set; } = true;

    /// <summary>Not read; kept so existing config files load. Cure I is never picked once Cure II is unlocked.</summary>
    public bool PreferCureInConservationMode { get; set; } = true;

    /// <summary>HP fraction below which damage stops for an emergency GCD heal.</summary>
    private float _gcdEmergencyThreshold = 0.40f;
    public float GcdEmergencyThreshold
    {
        get => _gcdEmergencyThreshold;
        set => _gcdEmergencyThreshold = Math.Clamp(value, 0.1f, 0.9f);
    }

    /// <summary>Swiftcast the emergency GCD heal at the GCD-emergency threshold so it lands at once and while moving.</summary>
    public bool UseSwiftcastForEmergencyHeal { get; set; } = true;

    /// <summary>
    /// When several members are critically low at once, AoE heal handlers skip their min-target and average-HP
    /// gates and the cross-healer AoE reservation, and AoE recovery outranks single-target triage.
    /// </summary>
    public bool ForceGroupHealsInEmergency { get; set; } = true;


    /// <summary>Start healing before a detected damage spike lands when the target is projected to drop too low.</summary>
    public bool EnablePreemptiveHealing { get; set; } = true;

    /// <summary>Projected HP fraction below which preemptive healing starts.</summary>
    private float _preemptiveHealingThreshold = 0.35f;
    public float PreemptiveHealingThreshold
    {
        get => _preemptiveHealingThreshold;
        set => _preemptiveHealingThreshold = Math.Clamp(value, 0.1f, 0.8f);
    }


    /// <summary>Pattern confidence needed before a spike is predicted.</summary>
    private float _spikePatternConfidenceThreshold = 0.6f;
    public float SpikePatternConfidenceThreshold
    {
        get => _spikePatternConfidenceThreshold;
        set => _spikePatternConfidenceThreshold = Math.Clamp(value, 0.3f, 0.95f);
    }

    /// <summary>Seconds ahead spike predictions are considered.</summary>
    private float _spikePredictionLookahead = 2.0f;
    public float SpikePredictionLookahead
    {
        get => _spikePredictionLookahead;
        set => _spikePredictionLookahead = Math.Clamp(value, 0.5f, 5.0f);
    }

    /// <summary>Project damage over the planned heal's cast time instead of a fixed window.</summary>
    public bool UseSpellCastTimeForLookahead { get; set; } = true;

    /// <summary>Lower bound in seconds on that projection, so instant heals still look ahead.</summary>
    private float _minPreemptiveLookahead = 0.5f;
    public float MinPreemptiveLookahead
    {
        get => _minPreemptiveLookahead;
        set => _minPreemptiveLookahead = Math.Clamp(value, 0f, 2f);
    }


    /// <summary>Score every valid heal on several factors and take the highest, instead of tier-based selection.</summary>
    public bool EnableScoredHealSelection { get; set; } = false;

    /// <summary>Used only when EnableScoredHealSelection is on.</summary>
    public HealingScoreWeights ScoreWeights { get; set; } = new();


    /// <summary>Rank targets with falling HP above targets at the same HP that are stable or rising.</summary>
    public bool EnableSurvivabilityTrending { get; set; } = true;

    /// <summary>Priority bonus for targets whose HP trend is Falling or Critical.</summary>
    private float _fallingTargetUrgencyBonus = 0.2f;
    public float FallingTargetUrgencyBonus
    {
        get => _fallingTargetUrgencyBonus;
        set => _fallingTargetUrgencyBonus = Math.Clamp(value, 0f, 0.5f);
    }

    /// <summary>Extra priority bonus when estimated time-to-death is below LowTtdThresholdSeconds.</summary>
    private float _lowTtdUrgencyBonus = 0.4f;
    public float LowTtdUrgencyBonus
    {
        get => _lowTtdUrgencyBonus;
        set => _lowTtdUrgencyBonus = Math.Clamp(value, 0f, 1f);
    }

    private float _lowTtdThresholdSeconds = 3f;
    public float LowTtdThresholdSeconds
    {
        get => _lowTtdThresholdSeconds;
        set => _lowTtdThresholdSeconds = Math.Clamp(value, 1f, 10f);
    }


    /// <summary>Lower predicted HP slightly so heal crits do not make predictions too high.</summary>
    public bool EnableCritVarianceReduction { get; set; } = true;

    /// <summary>Fraction taken off heal predictions for crit variance.</summary>
    private float _critVarianceReduction = 0.08f;
    public float CritVarianceReduction
    {
        get => _critVarianceReduction;
        set => _critVarianceReduction = Math.Clamp(value, 0f, 0.25f);
    }


    /// <summary>Single-target heals that would overheal by more than this fraction are rejected.</summary>
    private float _singleTargetOverhealTolerance = 0.02f;
    public float SingleTargetOverhealTolerance
    {
        get => _singleTargetOverhealTolerance;
        set => _singleTargetOverhealTolerance = Math.Clamp(value, 0f, 0.20f);
    }

    /// <summary>
    /// Not read; kept so existing config files load. The check rejected members counted as needing AoE healing,
    /// because Lv100 heal amounts far exceed missing HP at 80-84%.
    /// </summary>
    public bool EnableAoEOverhealCheck { get; set; } = false;

    /// <summary>AoE heals that would overheal by more than this fraction are rejected.</summary>
    private float _aoEOverhealTolerance = 0.15f;
    public float AoEOverhealTolerance
    {
        get => _aoEOverhealTolerance;
        set => _aoEOverhealTolerance = Math.Clamp(value, 0f, 0.50f);
    }


    /// <summary>Prefer instant lily heals more when the target takes heavy sustained damage.</summary>
    public bool EnableDamageAwareLilySelection { get; set; } = true;

    /// <summary>Target damage per second at or above which lily heals are preferred whatever the lily strategy.</summary>
    private float _aggressiveLilyDamageRate = 400f;
    public float AggressiveLilyDamageRate
    {
        get => _aggressiveLilyDamageRate;
        set => _aggressiveLilyDamageRate = Math.Clamp(value, 0f, 2000f);
    }

    /// <summary>Target damage per second at or above which lily heals are allowed at higher HP.</summary>
    private float _moderateLilyDamageRate = 200f;
    public float ModerateLilyDamageRate
    {
        get => _moderateLilyDamageRate;
        set => _moderateLilyDamageRate = Math.Clamp(value, 0f, 2000f);
    }


    /// <summary>Detect other healers in the party and heal less aggressively to avoid double-healing.</summary>
    public bool EnableCoHealerAwareness { get; set; } = true;

    /// <summary>
    /// This toon's healer role; each Daedalus instance sets its own. With detection alone two healers each see a
    /// co-healer and both defer GCD heals, so set one Main (never defers) and one Co (defers non-critical GCD heals).
    /// </summary>
    public HealerRoleAssignment HealerRole { get; set; } = HealerRoleAssignment.Auto;

    /// <summary>
    /// With a co-healer present, leave non-critical GCD heals to the Main healer and oGCDs; targets below the
    /// GCD-emergency threshold still get a GCD heal. Combines with <see cref="HealerRole"/>. WHM only; AST and SGE
    /// have their own copies.
    /// </summary>
    public bool RestrictGcdHealsWithCoHealer { get; set; } = true;

    /// <summary>Healing thresholds are multiplied by this while a co-healer is active.</summary>
    private float _coHealerThresholdMultiplier = 0.85f;
    public float CoHealerThresholdMultiplier
    {
        get => _coHealerThresholdMultiplier;
        set => _coHealerThresholdMultiplier = Math.Clamp(value, 0.5f, 1f);
    }

    /// <summary>Seconds since the co-healer's last heal within which it counts as active.</summary>
    private float _coHealerActiveWindow = 10f;
    public float CoHealerActiveWindow
    {
        get => _coHealerActiveWindow;
        set => _coHealerActiveWindow = Math.Clamp(value, 3f, 30f);
    }

    /// <summary>Skip a heal when the co-healer's pending heal covers this fraction of the target's missing HP.</summary>
    private float _coHealerPendingHealThreshold = 0.7f;
    public float CoHealerPendingHealThreshold
    {
        get => _coHealerPendingHealThreshold;
        set => _coHealerPendingHealThreshold = Math.Clamp(value, 0.3f, 1f);
    }


    /// <summary>Detect raidwide and tank buster patterns for proactive mitigation and healing.</summary>
    public bool EnableMechanicAwareness { get; set; } = true;

    /// <summary>Party members hit for damage to count as a raidwide.</summary>
    private int _raidwideMinTargets = 4;
    public int RaidwideMinTargets
    {
        get => _raidwideMinTargets;
        set => _raidwideMinTargets = Math.Clamp(value, 2, 8);
    }

    /// <summary>Damage per target, as a fraction of max HP, to count as a raidwide.</summary>
    private float _raidwideMinDamagePercent = 0.03f;
    public float RaidwideMinDamagePercent
    {
        get => _raidwideMinDamagePercent;
        set => _raidwideMinDamagePercent = Math.Clamp(value, 0.01f, 0.2f);
    }

    /// <summary>Damage, as a fraction of max HP, to count as a tank buster.</summary>
    private float _tankBusterMinDamagePercent = 0.15f;
    public float TankBusterMinDamagePercent
    {
        get => _tankBusterMinDamagePercent;
        set => _tankBusterMinDamagePercent = Math.Clamp(value, 0.05f, 0.5f);
    }

    /// <summary>Seconds ahead a predicted raidwide or tank buster triggers shields and mitigation.</summary>
    private float _mechanicPreparationWindow = 3f;
    public float MechanicPreparationWindow
    {
        get => _mechanicPreparationWindow;
        set => _mechanicPreparationWindow = Math.Clamp(value, 1f, 5f);
    }

    /// <summary>Pattern confidence needed before a mechanic is predicted.</summary>
    private float _mechanicPatternConfidence = 0.6f;
    public float MechanicPatternConfidence
    {
        get => _mechanicPatternConfidence;
        set => _mechanicPatternConfidence = Math.Clamp(value, 0.3f, 0.95f);
    }


    /// <summary>Seconds before a raidwide at which shields and mitigation start.</summary>
    private float _raidwidePreparationWindow = 5f;
    public float RaidwidePreparationWindow
    {
        get => _raidwidePreparationWindow;
        set => _raidwidePreparationWindow = Math.Clamp(value, 2f, 10f);
    }

    /// <summary>Seconds before a tank buster at which Benison and Aquaveil start.</summary>
    private float _tankBusterPreparationWindow = 3f;
    public float TankBusterPreparationWindow
    {
        get => _tankBusterPreparationWindow;
        set => _tankBusterPreparationWindow = Math.Clamp(value, 1f, 6f);
    }

}

/// <summary>How GCD healing is split between two healers.</summary>
public enum HealerRoleAssignment
{
    /// <summary>Defer non-critical GCD heals whenever a co-healer is seen; with two healers both defer.</summary>
    Auto,

    /// <summary>Never defers non-critical GCD heals.</summary>
    Main,

    /// <summary>Defers non-critical GCD heals to the Main healer; keeps oGCDs, shields and damage.</summary>
    Co,
}

/// <summary>Weights for scored heal selection; they should sum to about 1.0.</summary>
public sealed class HealingScoreWeights
{
    /// <summary>Favours heal amount per potency.</summary>
    private float _potency = 0.20f;
    public float Potency
    {
        get => _potency;
        set => _potency = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Favours lilies and procs over MP heals.</summary>
    private float _mpEfficiency = 0.25f;
    public float MpEfficiency
    {
        get => _mpEfficiency;
        set => _mpEfficiency = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Favours lily heals while building Blood Lilies.</summary>
    private float _lilyBenefit = 0.15f;
    public float LilyBenefit
    {
        get => _lilyBenefit;
        set => _lilyBenefit = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Favours Cure II under Freecure.</summary>
    private float _freecureBonus = 0.15f;
    public float FreecureBonus
    {
        get => _freecureBonus;
        set => _freecureBonus = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Favours oGCDs in weave windows.</summary>
    private float _ogcdBonus = 0.10f;
    public float OgcdBonus
    {
        get => _ogcdBonus;
        set => _ogcdBonus = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Penalises heals that would overheal.</summary>
    private float _overhealPenalty = 0.15f;
    public float OverhealPenalty
    {
        get => _overhealPenalty;
        set => _overhealPenalty = Math.Clamp(value, 0f, 1f);
    }
}

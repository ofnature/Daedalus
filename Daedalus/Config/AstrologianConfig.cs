using System;

namespace Daedalus.Config;

public sealed class AstrologianConfig
{
    /// <summary>
    /// Config v6: moves thresholds still at an old default to the new oGCD-first default (GCD heals below the
    /// oGCD ones); values the player changed are left alone. Returns whether anything changed.
    /// </summary>
    public bool MigrateToOgcdFirstHealDefaults()
    {
        var changed = false;
        changed |= Move(ref _aspectedBeneficThreshold, 0.75f, 0.65f);
        changed |= Move(ref _aoeHealThreshold, 0.70f, 0.65f);
        changed |= Move(ref _earthlyStarDetonateThreshold, 0.65f, 0.75f);
        changed |= Move(ref _ladyOfCrownsThreshold, 0.60f, 0.75f);
        return changed;

        static bool Move(ref float value, float oldDefault, float newDefault)
        {
            if (Math.Abs(value - oldDefault) > 0.0005f)
                return false;
            value = newDefault;
            return true;
        }
    }

    #region Healing Toggles

    public bool EnableBenefic { get; set; } = true;

    public bool EnableBeneficII { get; set; } = true;

    public bool EnableAspectedBenefic { get; set; } = true;

    public bool EnableHelios { get; set; } = true;

    public bool EnableAspectedHelios { get; set; } = true;

    public bool EnableEssentialDignity { get; set; } = true;

    public bool EnableCelestialIntersection { get; set; } = true;

    public bool EnableCelestialOpposition { get; set; } = true;

    public bool EnableExaltation { get; set; } = true;

    public bool EnableHoroscope { get; set; } = true;

    public bool EnableMacrocosmos { get; set; } = true;

    /// <summary>
    /// With a co-healer present, leave non-critical Benefic and Helios line heals to oGCDs and the co-healer.
    /// Targets below the GCD-emergency threshold still get a GCD heal. No effect when solo-healing.
    /// </summary>
    public bool RestrictGcdHealsWithCoHealer { get; set; } = true;

    #endregion

    #region Healing Thresholds

    private float _beneficThreshold = 0.50f;
    public float BeneficThreshold
    {
        get => _beneficThreshold;
        set => _beneficThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _beneficIIThreshold = 0.60f;
    public float BeneficIIThreshold
    {
        get => _beneficIIThreshold;
        set => _beneficIIThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _aspectedBeneficThreshold = 0.65f;
    public float AspectedBeneficThreshold
    {
        get => _aspectedBeneficThreshold;
        set => _aspectedBeneficThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Essential Dignity threshold for the last charge, kept for emergencies. AST has 2 charges, so RSR's
    /// per-charge tiers (0.8 / 0.7 / 0.6) collapse to this and <see cref="EssentialDignitySpareChargeThreshold"/>.
    /// </summary>
    private float _essentialDignityThreshold = 0.60f;
    public float EssentialDignityThreshold
    {
        get => _essentialDignityThreshold;
        set => _essentialDignityThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Essential Dignity threshold while a spare charge is banked, so spare charges do not sit at cap.</summary>
    private float _essentialDignitySpareChargeThreshold = 0.70f;
    public float EssentialDignitySpareChargeThreshold
    {
        get => _essentialDignitySpareChargeThreshold;
        set => _essentialDignitySpareChargeThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _celestialIntersectionThreshold = 0.70f;
    public float CelestialIntersectionThreshold
    {
        get => _celestialIntersectionThreshold;
        set => _celestialIntersectionThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _exaltationThreshold = 0.75f;
    public float ExaltationThreshold
    {
        get => _exaltationThreshold;
        set => _exaltationThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Party members below the AoE threshold needed for Helios/Celestial Opposition.</summary>
    private int _aoeHealMinTargets = 3;
    public int AoEHealMinTargets
    {
        get => _aoeHealMinTargets;
        set => _aoeHealMinTargets = Math.Clamp(value, 1, 8);
    }

    /// <summary>Helios / Aspected Helios.</summary>
    private float _aoeHealThreshold = 0.65f;
    public float AoEHealThreshold
    {
        get => _aoeHealThreshold;
        set => _aoeHealThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Party average HP for Celestial Opposition. An oGCD, so it sits above <see cref="AoEHealThreshold"/> and goes
    /// before a GCD heal.
    /// </summary>
    private float _celestialOppositionThreshold = 0.75f;
    public float CelestialOppositionThreshold
    {
        get => _celestialOppositionThreshold;
        set => _celestialOppositionThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Earthly Star Settings

    public bool EnableEarthlyStar { get; set; } = true;

    public EarthlyStarPlacementStrategy StarPlacement { get; set; } = EarthlyStarPlacementStrategy.OnMainTank;

    /// <summary>Party average HP fraction at which Earthly Star is detonated.</summary>
    private float _earthlyStarDetonateThreshold = 0.75f;
    public float EarthlyStarDetonateThreshold
    {
        get => _earthlyStarDetonateThreshold;
        set => _earthlyStarDetonateThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Party members in range needed to detonate Earthly Star.</summary>
    private int _earthlyStarMinTargets = 3;
    public int EarthlyStarMinTargets
    {
        get => _earthlyStarMinTargets;
        set => _earthlyStarMinTargets = Math.Clamp(value, 1, 8);
    }

    /// <summary>Wait for Giant Dominance before detonating; off lets an immature star go when healing is urgent.</summary>
    public bool WaitForGiantDominance { get; set; } = true;

    /// <summary>
    /// Place Earthly Star on cooldown in combat, not only when the party is hurt; it detonates by itself on expiry.
    /// Off: reactive placement only.
    /// </summary>
    public bool EarthlyStarOnCooldown { get; set; } = true;

    /// <summary>HP below which an immature star is detonated. Used only when WaitForGiantDominance is on.</summary>
    private float _earthlyStarEmergencyThreshold = 0.40f;
    public float EarthlyStarEmergencyThreshold
    {
        get => _earthlyStarEmergencyThreshold;
        set => _earthlyStarEmergencyThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Horoscope Settings

    public bool AutoCastHoroscope { get; set; } = true;

    private float _horoscopeThreshold = 0.70f;
    public float HoroscopeThreshold
    {
        get => _horoscopeThreshold;
        set => _horoscopeThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Injured party members needed to detonate Horoscope.</summary>
    private int _horoscopeMinTargets = 3;
    public int HoroscopeMinTargets
    {
        get => _horoscopeMinTargets;
        set => _horoscopeMinTargets = Math.Clamp(value, 1, 8);
    }

    #endregion

    #region Macrocosmos Settings

    public bool AutoUseMacrocosmos { get; set; } = true;

    /// <summary>Party average HP fraction.</summary>
    private float _macrocosmosThreshold = 0.80f;
    public float MacrocosmosThreshold
    {
        get => _macrocosmosThreshold;
        set => _macrocosmosThreshold = Math.Clamp(value, 0f, 1f);
    }

    private int _macrocosmosMinTargets = 4;
    public int MacrocosmosMinTargets
    {
        get => _macrocosmosMinTargets;
        set => _macrocosmosMinTargets = Math.Clamp(value, 1, 8);
    }

    #endregion

    #region Neutral Sect Settings

    public bool EnableNeutralSect { get; set; } = true;

    public NeutralSectUsageStrategy NeutralSectStrategy { get; set; } = NeutralSectUsageStrategy.SaveForDamage;

    /// <summary>Party average HP fraction.</summary>
    private float _neutralSectThreshold = 0.65f;
    public float NeutralSectThreshold
    {
        get => _neutralSectThreshold;
        set => _neutralSectThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Sun Sign, the Lv100 follow-up.</summary>
    public bool EnableSunSign { get; set; } = true;

    #endregion

    #region Card Settings

    public bool EnableCards { get; set; } = true;

    public CardPlayStrategy CardStrategy { get; set; } = CardPlayStrategy.DpsFocused;

    /// <summary>The Bole: goes on the main tank, or an injured ally below this HP.</summary>
    private float _cardTankSupportThreshold = 0.80f;
    public float CardTankSupportThreshold
    {
        get => _cardTankSupportThreshold;
        set => _cardTankSupportThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>The Arrow, The Ewer, The Spire.</summary>
    private float _cardHealingThreshold = 0.80f;
    public float CardHealingThreshold
    {
        get => _cardHealingThreshold;
        set => _cardHealingThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Play held cards outside burst windows instead of sitting on them. Support cards still prefer valid targets,
    /// falling back to tank or self.
    /// </summary>
    public bool DumpCardsWhenIdle { get; set; } = true;

    /// <summary>Hold Balance/Spear/Lord for Divination unless the drift timer runs out or dump mode is on.</summary>
    public bool CardsUnderDivinationOnly { get; set; } = true;

    public bool DivinationOnBurst { get; set; } = true;

    /// <summary>Seconds before Draw comes off cooldown at which remaining cards are played.</summary>
    private float _expireCardsBeforeDrawSeconds = 3f;
    public float ExpireCardsBeforeDrawSeconds
    {
        get => _expireCardsBeforeDrawSeconds;
        set => _expireCardsBeforeDrawSeconds = Math.Clamp(value, 1f, 10f);
    }

    /// <summary>
    /// Hold routine GCD heals while Macrocosmos or a mature Earthly Star is up, since their release does that
    /// healing. Never holds the releases or oGCD heals.
    /// </summary>
    public bool EnableHealingLockout { get; set; } = true;

    /// <summary>Lightspeed in burst and post-Divination windows, on top of the strategy.</summary>
    public bool LightspeedDuringBurst { get; set; } = true;

    /// <summary>Astral Draw before the pull when pull intent is detected.</summary>
    public bool PrePullAstralDraw { get; set; } = true;

    /// <summary>Earthly Star before the pull when pull intent is detected.</summary>
    public bool PrePullEarthlyStar { get; set; } = true;

    public bool EnableMinorArcana { get; set; } = true;

    public MinorArcanaUsageStrategy MinorArcanaStrategy { get; set; } = MinorArcanaUsageStrategy.OnCooldown;

    private float _ladyOfCrownsThreshold = 0.75f;
    public float LadyOfCrownsThreshold
    {
        get => _ladyOfCrownsThreshold;
        set => _ladyOfCrownsThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableDivination { get; set; } = true;

    /// <summary>Off by default: Dawntrail removed the seal system.</summary>
    public bool EnableAstrodyne { get; set; } = false;

    private int _astrodyneMinSeals = 2;
    public int AstrodyneMinSeals
    {
        get => _astrodyneMinSeals;
        set => _astrodyneMinSeals = Math.Clamp(value, 1, 3);
    }

    public bool EnableOracle { get; set; } = true;

    #endregion

    #region Synastry Settings

    public bool EnableSynastry { get; set; } = true;

    private float _synastryThreshold = 0.50f;
    public float SynastryThreshold
    {
        get => _synastryThreshold;
        set => _synastryThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Lightspeed Settings

    public bool EnableLightspeed { get; set; } = true;

    public LightspeedUsageStrategy LightspeedStrategy { get; set; } = LightspeedUsageStrategy.OnCooldown;

    #endregion

    #region Collective Unconscious Settings

    /// <summary>Collective Unconscious is channelled and can interrupt other actions.</summary>
    public bool EnableCollectiveUnconscious { get; set; } = false;

    /// <summary>Party average HP fraction.</summary>
    private float _collectiveUnconsciousThreshold = 0.50f;
    public float CollectiveUnconsciousThreshold
    {
        get => _collectiveUnconsciousThreshold;
        set => _collectiveUnconsciousThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Damage Settings

    /// <summary>Malefic line.</summary>
    public bool EnableSingleTargetDamage { get; set; } = true;

    /// <summary>Gravity.</summary>
    public bool EnableAoEDamage { get; set; } = true;

    public bool EnableDot { get; set; } = true;

    /// <summary>Seconds left on the DoT at which it is refreshed.</summary>
    private float _dotRefreshThreshold = 3f;
    public float DotRefreshThreshold
    {
        get => _dotRefreshThreshold;
        set => _dotRefreshThreshold = Math.Clamp(value, 0f, 10f);
    }

    private int _aoeDamageMinTargets = 3;
    public int AoEDamageMinTargets
    {
        get => _aoeDamageMinTargets;
        set => _aoeDamageMinTargets = Math.Clamp(value, 1, 10);
    }

    #endregion

}

public enum EarthlyStarPlacementStrategy
{
    /// <summary>On the main tank's position.</summary>
    OnMainTank,

    OnSelf,

    Manual
}

public enum CardPlayStrategy
{
    /// <summary>The highest-contributing DPS.</summary>
    DpsFocused,

    Balanced,

    SafetyFocused
}

public enum MinorArcanaUsageStrategy
{
    /// <summary>Lady of Crowns for emergency healing only.</summary>
    EmergencyOnly,

    OnCooldown,

    SaveForBurst
}

public enum NeutralSectUsageStrategy
{
    OnCooldown,

    /// <summary>Save for high damage phases.</summary>
    SaveForDamage,

    Manual
}

public enum LightspeedUsageStrategy
{
    OnCooldown,

    /// <summary>Save for movement-heavy phases.</summary>
    SaveForMovement,

    /// <summary>Save for raises.</summary>
    SaveForRaise
}

using System;

namespace Daedalus.Config;

public sealed class ScholarConfig
{
    #region Healing Toggles

    public bool EnablePhysick { get; set; } = true;

    public bool EnableAdloquium { get; set; } = true;

    public bool EnableSuccor { get; set; } = true;

    public bool EnableLustrate { get; set; } = true;

    public bool EnableExcogitation { get; set; } = true;

    public bool EnableIndomitability { get; set; } = true;

    public bool EnableProtraction { get; set; } = true;

    public bool EnableRecitation { get; set; } = true;

    #endregion

    #region Healing Thresholds

    private float _physickThreshold = 0.50f;
    public float PhysickThreshold
    {
        get => _physickThreshold;
        set => _physickThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _adloquiumThreshold = 0.65f;
    public float AdloquiumThreshold
    {
        get => _adloquiumThreshold;
        set => _adloquiumThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _lustrateThreshold = 0.55f;
    public float LustrateThreshold
    {
        get => _lustrateThreshold;
        set => _lustrateThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _excogitationThreshold = 0.85f;
    public float ExcogitationThreshold
    {
        get => _excogitationThreshold;
        set => _excogitationThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Party members below <see cref="AoEHealThreshold"/> needed for Succor or Indomitability.</summary>
    private int _aoeHealMinTargets = 3;
    public int AoEHealMinTargets
    {
        get => _aoeHealMinTargets;
        set => _aoeHealMinTargets = Math.Clamp(value, 1, 8);
    }

    private float _aoeHealThreshold = 0.70f;
    public float AoEHealThreshold
    {
        get => _aoeHealThreshold;
        set => _aoeHealThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Shield Settings

    public bool EnableEmergencyTactics { get; set; } = true;

    private float _emergencyTacticsThreshold = 0.40f;
    public float EmergencyTacticsThreshold
    {
        get => _emergencyTacticsThreshold;
        set => _emergencyTacticsThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableDeploymentTactics { get; set; } = true;

    /// <summary>Party members that would receive the spread shield.</summary>
    private int _deploymentMinTargets = 4;
    public int DeploymentMinTargets
    {
        get => _deploymentMinTargets;
        set => _deploymentMinTargets = Math.Clamp(value, 2, 8);
    }

    public bool AvoidOverwritingSageShields { get; set; } = true;

    #endregion

    #region Aetherflow Settings

    /// <summary>Stacks kept for emergency healing. Trial and raid duty profiles set 1 to 2.</summary>
    private int _aetherflowReserve = 0;
    public int AetherflowReserve
    {
        get => _aetherflowReserve;
        set => _aetherflowReserve = Math.Clamp(value, 0, 3);
    }

    public AetherflowUsageStrategy AetherflowStrategy { get; set; } = AetherflowUsageStrategy.Balanced;

    public bool EnableEnergyDrain { get; set; } = true;

    /// <summary>Seconds before Aetherflow comes off cooldown to start dumping stacks.</summary>
    private float _aetherflowDumpWindow = 5f;
    public float AetherflowDumpWindow
    {
        get => _aetherflowDumpWindow;
        set => _aetherflowDumpWindow = Math.Clamp(value, 0f, 15f);
    }

    #endregion

    #region Fairy Settings

    public bool AutoSummonFairy { get; set; } = true;

    public bool EnableFairyAbilities { get; set; } = true;

    private float _whisperingDawnThreshold = 0.80f;
    public float WhisperingDawnThreshold
    {
        get => _whisperingDawnThreshold;
        set => _whisperingDawnThreshold = Math.Clamp(value, 0f, 1f);
    }

    private int _whisperingDawnMinTargets = 2;
    public int WhisperingDawnMinTargets
    {
        get => _whisperingDawnMinTargets;
        set => _whisperingDawnMinTargets = Math.Clamp(value, 1, 8);
    }

    private float _feyBlessingThreshold = 0.70f;
    public float FeyBlessingThreshold
    {
        get => _feyBlessingThreshold;
        set => _feyBlessingThreshold = Math.Clamp(value, 0f, 1f);
    }

    private float _feyUnionThreshold = 0.65f;
    public float FeyUnionThreshold
    {
        get => _feyUnionThreshold;
        set => _feyUnionThreshold = Math.Clamp(value, 0f, 1f);
    }

    private int _feyUnionMinGauge = 30;
    public int FeyUnionMinGauge
    {
        get => _feyUnionMinGauge;
        set => _feyUnionMinGauge = Math.Clamp(value, 10, 100);
    }

    #endregion

    #region Seraph Settings

    public bool EnableConsolation { get; set; } = true;

    public SeraphUsageStrategy SeraphStrategy { get; set; } = SeraphUsageStrategy.SaveForDamage;

    /// <summary>Average party HP fraction.</summary>
    private float _seraphPartyHpThreshold = 0.70f;
    public float SeraphPartyHpThreshold
    {
        get => _seraphPartyHpThreshold;
        set => _seraphPartyHpThreshold = Math.Clamp(value, 0f, 1f);
    }

    public SeraphismUsageStrategy SeraphismStrategy { get; set; } = SeraphismUsageStrategy.SaveForDamage;

    #endregion

    #region Dissipation Settings

    public bool EnableDissipation { get; set; } = false;

    /// <summary>Dissipation only at or below this Fairy Gauge, so little gauge is lost with the fairy.</summary>
    private int _dissipationMaxFairyGauge = 30;
    public int DissipationMaxFairyGauge
    {
        get => _dissipationMaxFairyGauge;
        set => _dissipationMaxFairyGauge = Math.Clamp(value, 0, 100);
    }

    /// <summary>Party HP fraction needed for Dissipation.</summary>
    private float _dissipationSafePartyHp = 0.80f;
    public float DissipationSafePartyHp
    {
        get => _dissipationSafePartyHp;
        set => _dissipationSafePartyHp = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Damage Settings

    public bool EnableSingleTargetDamage { get; set; } = true;

    public bool EnableAoEDamage { get; set; } = true;

    public bool EnableRuinII { get; set; } = true;

    public bool EnableAetherflow { get; set; } = true;

    public bool EnableDot { get; set; } = true;

    /// <summary>Seconds left on the DoT.</summary>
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

    public bool EnableChainStratagem { get; set; } = true;

    public bool EnableBanefulImpaction { get; set; } = true;

    #endregion

    #region Recitation Settings

    public RecitationPriority RecitationPriority { get; set; } = RecitationPriority.Excogitation;

    #endregion

    #region Sacred Soil Settings

    public bool EnableSacredSoil { get; set; } = true;

    /// <summary>Average party HP fraction.</summary>
    private float _sacredSoilThreshold = 0.75f;
    public float SacredSoilThreshold
    {
        get => _sacredSoilThreshold;
        set => _sacredSoilThreshold = Math.Clamp(value, 0f, 1f);
    }

    private int _sacredSoilMinTargets = 3;
    public int SacredSoilMinTargets
    {
        get => _sacredSoilMinTargets;
        set => _sacredSoilMinTargets = Math.Clamp(value, 1, 8);
    }

    #endregion

    #region Expedient Settings

    public bool EnableExpedient { get; set; } = true;

    /// <summary>Average party HP fraction.</summary>
    private float _expedientThreshold = 0.60f;
    public float ExpedientThreshold
    {
        get => _expedientThreshold;
        set => _expedientThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Protraction Settings

    private float _protractionThreshold = 0.70f;
    public float ProtractionThreshold
    {
        get => _protractionThreshold;
        set => _protractionThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion
}

public enum AetherflowUsageStrategy
{
    Balanced,

    HealingPriority,

    /// <summary>Energy Drain whenever healing allows.</summary>
    AggressiveDps
}

public enum SeraphUsageStrategy
{
    OnCooldown,

    SaveForDamage,

    Manual
}

public enum SeraphismUsageStrategy
{
    OnCooldown,

    SaveForDamage,

    Manual
}

public enum RecitationPriority
{
    Excogitation,

    Indomitability,

    Adloquium,

    Succor
}

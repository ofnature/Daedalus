using System;

namespace Daedalus.Config.DPS;

public sealed class DancerConfig
{
    /// <summary>Curing Waltz when own HP drops below the threshold.</summary>
    public bool EnableCuringWaltz { get; set; } = true;

    /// <summary>HP fraction (0 to 1).</summary>
    private float _curingWaltzHpThreshold = 0.60f;
    public float CuringWaltzHpThreshold
    {
        get => _curingWaltzHpThreshold;
        set => _curingWaltzHpThreshold = System.Math.Clamp(value, 0f, 1f);
    }

    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>Proc weaponskills (Reverse Cascade, etc.).</summary>
    public bool EnableProcs { get; set; } = true;

    public bool EnableSaberDance { get; set; } = true;

    public bool EnableStarfallDance { get; set; } = true;

    public bool EnableTillana { get; set; } = true;

    public bool EnableLastDance { get; set; } = true;

    public bool EnableFanDance { get; set; } = true;

    public bool EnableFanDanceIV { get; set; } = true;

    #endregion

    #region Dance Toggles

    public bool EnableStandardStep { get; set; } = true;

    public bool EnableTechnicalStep { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableDevilment { get; set; } = true;

    public bool EnableFlourish { get; set; } = true;

    /// <summary>Finishing Move, the follow-up once Last Dance Ready is up.</summary>
    public bool EnableFinishingMove { get; set; } = true;

    #endregion

    #region Esprit Gauge Settings

    private int _saberDanceMinGauge = 50;
    public int SaberDanceMinGauge
    {
        get => _saberDanceMinGauge;
        set => _saberDanceMinGauge = Math.Clamp(value, 50, 100);
    }

    private int _espritOvercapThreshold = 85;
    public int EspritOvercapThreshold
    {
        get => _espritOvercapThreshold;
        set => _espritOvercapThreshold = Math.Clamp(value, 50, 100);
    }

    /// <summary>Save Esprit for Technical Finish windows.</summary>
    public bool SaveEspritForBurst { get; set; } = true;

    #endregion

    #region Feather Gauge Settings

    private int _fanDanceMinFeathers = 1;
    public int FanDanceMinFeathers
    {
        get => _fanDanceMinFeathers;
        set => _fanDanceMinFeathers = Math.Clamp(value, 1, 4);
    }

    private int _featherOvercapThreshold = 3;
    public int FeatherOvercapThreshold
    {
        get => _featherOvercapThreshold;
        set => _featherOvercapThreshold = Math.Clamp(value, 1, 4);
    }

    public bool SaveFeathersForBurst { get; set; } = true;

    #endregion

    #region Dance Settings

    public bool UseStandardStepOnCooldown { get; set; } = true;

    public bool DelayStandardForTechnical { get; set; } = true;

    /// <summary>Seconds Standard Step may be held waiting for Technical Step.</summary>
    private float _standardHoldForTechnical = 5.0f;
    public float StandardHoldForTechnical
    {
        get => _standardHoldForTechnical;
        set => _standardHoldForTechnical = Math.Clamp(value, 0f, 15f);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Pool Esprit for raid buff windows: Saber Dance at 50+ during burst instead of 80+.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    /// <summary>Seconds Technical Step may be held waiting for party buffs.</summary>
    private float _technicalHoldTime = 3.0f;
    public float TechnicalHoldTime
    {
        get => _technicalHoldTime;
        set => _technicalHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseDevilmentAfterTechnical { get; set; } = true;

    #endregion

    #region Partner Settings

    public PartnerSelection PartnerSelectionMode { get; set; } = PartnerSelection.HighestDps;

    /// <summary>Re-partner when the partner dies or leaves, or a strictly higher-priority partner becomes available.</summary>
    public bool AutoRepartner { get; set; } = true;

    #endregion

    #region AoE Settings

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Utility Settings


    #endregion
}

public enum PartnerSelection
{
    HighestDps,

    /// <summary>First melee DPS found.</summary>
    MeleePriority,

    /// <summary>First ranged DPS found.</summary>
    RangedPriority,

    /// <summary>Never auto-select a partner.</summary>
    Manual
}

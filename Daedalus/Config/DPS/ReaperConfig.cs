using System;

namespace Daedalus.Config.DPS;

public sealed class ReaperConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>Soul Reaver actions (Gibbet/Gallows/Guillotine).</summary>
    public bool EnableSoulReaver { get; set; } = true;

    public bool EnableEnshroud { get; set; } = true;

    public bool EnableCommunio { get; set; } = true;

    public bool EnablePerfectio { get; set; } = true;

    public bool EnableLemureAbilities { get; set; } = true;

    public bool EnableHarvestMoon { get; set; } = true;

    public bool EnablePlentifulHarvest { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableArcaneCircle { get; set; } = true;

    public bool EnableGluttony { get; set; } = true;

    public bool EnableFeint { get; set; } = true;

    #endregion

    #region Soul Gauge Settings

    private int _soulMinGauge = 50;
    public int SoulMinGauge
    {
        get => _soulMinGauge;
        set => _soulMinGauge = Math.Clamp(value, 50, 100);
    }

    private int _soulOvercapThreshold = 80;
    public int SoulOvercapThreshold
    {
        get => _soulOvercapThreshold;
        set => _soulOvercapThreshold = Math.Clamp(value, 50, 100);
    }

    #endregion

    #region Shroud Gauge Settings

    private int _shroudMinGauge = 50;
    public int ShroudMinGauge
    {
        get => _shroudMinGauge;
        set => _shroudMinGauge = Math.Clamp(value, 50, 100);
    }

    public bool SaveShroudForBurst { get; set; } = true;

    /// <summary>
    /// In dungeon and open-world content, skip Enshroud when no enemy in range is above this HP (percent, 0-100).
    /// Never applied in trials, raids or high-end content. 0 = off.
    /// </summary>
    private float _enshroudSkipBelowTargetHpPercent = 5f;
    public float EnshroudSkipBelowTargetHpPercent
    {
        get => _enshroudSkipBelowTargetHpPercent;
        set => _enshroudSkipBelowTargetHpPercent = Math.Clamp(value, 0f, 50f);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Seconds Arcane Circle may be held waiting for party buffs.</summary>
    private float _arcaneCircleHoldTime = 3.0f;
    public float ArcaneCircleHoldTime
    {
        get => _arcaneCircleHoldTime;
        set => _arcaneCircleHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseEnshroudDuringArcaneCircle { get; set; } = true;

    /// <summary>Hold Gluttony and Enshroud when a raid buff window is under 8s away.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    #endregion

    #region AoE Settings

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Positional Settings

    /// <summary>Use vNav to reposition before positional finishers.</summary>
    public bool EnablePositionalMovement { get; set; } = true;

    public bool EnforcePositionals { get; set; } = false;

    /// <summary>Allow weaponskills without True North when out of position.</summary>
    public bool AllowPositionalLoss { get; set; } = true;

    /// <summary>Pick Gibbet or Gallows by position.</summary>
    public bool AlternateGibbetGallows { get; set; } = true;

    #endregion

    #region Death's Design Settings

    /// <summary>Seconds left on Death's Design at which it is refreshed.</summary>
    private float _deathsDesignRefreshThreshold = 10.0f;
    public float DeathsDesignRefreshThreshold
    {
        get => _deathsDesignRefreshThreshold;
        set => _deathsDesignRefreshThreshold = Math.Clamp(value, 0f, 30f);
    }

    #endregion
}

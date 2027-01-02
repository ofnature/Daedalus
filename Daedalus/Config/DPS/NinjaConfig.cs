using System;

namespace Daedalus.Config.DPS;

public sealed class NinjaConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>
    /// Shukuchi back to the boss when a dodge leaves the NIN 10y or more past the stand ring (landing spot checked
    /// with BMR). One charge per re-engage; short hops walk.
    /// </summary>
    public bool EnableShukuchiReturn { get; set; } = true;

    public bool EnableNinjutsu { get; set; } = true;

    public bool EnableBhavacakra { get; set; } = true;

    public bool EnableHellfrogMedium { get; set; } = true;

    public bool EnablePhantomKamaitachi { get; set; } = true;

    public bool EnableRaiju { get; set; } = true;

    public bool EnableDreamWithinADream { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableKunaisBane { get; set; } = true;

    public bool EnableKassatsu { get; set; } = true;

    public bool EnableTenChiJin { get; set; } = true;

    public bool EnableBunshin { get; set; } = true;

    public bool EnableMeisui { get; set; } = true;

    public bool EnableMug { get; set; } = true;

    public bool EnableTenriJindo { get; set; } = true;

    public bool EnableFeint { get; set; } = true;

    #endregion

    #region Ninki Gauge Settings

    private int _ninkiMinGauge = 50;
    public int NinkiMinGauge
    {
        get => _ninkiMinGauge;
        set => _ninkiMinGauge = Math.Clamp(value, 50, 100);
    }

    private int _ninkiOvercapThreshold = 80;
    public int NinkiOvercapThreshold
    {
        get => _ninkiOvercapThreshold;
        set => _ninkiOvercapThreshold = Math.Clamp(value, 50, 100);
    }

    #endregion

    #region Mudra Settings

    public bool UseDotonForAoE { get; set; } = true;

    private int _dotonMinTargets = 3;
    public int DotonMinTargets
    {
        get => _dotonMinTargets;
        set => _dotonMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Seconds Kunai's Bane may be held waiting for party buffs.</summary>
    private float _kunaisBaneHoldTime = 3.0f;
    public float KunaisBaneHoldTime
    {
        get => _kunaisBaneHoldTime;
        set => _kunaisBaneHoldTime = Math.Clamp(value, 0f, 10f);
    }

    /// <summary>
    /// Hold Kunai's Bane when the engaged pack's estimated time-to-kill is below this many seconds; Shadow Walker
    /// (20s) carries into the next pack. 0 = no hold.
    /// </summary>
    private int _trickMinPackTtkSeconds = 6;
    public int TrickMinPackTtkSeconds
    {
        get => _trickMinPackTtkSeconds;
        set => _trickMinPackTtkSeconds = Math.Clamp(value, 0, 20);
    }

    /// <summary>
    /// Hold Kunai's Bane when the target is below this HP fraction, for phases where the TTK estimate reads flat
    /// (untargetable or add phases give no estimate). 0 = no hold.
    /// </summary>
    private float _trickHoldTargetHpPercent = 0.05f;
    public float TrickHoldTargetHpPercent
    {
        get => _trickHoldTargetHpPercent;
        set => _trickHoldTargetHpPercent = Math.Clamp(value, 0f, 0.25f);
    }

    public bool SaveNinkiForBurst { get; set; } = false;

    /// <summary>Hold Bhavacakra and Hellfrog Medium for raid buff windows. Off: spend on cooldown.</summary>
    public bool EnableBurstPooling { get; set; } = false;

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

    /// <summary>Use vNav to reposition before Aeolian Edge / Armor Crush.</summary>
    public bool EnablePositionalMovement { get; set; } = true;

    public bool EnforcePositionals { get; set; } = false;

    /// <summary>Allow weaponskills without True North when out of position.</summary>
    public bool AllowPositionalLoss { get; set; } = true;

    #endregion
}

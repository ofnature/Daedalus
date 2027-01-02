using System;

namespace Daedalus.Config.DPS;

public sealed class MachinistConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    public bool EnableHeatBlast { get; set; } = true;

    public bool EnableAutoCrossbow { get; set; } = true;

    public bool EnableDrill { get; set; } = true;

    public bool EnableAirAnchor { get; set; } = true;

    public bool EnableChainSaw { get; set; } = true;

    public bool EnableExcavator { get; set; } = true;

    public bool EnableFullMetalField { get; set; } = true;

    public bool EnableGaussRicochet { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableWildfire { get; set; } = true;

    public bool EnableHypercharge { get; set; } = true;

    public bool EnableBarrelStabilizer { get; set; } = true;

    public bool EnableReassemble { get; set; } = true;

    #endregion

    #region Heat Gauge Settings

    private int _heatMinGauge = 50;
    public int HeatMinGauge
    {
        get => _heatMinGauge;
        set => _heatMinGauge = Math.Clamp(value, 50, 100);
    }

    private int _heatOvercapThreshold = 90;
    public int HeatOvercapThreshold
    {
        get => _heatOvercapThreshold;
        set => _heatOvercapThreshold = Math.Clamp(value, 50, 100);
    }

    public bool SaveHeatForWildfire { get; set; } = true;

    #endregion

    #region Battery Gauge Settings

    private int _batteryMinGauge = 50;
    public int BatteryMinGauge
    {
        get => _batteryMinGauge;
        set => _batteryMinGauge = Math.Clamp(value, 50, 100);
    }

    private int _batteryOvercapThreshold = 90;
    public int BatteryOvercapThreshold
    {
        get => _batteryOvercapThreshold;
        set => _batteryOvercapThreshold = Math.Clamp(value, 50, 100);
    }

    public bool SaveBatteryForBurst { get; set; } = true;

    /// <summary>
    /// Hold the Queen when the strongest enemy in range is below this HP%: she needs several seconds of Arm Punches
    /// before Pile Bunker, and Battery carries to the next pull. 0 = no hold.
    /// </summary>
    private int _queenHoldTargetHpPercent = 5;
    public int QueenHoldTargetHpPercent
    {
        get => _queenHoldTargetHpPercent;
        set => _queenHoldTargetHpPercent = Math.Clamp(value, 0, 25);
    }

    /// <summary>
    /// Hold the Queen when the engaged pack's estimated time-to-kill is below this many seconds; she ramps about 5s
    /// before her first hit. 0 = no hold.
    /// </summary>
    private int _queenMinPackTtkSeconds = 8;
    public int QueenMinPackTtkSeconds
    {
        get => _queenMinPackTtkSeconds;
        set => _queenMinPackTtkSeconds = Math.Clamp(value, 0, 20);
    }

    #endregion

    #region Queen Settings

    public bool EnableAutomatonQueen { get; set; } = true;

    public QueenMode QueenMode { get; set; } = QueenMode.Auto;

    #endregion

    #region Burst Window Settings

    /// <summary>Hold Hypercharge when a raid buff window is under 8s away.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    /// <summary>Seconds Wildfire may be held waiting for party buffs.</summary>
    private float _wildfireHoldTime = 3.0f;
    public float WildfireHoldTime
    {
        get => _wildfireHoldTime;
        set => _wildfireHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public ReassembleStrategy ReassembleStrategy { get; set; } = ReassembleStrategy.Automatic;

    #endregion

    #region AoE Settings

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Pre-Pull / BMR Settings

    /// <summary>Reassemble and Air Anchor during pull intent or countdown.</summary>
    public bool EnablePrePullOpener { get; set; } = true;

    /// <summary>Air Anchor at 1s on the countdown (RSR AirAnchorCountdown); otherwise at pull (about 0.1s).</summary>
    public bool PrePullAirAnchorAtOneSecond { get; set; } = false;

    /// <summary>Dump Heat through Hypercharge before timeline phase transitions (RSR BmrDumpBeforeDowntime).</summary>
    public bool DumpHeatBeforeDowntime { get; set; } = true;

    #endregion

}

/// <summary>
/// How freely Reassemble is spent. The rotation always pairs it with the next queued high-potency tool
/// (Drill / Air Anchor / Chain Saw / Excavator / Full Metal Field).
/// </summary>
public enum ReassembleStrategy
{
    /// <summary>When the next GCD is a high-potency tool, and at max charges to avoid overcap.</summary>
    Automatic,

    /// <summary>Whenever the next GCD is any weaponskill.</summary>
    Any,

    /// <summary>Only at max charges with a high-potency tool next, keeping one charge for manual use.</summary>
    HoldOne,

    /// <summary>Never automatically.</summary>
    Delay
}

public enum QueenMode
{
    /// <summary>The 14-step script in raids and trials, simple overcap in dungeons.</summary>
    Auto,

    /// <summary>Summon when Battery passes the threshold or tools would overcap it.</summary>
    Simple,

    /// <summary>RSR's 14-step battery transition table.</summary>
    Complex
}

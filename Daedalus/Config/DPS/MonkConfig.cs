using System;

namespace Daedalus.Config.DPS;

public sealed class MonkConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    public bool EnableChakraSpenders { get; set; } = true;

    public bool EnableMasterfulBlitz { get; set; } = true;

    public bool EnableSixSidedStar { get; set; } = true;

    public bool EnableThunderclap { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableRiddleOfFire { get; set; } = true;

    public bool EnableBrotherhood { get; set; } = true;

    public bool EnablePerfectBalance { get; set; } = true;

    public bool EnableRiddleOfWind { get; set; } = true;

    public bool EnableFiresReply { get; set; } = true;

    public bool EnableWindsReply { get; set; } = true;

    public bool EnableFeint { get; set; } = true;

    #endregion

    #region Chakra Settings

    private int _chakraMinGauge = 5;
    public int ChakraMinGauge
    {
        get => _chakraMinGauge;
        set => _chakraMinGauge = Math.Clamp(value, 1, 5);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Seconds Brotherhood may be held waiting for party buffs.</summary>
    private float _brotherhoodHoldTime = 3.0f;
    public float BrotherhoodHoldTime
    {
        get => _brotherhoodHoldTime;
        set => _brotherhoodHoldTime = Math.Clamp(value, 0f, 10f);
    }

    /// <summary>The Forbidden Chakra waits for the last GCD before Brotherhood comes back (RSR's hold).</summary>
    public bool EnableBurstPooling { get; set; } = true;

    #endregion

    #region AoE Settings

    /// <summary>
    /// 2 by default: Arm / Shadow of the Destroyer is 100 potency per target against Bootshine's 200, so 2 enemies
    /// break even, and the AoE chain builds Chakra per hit.
    /// </summary>
    private int _aoEMinTargets = 2;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Positional Settings

    /// <summary>Use vNav to reposition before positional finishers.</summary>
    public bool EnablePositionalMovement { get; set; } = true;

    /// <summary>Skip positional actions when out of position.</summary>
    public bool EnforcePositionals { get; set; } = false;

    /// <summary>Allow weaponskills without True North when out of position.</summary>
    public bool AllowPositionalLoss { get; set; } = true;

    public PositionalStrictness PositionalStrictness { get; set; } = PositionalStrictness.Relaxed;

    #endregion
}

public enum PositionalStrictness
{
    /// <summary>Use actions regardless of position.</summary>
    Relaxed,

    /// <summary>Prefer correct positions but allow losses.</summary>
    Moderate,

    /// <summary>Positional actions only in the correct position.</summary>
    Strict
}

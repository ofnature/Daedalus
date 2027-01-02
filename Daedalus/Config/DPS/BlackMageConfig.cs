using System;

namespace Daedalus.Config.DPS;

public sealed class BlackMageConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    public bool EnableDespair { get; set; } = true;

    public bool EnableXenoglossy { get; set; } = true;

    public bool EnableFoul { get; set; } = true;

    public bool EnableParadox { get; set; } = true;

    public bool EnableFlareStar { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableLeyLines { get; set; } = true;

    /// <summary>Retrace (Lv96) brings the circle back after a mechanic moved you out; it does not reset the Ley Lines duration.</summary>
    public bool EnableRetrace { get; set; } = true;

    public bool EnableTriplecast { get; set; } = true;

    public bool EnableAmplifier { get; set; } = true;

    public bool EnableManafont { get; set; } = true;

    public bool EnableAddle { get; set; } = true;

    #endregion

    #region Phase Settings

    private int _fireIVsBeforeDespair = 4;
    public int FireIVsBeforeDespair
    {
        get => _fireIVsBeforeDespair;
        set => _fireIVsBeforeDespair = Math.Clamp(value, 2, 6);
    }

    private int _fireIVMinMp = 800;
    public int FireIVMinMp
    {
        get => _fireIVMinMp;
        set => _fireIVMinMp = Math.Clamp(value, 400, 2000);
    }

    public bool UseFireIIITransition { get; set; } = true;

    public bool UseBlizzardIIITransition { get; set; } = true;

    #endregion

    #region Polyglot Settings

    private int _polyglotMinStacks = 1;
    public int PolyglotMinStacks
    {
        get => _polyglotMinStacks;
        set => _polyglotMinStacks = Math.Clamp(value, 1, 2);
    }

    public bool SavePolyglotForMovement { get; set; } = true;

    private int _polyglotMovementReserve = 1;
    public int PolyglotMovementReserve
    {
        get => _polyglotMovementReserve;
        set => _polyglotMovementReserve = Math.Clamp(value, 0, 2);
    }

    #endregion

    #region Movement Settings

    /// <summary>Scathe as a last resort while moving.</summary>
    public bool UseScatheForMovement { get; set; } = false;

    #endregion

    #region Ley Lines Settings

    public bool UseLeyLinesDuringBurst { get; set; } = true;

    /// <summary>Seconds Ley Lines may be held for an upcoming burst.</summary>
    private float _leyLinesHoldTime = 5.0f;
    public float LeyLinesHoldTime
    {
        get => _leyLinesHoldTime;
        set => _leyLinesHoldTime = Math.Clamp(value, 0f, 15f);
    }

    #endregion

    #region Thunder Settings

    public bool MaintainThunder { get; set; } = true;

    /// <summary>Seconds left on Thunder at which it is refreshed.</summary>
    private float _thunderRefreshThreshold = 6.0f;
    public float ThunderRefreshThreshold
    {
        get => _thunderRefreshThreshold;
        set => _thunderRefreshThreshold = Math.Clamp(value, 0f, 15f);
    }

    /// <summary>Target HP fraction below which Thunder is not applied.</summary>
    private float _thunderMinTargetHp = 0.10f;
    public float ThunderMinTargetHp
    {
        get => _thunderMinTargetHp;
        set => _thunderMinTargetHp = Math.Clamp(value, 0f, 1f);
    }

    public bool UseThunderheadImmediately { get; set; } = true;

    #endregion

    #region AoE Settings

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Hold Xenoglossy/Foul when a raid buff window is under 8s away.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    #endregion

}


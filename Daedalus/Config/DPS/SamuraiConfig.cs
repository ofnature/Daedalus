using System;

namespace Daedalus.Config.DPS;

public sealed class SamuraiConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>Iaijutsu (Higanbana, Midare Setsugekka, etc.).</summary>
    public bool EnableIaijutsu { get; set; } = true;

    public bool EnableTsubamegaeshi { get; set; } = true;

    /// <summary>
    /// Dash back into melee with Hissatsu: Gyoten when out of range, instead of throwing Enpi. Dashes still pass the
    /// shared gap-closer safety check.
    /// </summary>
    public bool EnableGyoten { get; set; } = true;

    public bool EnableOgiNamikiri { get; set; } = true;

    public bool EnableShoha { get; set; } = true;

    public bool EnableShinten { get; set; } = true;

    public bool EnableKyuten { get; set; } = true;

    public bool EnableSenei { get; set; } = true;

    public bool EnableGuren { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableIkishoten { get; set; } = true;

    public bool EnableMeikyoShisui { get; set; } = true;

    public bool EnableZanshin { get; set; } = true;

    public bool EnableFeint { get; set; } = true;

    #endregion

    #region Kenki Gauge Settings

    private int _kenkiMinGauge = 25;
    public int KenkiMinGauge
    {
        get => _kenkiMinGauge;
        set => _kenkiMinGauge = Math.Clamp(value, 25, 100);
    }

    private int _kenkiOvercapThreshold = 80;
    public int KenkiOvercapThreshold
    {
        get => _kenkiOvercapThreshold;
        set => _kenkiOvercapThreshold = Math.Clamp(value, 25, 100);
    }

    /// <summary>Kenki kept for Senei/Guren during burst.</summary>
    private int _kenkiReserveForBurst = 25;
    public int KenkiReserveForBurst
    {
        get => _kenkiReserveForBurst;
        set => _kenkiReserveForBurst = Math.Clamp(value, 0, 50);
    }

    #endregion

    #region Sen Management

    public bool MaintainHiganbana { get; set; } = true;

    /// <summary>Seconds left on Higanbana at which it is refreshed.</summary>
    private float _higanbanaRefreshThreshold = 5.0f;
    public float HiganbanaRefreshThreshold
    {
        get => _higanbanaRefreshThreshold;
        set => _higanbanaRefreshThreshold = Math.Clamp(value, 0f, 30f);
    }

    /// <summary>Target HP fraction below which Higanbana is not applied.</summary>
    private float _higanbanaMinTargetHp = 0.10f;
    public float HiganbanaMinTargetHp
    {
        get => _higanbanaMinTargetHp;
        set => _higanbanaMinTargetHp = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Seconds Ikishoten may be held waiting for party buffs.</summary>
    private float _ikishotenHoldTime = 3.0f;
    public float IkishotenHoldTime
    {
        get => _ikishotenHoldTime;
        set => _ikishotenHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseMeikyoInBurst { get; set; } = true;

    /// <summary>Hold Shinten and Senei when a raid buff window is under 8s away.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    #endregion

    #region AoE Settings

    /// <summary>Fuko/Fuga break even at 2 enemies.</summary>
    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    #endregion

    #region Positional Settings

    /// <summary>Use vNav to reposition ahead of Gekko/Kasha positionals.</summary>
    public bool EnablePositionalMovement { get; set; } = true;

    public bool EnforcePositionals { get; set; } = false;

    /// <summary>Allow weaponskills without True North when out of position.</summary>
    public bool AllowPositionalLoss { get; set; } = true;

    #endregion
}

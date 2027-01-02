using System;

namespace Daedalus.Config.DPS;

public sealed class DragoonConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>Piercing Talon out of melee reach (Lv15+).</summary>
    public bool EnablePiercingTalon { get; set; } = true;

    public bool EnableJumps { get; set; } = true;

    public bool EnableSpineshatterDive { get; set; } = true;

    public bool EnableDragonfireDive { get; set; } = true;

    public bool EnableStardiver { get; set; } = true;

    public bool EnableGeirskogul { get; set; } = true;

    public bool EnableNastrond { get; set; } = true;

    public bool EnableWyrmwindThrust { get; set; } = true;

    public bool EnableMirageDive { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableLanceCharge { get; set; } = true;

    public bool EnableBattleLitany { get; set; } = true;

    public bool EnableLifeSurge { get; set; } = true;

    public bool EnableFeint { get; set; } = true;

    #endregion

    #region Eye Gauge Settings

    /// <summary>0 = use at once, 2 = wait for a full gauge.</summary>
    private int _geirskogulMinEyes = 0;
    public int GeirskogulMinEyes
    {
        get => _geirskogulMinEyes;
        set => _geirskogulMinEyes = Math.Clamp(value, 0, 2);
    }

    #endregion

    #region Burst Window Settings

    /// <summary>Seconds Battle Litany may be held waiting for party buffs.</summary>
    private float _battleLitanyHoldTime = 3.0f;
    public float BattleLitanyHoldTime
    {
        get => _battleLitanyHoldTime;
        set => _battleLitanyHoldTime = Math.Clamp(value, 0f, 10f);
    }

    /// <summary>Hold Geirskogul and Nastrond when a raid buff window is under 8s away.</summary>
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

    /// <summary>Skip positional actions when out of position.</summary>
    public bool EnforcePositionals { get; set; } = false;

    /// <summary>Allow True Thrust/Raiden Thrust without True North when out of position.</summary>
    public bool AllowPositionalLoss { get; set; } = true;

    #endregion
}

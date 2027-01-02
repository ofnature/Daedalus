using System;

namespace Daedalus.Config.DPS;

public sealed class ViperConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    public bool EnableTwinbladeCombo { get; set; } = true;

    public bool EnableReawaken { get; set; } = true;

    /// <summary>Generation abilities during Reawaken.</summary>
    public bool EnableGenerationAbilities { get; set; } = true;

    public bool EnableOuroboros { get; set; } = true;

    public bool EnableUncoiledFury { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableSerpentsIre { get; set; } = true;

    #endregion

    #region Venom Settings

    public bool MaintainVenoms { get; set; } = true;

    /// <summary>Pick Hindstung/Flankstung by position.</summary>
    public bool OptimizeVenomPositionals { get; set; } = true;

    #endregion

    #region Rattling Coil Settings

    private int _rattlingCoilMinStacks = 1;
    public int RattlingCoilMinStacks
    {
        get => _rattlingCoilMinStacks;
        set => _rattlingCoilMinStacks = Math.Clamp(value, 1, 3);
    }

    public bool SaveRattlingCoilForBurst { get; set; } = true;

    #endregion

    #region Anguine Tribute Settings

    private int _anguineMinStacks = 5;
    public int AnguineMinStacks
    {
        get => _anguineMinStacks;
        set => _anguineMinStacks = Math.Clamp(value, 1, 5);
    }

    public bool SaveAnguineForBurst { get; set; } = true;

    #endregion

    #region Burst Window Settings

    /// <summary>Seconds Serpent's Ire may be held waiting for party buffs.</summary>
    private float _serpentsIreHoldTime = 3.0f;
    public float SerpentsIreHoldTime
    {
        get => _serpentsIreHoldTime;
        set => _serpentsIreHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseReawakenDuringBurst { get; set; } = true;

    /// <summary>Hold Serpent Offering spenders when a raid buff window is under 8s away.</summary>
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

    #endregion

    #region Role Action Settings

    public bool EnableFeint { get; set; } = true;

    #endregion
}

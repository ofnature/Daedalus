using System;

namespace Daedalus.Config.DPS;

public sealed class PictomancerConfig
{
    #region Damage Toggles

    public bool EnableAoERotation { get; set; } = true;

    /// <summary>Fire in Red / Aero in Green / Water in Blue.</summary>
    public bool EnableSubtractiveCombo { get; set; } = true;

    public bool EnableHolyInWhite { get; set; } = true;

    public bool EnableCometInBlack { get; set; } = true;

    public bool EnableRainbowDrip { get; set; } = true;

    public bool EnableStarPrism { get; set; } = true;

    #endregion

    #region Canvas Toggles

    public bool EnableCreatureMotif { get; set; } = true;

    public bool EnableWeaponMotif { get; set; } = true;

    public bool EnableLandscapeMotif { get; set; } = true;

    public bool EnablePomMotif { get; set; } = true;

    public bool EnableWingMotif { get; set; } = true;

    public bool EnableClawMotif { get; set; } = true;

    public bool EnableMawMotif { get; set; } = true;

    public bool EnableHammerMotif { get; set; } = true;

    public bool EnableStarrySkyMotif { get; set; } = true;

    #endregion

    #region Muse Toggles

    public bool EnableLivingMuse { get; set; } = true;

    public bool EnableSteelMuse { get; set; } = true;

    #endregion

    #region Buff Toggles

    public bool EnableStarryMuse { get; set; } = true;

    public bool EnableSubtractivePalette { get; set; } = true;

    /// <summary>Mog of the Ages / Retribution of the Madeen.</summary>
    public bool EnablePortraits { get; set; } = true;

    public bool EnableAddle { get; set; } = true;

    #endregion

    #region Palette Settings

    private int _holyMinPalette = 50;
    public int HolyMinPalette
    {
        get => _holyMinPalette;
        set => _holyMinPalette = Math.Clamp(value, 25, 100);
    }

    /// <summary>
    /// Not read; kept so existing config files load. The Comet hold lives in the HasMonochromeTones gate in
    /// BuffModule (black paint only exists after Subtractive Palette).
    /// </summary>
    public bool SavePaletteForComet { get; set; } = true;

    #endregion

    #region Canvas Settings

    public CreatureOrder CreatureMotifOrder { get; set; } = CreatureOrder.PomWingClawMaw;

    /// <summary>Paint motifs out of combat.</summary>
    public bool PrepaintMotifs { get; set; } = true;

    public PrepaintOption PrepaintOption { get; set; } = PrepaintOption.All;

    #endregion

    #region Burst Window Settings

    /// <summary>Hold Hammer Stamp combos when a raid buff window is under 8s away.</summary>
    public bool EnableBurstPooling { get; set; } = true;

    /// <summary>Seconds Starry Muse may be held waiting for party buffs.</summary>
    private float _starryMuseHoldTime = 3.0f;
    public float StarryMuseHoldTime
    {
        get => _starryMuseHoldTime;
        set => _starryMuseHoldTime = Math.Clamp(value, 0f, 10f);
    }

    public bool UseHammerDuringBurst { get; set; } = true;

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

    public bool EnableTemperaCoat { get; set; } = true;

    public bool EnableTemperaGrassa { get; set; } = true;

    /// <summary>Smudge for movement.</summary>
    public bool EnableSmudge { get; set; } = true;

    #endregion
}

public enum CreatureOrder
{
    /// <summary>Pom, Wing, Claw, Maw.</summary>
    PomWingClawMaw,

    /// <summary>Maw, Claw, Wing, Pom.</summary>
    MawClawWingPom
}

public enum PrepaintOption
{
    All,

    CreatureOnly,

    WeaponOnly,

    LandscapeOnly,

    None
}

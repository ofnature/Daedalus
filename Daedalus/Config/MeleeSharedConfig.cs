using System;

namespace Daedalus.Config;

/// <summary>Role-action settings shared by the melee DPS jobs (DRG/MNK/NIN/SAM/RPR/VPR).</summary>
public sealed class MeleeSharedConfig
{
    public bool EnableSecondWind { get; set; } = true;

    /// <summary>HP fraction (0 to 1) below which Second Wind fires.</summary>
    private float _secondWindHpThreshold = 0.50f;
    public float SecondWindHpThreshold
    {
        get => _secondWindHpThreshold;
        set => _secondWindHpThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableBloodbath { get; set; } = true;

    /// <summary>HP fraction (0 to 1) below which Bloodbath fires.</summary>
    private float _bloodbathHpThreshold = 0.85f;
    public float BloodbathHpThreshold
    {
        get => _bloodbathHpThreshold;
        set => _bloodbathHpThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Lets rotations fire True North on a missed positional. Only VPR and SAM detect positionals.</summary>
    public bool EnableTrueNorth { get; set; } = true;
}

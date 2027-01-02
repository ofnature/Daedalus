namespace Daedalus.Config;

/// <summary>Variant dungeon duty actions.</summary>
public sealed class VariantConfig
{
    public bool EnableVariantActions { get; set; } = true;

    /// <summary>Variant Cure targets the lowest party member below this HP fraction.</summary>
    public float CureHpPct { get; set; } = 0.60f;

    public bool CureSelfOnly { get; set; } = false;

    public bool UseSpiritDart { get; set; } = true;

    public bool UseEagleEyeShot { get; set; } = true;

    public bool UseRampart { get; set; } = true;

    /// <summary>Recasts Rampart on cooldown even while its buff is up.</summary>
    public bool RampartSpamOnCooldown { get; set; } = false;

    /// <summary>Hard-cast, 8 s, own recast timer.</summary>
    public bool UseRaise { get; set; } = true;

    /// <summary>AoE provoke and stun; in a multibox party only the main tank wants it.</summary>
    public bool UseUltimatum { get; set; } = false;
}

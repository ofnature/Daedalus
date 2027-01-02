namespace Daedalus.Config;

/// <summary>World-space overlays drawn by the Draw Helper. Colours are ABGR.</summary>
public sealed class DrawHelperConfig
{
    public bool DrawingEnabled { get; set; } = false;

    public bool UsePictomancy { get; set; } = true;
    public float PictomancyMaxAlpha { get; set; } = 0.5f;
    /// <summary>Clip overlays behind native UI (cast bar, etc.). Needs Pictomancy struct parity.</summary>
    public bool PictomancyClipNativeUI { get; set; } = false;

    public bool ShowEnemyHitboxes { get; set; } = false;
    public uint EnemyHitboxColor { get; set; } = 0x500000FFu; // semi-transparent red (ABGR)

    public bool ShowMeleeRange { get; set; } = false;
    public bool MeleeRangeFade { get; set; } = true;
    public uint MeleeRangeColor { get; set; } = 0xC000FF00u; // green
    public uint MeleeRangeOutOfRangeColor { get; set; } = 0xC000FFFFu; // yellow

    // Ranged range is 25y for every ranged and caster job.
    public bool ShowRangedRange { get; set; } = false;
    public uint RangedRangeColor { get; set; } = 0xC0FF8000u; // blue-ish
    public uint RangedRangeOutOfRangeColor { get; set; } = 0xC000FFFFu; // yellow

    public bool ShowPositionals { get; set; } = false;
    public uint PositionalRearColor { get; set; } = 0x5000FF00u; // green
    public uint PositionalFlankColor { get; set; } = 0x50CFCF51u; // cyan

    // Line to every treasure coffer in range, coloured by tier; default colours as BOCCHI uses them.
    public bool ShowTreasureLines { get; set; } = false;
    public uint BronzeChestLineColor { get; set; } = 0xFF327FCDu; // bronze (ABGR)
    public uint SilverChestLineColor { get; set; } = 0xFFC0C0C0u; // silver
    public uint GoldChestLineColor { get; set; } = 0xFF00D7FFu; // gold
    public uint UnknownChestLineColor { get; set; } = 0xFFCC3399u; // purple: tier not recognised
    public float TreasureLineMaxDistance { get; set; } = 100f;

    // Mobs the game tags with a nameplate icon (quest gold icon, hunt bills, the Crescent 60099 mark).
    // These lines draw in combat, unlike the chest and carrot lines.
    public bool ShowMarkedMobLines { get; set; } = false;
    public uint MarkedMobLineColor { get; set; } = 0xFFFF00FFu; // magenta (ABGR), matching the mark
    public float MarkedMobLineMaxDistance { get; set; } = 80f;

    // Occult Crescent carrot spots: a Fortune Carrot used on one raises a chest.
    public bool ShowCarrotLines { get; set; } = false;
    public uint CarrotLineColor { get; set; } = 0xFF33CC33u; // green (ABGR)
    public float CarrotLineMaxDistance { get; set; } = 100f;

    /// <summary>Diagnostic: label nearby non-combat world objects with their ObjectKind and name.</summary>
    public bool LabelWorldObjects { get; set; } = false;

    // Astrologian card range: 30y around the player.
    public bool ShowAstCardRange { get; set; } = false;
    public uint AstCardRangeColor { get; set; } = 0xC0D4A017u; // gold ring
    public uint AstCardRangeFillColor { get; set; } = 0x30D4A017u;
    public uint AstCardAllyInRangeColor { get; set; } = 0xC000FF00u;
    public uint AstCardAllyOutOfRangeColor { get; set; } = 0xC00000FFu;
}

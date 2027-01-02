using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>
/// Dawntrail combat tincture item ids and the tincture each job uses.
/// Tinctures share recast group 68 (270s across all stats).
/// </summary>
public static class ConsumableIds
{
    // Grade 1, NQ item ids. HQ id = NQ id + HqOffset.
    public const uint TinctureOfStrength_NQ      = 44164;
    public const uint TinctureOfDexterity_NQ     = 44165;
    public const uint TinctureOfVitality_NQ      = 44166;
    public const uint TinctureOfIntelligence_NQ  = 44167;
    public const uint TinctureOfMind_NQ          = 44168;
    public const uint TinctureOfPiety_NQ         = 44169;

    public const uint HqOffset = 1_000_000;

    /// <summary>
    /// Phoenix Down item (Action row 43336): 8s cast, 15y, 360s recast, no HQ. 4566 is Echo Drops.
    /// Usable in combat in 4-player duties, deep dungeons and field operations; blocked in 8-player content.
    /// </summary>
    public const uint PhoenixDown = 4570;

    /// <summary>Job id to tincture NQ id for the job's main stat.</summary>
    public static readonly IReadOnlyDictionary<uint, uint> TinctureByJob = new Dictionary<uint, uint>
    {
        { JobRegistry.Paladin,        TinctureOfStrength_NQ },
        { JobRegistry.Warrior,        TinctureOfStrength_NQ },
        { JobRegistry.DarkKnight,     TinctureOfStrength_NQ },
        { JobRegistry.Gunbreaker,     TinctureOfStrength_NQ },
        { JobRegistry.Monk,           TinctureOfStrength_NQ },
        { JobRegistry.Dragoon,        TinctureOfStrength_NQ },
        { JobRegistry.Samurai,        TinctureOfStrength_NQ },
        { JobRegistry.Reaper,         TinctureOfStrength_NQ },

        { JobRegistry.Ninja,         TinctureOfDexterity_NQ },
        { JobRegistry.Viper,          TinctureOfDexterity_NQ },
        { JobRegistry.Bard,           TinctureOfDexterity_NQ },
        { JobRegistry.Machinist,      TinctureOfDexterity_NQ },
        { JobRegistry.Dancer,         TinctureOfDexterity_NQ },

        { JobRegistry.BlackMage,     TinctureOfIntelligence_NQ },
        { JobRegistry.Summoner,       TinctureOfIntelligence_NQ },
        { JobRegistry.RedMage,        TinctureOfIntelligence_NQ },
        { JobRegistry.Pictomancer,    TinctureOfIntelligence_NQ },

        { JobRegistry.WhiteMage,     TinctureOfMind_NQ },
        { JobRegistry.Scholar,        TinctureOfMind_NQ },
        { JobRegistry.Astrologian,    TinctureOfMind_NQ },
        { JobRegistry.Sage,           TinctureOfMind_NQ },
    };

    /// <summary>Stat name for warning messages, keyed by tincture NQ id.</summary>
    public static readonly IReadOnlyDictionary<uint, string> StatLabel = new Dictionary<uint, string>
    {
        { TinctureOfStrength_NQ,     "Strength" },
        { TinctureOfDexterity_NQ,    "Dexterity" },
        { TinctureOfIntelligence_NQ, "Intelligence" },
        { TinctureOfMind_NQ,         "Mind" },
    };
}

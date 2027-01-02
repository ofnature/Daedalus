using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>Cooldowns that Daedalus instances coordinate so they are not stacked.</summary>
public static class CoordinatedCooldowns
{
    public static readonly HashSet<uint> PartyMitigations = new()
    {
        ActionIds.Reprisal,
        ActionIds.DivineVeil,
        ActionIds.PassageOfArms,
        ActionIds.ShakeItOff,
        36927,                              // Dark Missionary
        36934,                              // Heart of Light
        ActionIds.Temperance,
        ActionIds.LiturgyOfTheBell,
        ActionIds.SacredSoil,
        ActionIds.Expedient,
        ActionIds.CollectiveUnconscious,
        ActionIds.NeutralSect,
        ActionIds.Macrocosmos,
        ActionIds.Panhaima,
        ActionIds.Holos,
    };

    /// <summary>Tank personal defensives that two Daedalus tanks stagger.</summary>
    public static readonly HashSet<uint> PersonalDefensives = new()
    {
        ActionIds.Rampart,
        ActionIds.Sentinel,
        ActionIds.Guardian,
        ActionIds.Vengeance,
        ActionIds.Damnation,
        ActionIds.Bloodwhetting,
        ActionIds.ShadowWall,
        ActionIds.ShadowedVigil,
        ActionIds.Nebula,
        ActionIds.GreatNebula,
    };

    public static readonly HashSet<uint> Invulnerabilities = new()
    {
        ActionIds.HallowedGround,
        ActionIds.Holmgang,
        ActionIds.LivingDead,
        ActionIds.Superbolide,
    };

    public static readonly HashSet<uint> Interrupts = new()
    {
        ActionIds.Interject,
        ActionIds.LowBlow,
        7551,                               // Head Graze
    };

    public static bool IsPersonalDefensive(uint actionId)
        => PersonalDefensives.Contains(actionId);

    public static bool IsInvulnerability(uint actionId)
        => Invulnerabilities.Contains(actionId);

    public static bool IsInterrupt(uint actionId)
        => Interrupts.Contains(actionId);

    /// <summary>Recast in milliseconds, used when the game does not report one.</summary>
    public static readonly Dictionary<uint, int> DefaultRecastTimes = new()
    {
        { ActionIds.Reprisal, 60_000 },
        { ActionIds.DivineVeil, 90_000 },
        { ActionIds.PassageOfArms, 120_000 },
        { ActionIds.ShakeItOff, 90_000 },
        { 36927, 90_000 },                  // Dark Missionary
        { 36934, 90_000 },                  // Heart of Light

        // Healer cooldowns
        { ActionIds.Temperance, 120_000 },
        { ActionIds.LiturgyOfTheBell, 180_000 },
        { ActionIds.SacredSoil, 30_000 },
        { ActionIds.Expedient, 120_000 },
        { ActionIds.CollectiveUnconscious, 60_000 },
        { ActionIds.NeutralSect, 120_000 },
        { ActionIds.Macrocosmos, 180_000 },
        { ActionIds.Panhaima, 120_000 },
        { ActionIds.Holos, 120_000 },

        { ActionIds.Rampart, 90_000 },
        { ActionIds.Sentinel, 120_000 },
        { ActionIds.Guardian, 120_000 },
        { ActionIds.Vengeance, 120_000 },
        { ActionIds.Damnation, 120_000 },
        { ActionIds.Bloodwhetting, 25_000 },
        { ActionIds.ShadowWall, 120_000 },
        { ActionIds.ShadowedVigil, 120_000 },
        { ActionIds.Nebula, 120_000 },
        { ActionIds.GreatNebula, 120_000 },

        { ActionIds.HallowedGround, 420_000 },
        { ActionIds.Holmgang, 240_000 },
        { ActionIds.LivingDead, 300_000 },
        { ActionIds.Superbolide, 360_000 },
    };

    /// <summary>True for party mitigations only.</summary>
    public static bool IsCoordinatedCooldown(uint actionId)
    {
        return PartyMitigations.Contains(actionId);
    }

    /// <summary>Recast in milliseconds, 120000 when unknown.</summary>
    public static int GetDefaultRecastTime(uint actionId)
    {
        return DefaultRecastTimes.TryGetValue(actionId, out var recast) ? recast : 120_000;
    }
}

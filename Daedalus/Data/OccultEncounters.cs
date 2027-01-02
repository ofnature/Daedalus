using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>Critical-encounter roster per Occult Crescent zone, from the DynamicEvent sheet.</summary>
public static class OccultEncounters
{
    public const ushort SouthHornTerritoryId = 1252;
    public const ushort NorthHornTerritoryId = 1346;

    /// <summary>South Horn's 15 critical encounters (DynamicEvent rows 33-47).</summary>
    public static readonly IReadOnlyList<string> SouthHornCriticalEncounters =
    [
        "Scourge of the Mind",
        "The Black Regiment",
        "The Unbridled",
        "Crawling Death",
        "Calamity Bound",
        "Trial by Claw",
        "From Times Bygone",
        "Company of Stone",
        "Shark Attack",
        "On the Hunt",
        "With Extreme Prejudice",
        "Noise Complaint",
        "Cursed Concern",
        "Eternal Watch",
        "Flame of Dusk",
    ];

    /// <summary>North Horn's 15 critical encounters (DynamicEvent rows 49-63).</summary>
    public static readonly IReadOnlyList<string> NorthHornCriticalEncounters =
    [
        "Many Mouths to Feed",
        "Doubled Trouble",
        "Quarried Away",
        "Forbidden Folios",
        "Cursed Resurgence",
        "Imbalanced Diet",
        "Web of Terror",
        "A Beast Unleashed",
        "Dark Artistry",
        "Familiar Tactics",
        "Appalling Behavior",
        "Tiny Terror",
        "Lost on the Wind",
        "Ahead of the Competition",
        "Accept No Imitators",
    ];

    public static IReadOnlyList<string> CriticalEncountersFor(ushort territoryId) => territoryId switch
    {
        SouthHornTerritoryId => SouthHornCriticalEncounters,
        NorthHornTerritoryId => NorthHornCriticalEncounters,
        _ => [],
    };

    /// <summary>
    /// The 48-player raids (DynamicEvent rows 48, 64 and 65). They run inside the Horn
    /// territories and are not critical encounters.
    /// </summary>
    public static readonly IReadOnlyList<string> ForkedTowerEvents =
    [
        "The Forked Tower: Blood",
        "The Forked Tower: Magic",
        "The Forked Tower: Magic (Extreme)",
    ];

    public static bool IsForkedTower(string? encounterName)
    {
        if (string.IsNullOrWhiteSpace(encounterName))
            return false;

        foreach (var n in ForkedTowerEvents)
        {
            if (string.Equals(n, encounterName, System.StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Prefix match also covers raid tiers added later.
        return encounterName.StartsWith("The Forked Tower", System.StringComparison.OrdinalIgnoreCase);
    }
}

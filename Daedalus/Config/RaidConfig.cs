using System.Collections.Generic;

namespace Daedalus.Config;

/// <summary>Per-fight overrides, applied onto the effective config (never the saved one) in a keyed duty.</summary>
public sealed class RaidConfig
{
    /// <summary>Keyed by <c>TerritoryType</c> row id.</summary>
    public Dictionary<uint, RaidTargetingStrategy> TargetingByTerritory { get; set; } = new();

    public RaidTargetingStrategy? GetTargeting(uint territoryType) =>
        TargetingByTerritory.TryGetValue(territoryType, out var strategy) ? strategy : null;

    public RaidTargetingStrategy? GetActiveTargeting(uint territoryType)
    {
        var strategy = GetTargeting(territoryType);
        return strategy is { Enabled: true } ? strategy : null;
    }
}

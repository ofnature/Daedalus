using System;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Farm;

public readonly record struct ResolvedZone(uint TerritoryId, uint MapId, ushort SizeFactor, short OffsetX, short OffsetY, string Name);

/// <summary>Map-coordinate math (the "X: 27.4" numbers players see) and zone-name lookup for Garland locations.</summary>
public static class FarmLocationHelper
{
    /// <summary>
    /// Inverse of Dalamud's MapUtil.WorldToMap: map = 41/c * (c*(world+offset) + 1024)/2048 + 1, c = SizeFactor/100.
    /// </summary>
    public static float MapCoordToWorld(float mapCoord, ushort sizeFactor, short offset)
    {
        var c = sizeFactor / 100f;
        return (mapCoord - 1f) * 2048f / 41f - 1024f / c - offset;
    }

    public static float WorldToMapCoord(float world, ushort sizeFactor, short offset)
    {
        var c = sizeFactor / 100f;
        return (41f / c * ((c * (world + offset) + 1024f) / 2048f)) + 1f;
    }

    /// <summary>Pixel in the 2048px map texture.</summary>
    public static float WorldToMapPixel(float world, ushort sizeFactor, short offset)
        => (sizeFactor / 100f * (world + offset)) + 1024f;

    /// <summary>Overworld territory whose English place name matches, or null.</summary>
    public static ResolvedZone? ResolveZoneByName(IDataManager dataManager, string zoneName)
    {
        if (string.IsNullOrWhiteSpace(zoneName))
            return null;

        var territories = dataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>(Dalamud.Game.ClientLanguage.English);
        if (territories == null)
            return null;

        foreach (var territory in territories)
        {
            var placeName = territory.PlaceName.ValueNullable?.Name.ExtractText();
            if (placeName == null || !placeName.Equals(zoneName, StringComparison.OrdinalIgnoreCase))
                continue;

            var map = territory.Map.ValueNullable;
            if (map == null || territory.Map.RowId == 0)
                continue;

            // TerritoryIntendedUse 1 is overworld; towns and duties share place names.
            if (territory.TerritoryIntendedUse.RowId != 1)
                continue;

            return new ResolvedZone(
                territory.RowId,
                territory.Map.RowId,
                map.Value.SizeFactor,
                map.Value.OffsetX,
                map.Value.OffsetY,
                placeName);
        }

        return null;
    }

    public static unsafe bool SetMapFlag(ResolvedZone zone, float mapX, float mapY)
    {
        try
        {
            var agent = FFXIVClientStructs.FFXIV.Client.UI.Agent.AgentMap.Instance();
            if (agent == null)
                return false;

            var worldX = MapCoordToWorld(mapX, zone.SizeFactor, zone.OffsetX);
            var worldZ = MapCoordToWorld(mapY, zone.SizeFactor, zone.OffsetY);
            agent->SetFlagMapMarker(zone.TerritoryId, zone.MapId, worldX, worldZ);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

using System.Collections.Generic;

namespace Daedalus.Timeline.Parser;

public static class TimelineZoneMapping
{
    public readonly struct ZoneInfo
    {
        public string ContentId { get; init; }

        public string Name { get; init; }

        public string ResourceName { get; init; }

        public ZoneInfo(string contentId, string name, string resourceName)
        {
            ContentId = contentId;
            Name = name;
            ResourceName = resourceName;
        }
    }

    /// <summary>Keyed by territory id.</summary>
    private static readonly Dictionary<uint, ZoneInfo> ZoneMappings = new()
    {
        [1003] = new ZoneInfo("p1s", "Asphodelos: The First Circle (Savage)", "Daedalus.Timeline.Data.p1s.txt"),

        [1005] = new ZoneInfo("p2s", "Asphodelos: The Second Circle (Savage)", "Daedalus.Timeline.Data.p2s.txt"),

        [1007] = new ZoneInfo("p3s", "Asphodelos: The Third Circle (Savage)", "Daedalus.Timeline.Data.p3s.txt"),

        [1009] = new ZoneInfo("p4s", "Asphodelos: The Fourth Circle (Savage)", "Daedalus.Timeline.Data.p4s.txt"),

        [1082] = new ZoneInfo("p5s", "Abyssos: The Fifth Circle (Savage)", "Daedalus.Timeline.Data.p5s.txt"),

        [1084] = new ZoneInfo("p6s", "Abyssos: The Sixth Circle (Savage)", "Daedalus.Timeline.Data.p6s.txt"),

        [1086] = new ZoneInfo("p7s", "Abyssos: The Seventh Circle (Savage)", "Daedalus.Timeline.Data.p7s.txt"),

        [1088] = new ZoneInfo("p8s", "Abyssos: The Eighth Circle (Savage)", "Daedalus.Timeline.Data.p8s.txt"),

        [1226] = new ZoneInfo("r1s", "AAC Light-heavyweight M1 (Savage)", "Daedalus.Timeline.Data.r1s.txt"),

        [1228] = new ZoneInfo("r2s", "AAC Light-heavyweight M2 (Savage)", "Daedalus.Timeline.Data.r2s.txt"),

        [1230] = new ZoneInfo("r3s", "AAC Light-heavyweight M3 (Savage)", "Daedalus.Timeline.Data.r3s.txt"),

        [1232] = new ZoneInfo("r4s", "AAC Light-heavyweight M4 (Savage)", "Daedalus.Timeline.Data.r4s.txt"),

        [280] = new ZoneInfo("ucob", "The Unending Coil of Bahamut (Ultimate)", "Daedalus.Timeline.Data.ucob.txt"),

        [539] = new ZoneInfo("uwu", "The Weapon's Refrain (Ultimate)", "Daedalus.Timeline.Data.uwu.txt"),

        [694] = new ZoneInfo("tea", "The Epic of Alexander (Ultimate)", "Daedalus.Timeline.Data.tea.txt"),

        [968] = new ZoneInfo("dsu", "Dragonsong's Reprise (Ultimate)", "Daedalus.Timeline.Data.dsu.txt"),

        [1122] = new ZoneInfo("top", "The Omega Protocol (Ultimate)", "Daedalus.Timeline.Data.top.txt"),

        [1238] = new ZoneInfo("fru", "Futures Rewritten (Ultimate)", "Daedalus.Timeline.Data.fru.txt"),
    };

    public static ZoneInfo? GetZoneInfo(uint zoneId)
        => ZoneMappings.TryGetValue(zoneId, out var info) ? info : null;

    public static bool HasTimeline(uint zoneId)
        => ZoneMappings.ContainsKey(zoneId);

    public static IEnumerable<uint> GetSupportedZones()
        => ZoneMappings.Keys;
}

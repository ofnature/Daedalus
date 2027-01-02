using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Services.Drawing;

namespace Daedalus.Services.Occult;

/// <summary>
/// Records every coffer seen in an Occult zone, with position and tier. It collects and counts; it predicts nothing.
/// </summary>
public sealed class ChestLedger
{
    /// <summary>Two sightings closer than this are the same spawn point.</summary>
    public const float SameSpotYalms = 3f;

    /// <summary>The hidden pot coffer an elixir hunt leads to.</summary>
    public const string SourceEventObj = "EventObj";

    /// <summary>Ordinary world chest, rolled per player on instance entry.</summary>
    public const string SourceTreasure = "Treasure";

    /// <summary>
    /// A carrot dig spot, not a chest; it has no tier. BOCCHI's carrot positions cover South Horn only.
    /// </summary>
    public const string SourceCarrot = "Carrot";

    /// <summary>
    /// Seen during a hunt and an EventObj coffer: the hunt flag alone also marks ordinary chests passed mid-hunt.
    /// A Fortune Carrot chest opened mid-hunt would also pass; <see cref="ChestLedgerEntry.BaseId"/> is kept to
    /// tell them apart once its id is known.
    /// </summary>
    public static bool IsPotHuntCandidate(ChestLedgerEntry? entry)
        => entry is { FoundDuringTreasureHunt: true }
           && string.Equals(entry.Source, SourceEventObj, StringComparison.OrdinalIgnoreCase);

    public const int MaxEntries = 500;

    private readonly PhantomConfig? _config;
    private readonly IObjectTable? _objectTable;
    private readonly IClientState? _clientState;
    private readonly IDataManager? _dataManager;
    private readonly System.Action? _save;
    private readonly string? _configDirectory;

    /// <summary>
    /// An EventObj coffer that vanishes within this distance was opened; farther away it more likely left draw range.
    /// </summary>
    public const float OpenProximityYalms = 6f;

    private readonly Dictionary<uint, uint> _sceneryIdByBaseId = [];

    private bool _dirty;
    private DateTime _lastSaveUtc = DateTime.MinValue;

#if DEBUG
    /// <summary>
    /// Spots whose tier was counted this visit. Tiers are rolled per player on instance entry, so one visit is one sample.
    /// </summary>
    private readonly HashSet<string> _countedThisVisit = [];
    private ushort _lastZone;
#endif

#if DEBUG
    /// <summary>
    /// Coffers in view, so an open shows as a transition.
    /// </summary>
    private readonly Dictionary<ulong, TrackedCoffer> _tracked = [];

    private sealed class TrackedCoffer
    {
        public Vector3 Position;
        public TreasureTier Tier;
        public bool WasOpened;
        public bool IsEventObj;
        public uint BaseId;
        public float LastDistance;
        public bool Counted;
    }
#endif

    internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

    public ChestLedger(
        PhantomConfig? config,
        IObjectTable? objectTable,
        IClientState? clientState,
        IDataManager? dataManager,
        System.Action? save,
        string? configDirectory = null)
    {
        _configDirectory = configDirectory;
        _config = config;
        _objectTable = objectTable;
        _clientState = clientState;
        _dataManager = dataManager;
        _save = save;

        LoadSeed();
    }

    /// <summary>
    /// Adds the embedded <c>Data/OccultChestSeed.json</c> spots not already known. Add-only, not
    /// <see cref="Merge"/>: merging sums counts, and the seed is applied on every launch.
    /// </summary>
    private void LoadSeed()
    {
        if (_config is null)
            return;

        try
        {
            var asm = typeof(ChestLedger).Assembly;
            var resource = System.Linq.Enumerable.FirstOrDefault(
                asm.GetManifestResourceNames(),
                n => n.EndsWith("OccultChestSeed.json", System.StringComparison.Ordinal));
            if (resource is null)
                return;

            using var stream = asm.GetManifestResourceStream(resource);
            if (stream is null)
                return;

            using var reader = new System.IO.StreamReader(stream);
            var seed = System.Text.Json.JsonSerializer.Deserialize<List<ChestLedgerEntry>>(reader.ReadToEnd());
            if (seed is null)
                return;

            var added = 0;
            foreach (var entry in seed)
            {
                if (entry is null)
                    continue;
                if (FindSpot(_config.ChestLedger, entry.Zone, new Vector3(entry.X, entry.Y, entry.Z)) is not null)
                    continue;

                BackfillTierCounts(entry);
                _config.ChestLedger.Add(entry);
                added++;
            }

            if (added > 0)
                _save?.Invoke();
        }
        catch
        {
            // A bad seed leaves the character's own ledger.
        }
    }

    public int TotalEntries => _config?.ChestLedger.Count ?? 0;

    public int TotalOpened
    {
        get
        {
            if (_config is null)
                return 0;

            var total = 0;
            foreach (var entry in _config.ChestLedger)
                total += entry.TimesOpened;
            return total;
        }
    }

    public int EntriesForCurrentZone()
    {
        if (_config is null || _clientState is null)
            return 0;

        var zone = (ushort)_clientState.TerritoryType;
        var count = 0;
        foreach (var entry in _config.ChestLedger)
        {
            if (entry.Zone == zone)
                count++;
        }

        return count;
    }

    /// <summary>
    /// Framework tick. Collects in Debug builds only; Release only reads the ledger and seed.
    /// </summary>
    public void Update()
    {
#if !DEBUG
        return;
#else
        if (_config is null || _objectTable is null || _clientState is null)
            return;

        var zone = (ushort)_clientState.TerritoryType;
        if (zone != _lastZone)
        {
            // New instance, fresh rolls.
            _countedThisVisit.Clear();
            _lastZone = zone;
        }

        if (!Data.PhantomJobData.OccultTerritoryIds.Contains(zone))
            return;

        var now = UtcNow();
        var player = _objectTable.LocalPlayer;
        var seen = new HashSet<ulong>();

        var duringHunt = IsTreasureHuntActive(player);

        foreach (var obj in _objectTable)
        {
            // Not the guide-line filter: it requires IsTargetable, and an opened coffer stops being targetable.
            var isEventObj = obj.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.EventObj;
            var isCarrot = isEventObj && obj.BaseId == WorldLineSelector.CarrotBaseId;
            var isCoffer = obj.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.Treasure
                || (isEventObj && IsCofferName(obj.Name.TextValue));
            if (!isCoffer && !isCarrot)
                continue;

            // Carrot spots are fixed: position only.
            if (isCarrot)
            {
                if (Record(_config.ChestLedger, zone, obj.Position, TreasureTier.Unknown, now,
                        countTier: false, source: SourceCarrot, baseId: obj.BaseId))
                    _dirty = true;
                continue;
            }

            seen.Add(obj.GameObjectId);

            // EventObj coffers carry the tier in their name ("Gold Coffer"), Treasure objects in their scenery model.
            var tier = isEventObj
                ? TierFromCofferName(obj.Name.TextValue)
                : WorldLineSelector.TierFromSceneryId(ResolveSceneryId(obj.BaseId));

            if (!_tracked.TryGetValue(obj.GameObjectId, out var tracked))
            {
                tracked = new TrackedCoffer();
                _tracked[obj.GameObjectId] = tracked;
            }

            var nowOpened = !isEventObj && IsOpened(obj);
            var justOpened = BecameOpened(tracked.WasOpened, nowOpened);

            tracked.Position = obj.Position;
            tracked.Tier = tier;
            tracked.WasOpened = nowOpened;
            tracked.IsEventObj = isEventObj;
            tracked.BaseId = obj.BaseId;
            tracked.LastDistance = player is null ? float.MaxValue : Vector3.Distance(player.Position, obj.Position);

            if (justOpened)
                tracked.Counted = true;

            var spotKey = $"{zone}:{(int)obj.Position.X}:{(int)obj.Position.Z}";
            var countTier = _countedThisVisit.Add(spotKey);

            if (Record(_config.ChestLedger, zone, obj.Position, tier, now,
                    opened: justOpened, duringTreasureHunt: duringHunt, countTier: countTier,
                    source: isEventObj ? SourceEventObj : SourceTreasure, baseId: obj.BaseId))
                _dirty = true;
        }

        // An EventObj coffer has no Opened flag, so vanishing next to the player is the only sign it was looted.
        if (_tracked.Count > 0)
        {
            var gone = new List<ulong>();
            foreach (var kv in _tracked)
            {
                if (seen.Contains(kv.Key))
                    continue;

                gone.Add(kv.Key);
                var coffer = kv.Value;
                if (!coffer.IsEventObj || coffer.Counted || !DespawnedIntoPickup(coffer.LastDistance))
                    continue;

                if (Record(_config.ChestLedger, zone, coffer.Position, coffer.Tier, now,
                        opened: true, duringTreasureHunt: duringHunt,
                        source: coffer.IsEventObj ? SourceEventObj : SourceTreasure, baseId: coffer.BaseId))
                    _dirty = true;
            }

            foreach (var id in gone)
                _tracked.Remove(id);
        }

        FlushIfDue();
#endif
    }

    /// <summary>
    /// Pot coffers are EventObj and name themselves ("Gold Coffer"); their BaseIds are mostly unknown.
    /// </summary>
    public static bool IsCofferName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Contains("Coffer", StringComparison.OrdinalIgnoreCase);

    public static TreasureTier TierFromCofferName(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return TreasureTier.Unknown;
        if (name.Contains("Gold", StringComparison.OrdinalIgnoreCase))
            return TreasureTier.Gold;
        if (name.Contains("Silver", StringComparison.OrdinalIgnoreCase))
            return TreasureTier.Silver;
        if (name.Contains("Bronze", StringComparison.OrdinalIgnoreCase))
            return TreasureTier.Bronze;

        return TreasureTier.Unknown;
    }

    /// <summary>
    /// A coffer reads Opened for as long as it lingers, so only the transition counts.
    /// </summary>
    public static bool BecameOpened(bool previouslyOpened, bool nowOpened) => !previouslyOpened && nowOpened;

    public static bool DespawnedIntoPickup(float lastDistanceYalms) =>
        lastDistanceYalms <= OpenProximityYalms;

    /// <summary>
    /// Merges one sighting; true when something changed. Same zone within <see cref="SameSpotYalms"/> is the same spot.
    /// </summary>
    public static bool Record(
        List<ChestLedgerEntry> ledger, ushort zone, Vector3 position, TreasureTier tier, DateTime nowUtc,
        bool opened = false, bool duringTreasureHunt = false, bool countTier = true,
        string source = SourceTreasure, uint baseId = 0)
    {
        if (ledger is null)
            return false;

        var stamp = new DateTimeOffset(DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc)).ToUnixTimeSeconds();
        var tierName = tier.ToString();

        foreach (var entry in ledger)
        {
            if (entry.Zone != zone)
                continue;
            if (Vector3.DistanceSquared(new Vector3(entry.X, entry.Y, entry.Z), position) > SameSpotYalms * SameSpotYalms)
                continue;

            // A chest sits there for minutes while Update runs every frame, so a sighting is new after 60s.
            var newSighting = stamp - entry.LastSeenUnixSeconds >= 60;
            var changed = false;

            if (newSighting)
            {
                entry.TimesSeen++;
                changed = true;
            }

            if (opened)
            {
                entry.TimesOpened++;
                changed = true;
            }

            if (baseId != 0 && entry.BaseId != baseId)
            {
                entry.BaseId = baseId;
                changed = true;
            }

            if (!string.IsNullOrWhiteSpace(source) && entry.Source != source)
            {
                entry.Source = source;
                changed = true;
            }

            // Sticky once set.
            if (duringTreasureHunt && !entry.FoundDuringTreasureHunt)
            {
                entry.FoundDuringTreasureHunt = true;
                changed = true;
            }

            // Counted, not overwritten, so a spot that varies shows as varying.
            if (tier != TreasureTier.Unknown)
            {
                BackfillTierCounts(entry);
                if (countTier)
                {
                    CountTier(entry, tierName);
                    changed = true;
                }
            }

            if (changed)
                entry.LastSeenUnixSeconds = stamp;

            return changed;
        }

        if (ledger.Count >= MaxEntries)
            return false;

        var added = new ChestLedgerEntry
        {
            Zone = zone,
            X = position.X,
            Y = position.Y,
            Z = position.Z,
            TimesSeen = 1,
            TimesOpened = opened ? 1 : 0,
            FoundDuringTreasureHunt = duringTreasureHunt,
            Source = source,
            BaseId = baseId,
            FirstSeenUnixSeconds = stamp,
            LastSeenUnixSeconds = stamp,
        };
        if (tier != TreasureTier.Unknown && countTier)
            CountTier(added, tierName);
        else if (tier != TreasureTier.Unknown)
            added.Tier = tierName;
        else
            added.Tier = tierName;

        ledger.Add(added);
        return true;
    }

    /// <summary>
    /// Writes the ledger as JSON for baking into the seed. Returns the path, or null when there is nothing to write.
    /// </summary>
    public string? ExportSeed(string? directory = null)
    {
        directory ??= _configDirectory;
        if (_config is null || _config.ChestLedger.Count == 0 || string.IsNullOrWhiteSpace(directory))
            return null;

        // Character-stamped so toons sharing a config folder do not overwrite each other.
        var path = System.IO.Path.Combine(directory, $"occult-chests{ExportSuffix()}.json");
        var json = System.Text.Json.JsonSerializer.Serialize(
            _config.ChestLedger,
            new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
        System.IO.File.WriteAllText(path, json);
        return path;
    }

    /// <summary>"-Character_Name", or empty when the name is unknown.</summary>
    private string ExportSuffix()
    {
        var name = _objectTable?.LocalPlayer?.Name.TextValue;
        return string.IsNullOrWhiteSpace(name) ? string.Empty : "-" + SanitizeForFileName(name);
    }

    public static string SanitizeForFileName(string value)
    {
        var invalid = System.IO.Path.GetInvalidFileNameChars();
        var builder = new System.Text.StringBuilder(value.Length);
        foreach (var c in value)
            builder.Append(Array.IndexOf(invalid, c) >= 0 || c == ' ' ? '_' : c);
        return builder.ToString();
    }

    /// <summary>
    /// Folds one toon's ledger into another: counts sum, earliest first-seen and latest last-seen win, and a
    /// known tier beats Unknown. Returns the number of entries added rather than merged.
    /// </summary>
    public static int Merge(List<ChestLedgerEntry> into, IEnumerable<ChestLedgerEntry>? incoming)
    {
        if (into is null || incoming is null)
            return 0;

        var added = 0;
        foreach (var entry in incoming)
        {
            if (entry is null)
                continue;

            BackfillTierCounts(entry);

            var match = FindSpot(into, entry.Zone, new Vector3(entry.X, entry.Y, entry.Z));
            if (match is null)
            {
                into.Add(entry);
                added++;
                continue;
            }

            BackfillTierCounts(match);

            match.TimesSeen += entry.TimesSeen;
            match.TimesOpened += entry.TimesOpened;
            match.FoundDuringTreasureHunt |= entry.FoundDuringTreasureHunt;
            if (entry.BaseId != 0 && match.BaseId == 0)
                match.BaseId = entry.BaseId;

            if (!string.IsNullOrWhiteSpace(entry.Source) && entry.Source != SourceTreasure)
                match.Source = entry.Source;

            if (entry.FirstSeenUnixSeconds > 0
                && (match.FirstSeenUnixSeconds == 0 || entry.FirstSeenUnixSeconds < match.FirstSeenUnixSeconds))
                match.FirstSeenUnixSeconds = entry.FirstSeenUnixSeconds;

            if (entry.LastSeenUnixSeconds > match.LastSeenUnixSeconds)
                match.LastSeenUnixSeconds = entry.LastSeenUnixSeconds;

            if (entry.TierCounts is { Count: > 0 })
            {
                match.TierCounts ??= [];
                foreach (var kv in entry.TierCounts)
                {
                    match.TierCounts[kv.Key] = match.TierCounts.TryGetValue(kv.Key, out var seen)
                        ? seen + kv.Value
                        : kv.Value;
                }

                match.Tier = DominantTier(match);
            }
            else if (!string.Equals(entry.Tier, "Unknown", StringComparison.OrdinalIgnoreCase)
                     && string.Equals(match.Tier, "Unknown", StringComparison.OrdinalIgnoreCase))
            {
                // Older export with no distribution: the scalar counts as one observation.
                CountTier(match, entry.Tier);
            }
        }

        return added;
    }

    /// <summary>
    /// Counts one observation and sets <see cref="ChestLedgerEntry.Tier"/> to the leading tier.
    /// </summary>
    public static void CountTier(ChestLedgerEntry entry, string tierName)
    {
        if (entry is null || string.IsNullOrWhiteSpace(tierName))
            return;

        entry.TierCounts ??= [];
        entry.TierCounts[tierName] = entry.TierCounts.TryGetValue(tierName, out var seen) ? seen + 1 : 1;
        entry.Tier = DominantTier(entry);
    }

    /// <summary>
    /// Older entries carry only the scalar Tier; it becomes TimesSeen observations.
    /// </summary>
    public static void BackfillTierCounts(ChestLedgerEntry entry)
    {
        if (entry is null)
            return;

        entry.TierCounts ??= [];
        if (entry.TierCounts.Count > 0)
            return;
        if (string.IsNullOrWhiteSpace(entry.Tier)
            || string.Equals(entry.Tier, "Unknown", StringComparison.OrdinalIgnoreCase))
            return;

        entry.TierCounts[entry.Tier] = Math.Max(1, entry.TimesSeen);
    }

    public static string DominantTier(ChestLedgerEntry entry)
    {
        if (entry?.TierCounts is not { Count: > 0 })
            return entry?.Tier ?? "Unknown";

        var best = "Unknown";
        var bestCount = 0;
        foreach (var kv in entry.TierCounts)
        {
            if (kv.Value > bestCount)
            {
                best = kv.Key;
                bestCount = kv.Value;
            }
        }

        return best;
    }

    public static bool IsMixedTier(ChestLedgerEntry entry)
    {
        if (entry?.TierCounts is not { Count: > 1 })
            return false;

        var distinct = 0;
        foreach (var kv in entry.TierCounts)
        {
            if (kv.Value > 0)
                distinct++;
        }

        return distinct > 1;
    }

    private static ChestLedgerEntry? FindSpot(List<ChestLedgerEntry> ledger, ushort zone, Vector3 position)
    {
        foreach (var entry in ledger)
        {
            if (entry.Zone != zone)
                continue;
            if (Vector3.DistanceSquared(new Vector3(entry.X, entry.Y, entry.Z), position) <= SameSpotYalms * SameSpotYalms)
                return entry;
        }

        return null;
    }

    /// <summary>Saves at most every 30s.</summary>
    private void FlushIfDue()
    {
        if (!_dirty)
            return;

        var now = UtcNow();
        if ((now - _lastSaveUtc).TotalSeconds < 30)
            return;

        _dirty = false;
        _lastSaveUtc = now;
        _save?.Invoke();
    }

    /// <summary>
    /// The Opened flag of the ClientStructs Treasure struct, as BOCCHI reads it. Unreadable reads as not opened.
    /// </summary>
    private static unsafe bool IsOpened(IGameObject obj)
    {
        try
        {
            if (obj.Address == nint.Zero)
                return false;

            var treasure = (FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure*)obj.Address;
            return treasure != null
                && treasure->Flags.HasFlag(FFXIVClientStructs.FFXIV.Client.Game.Object.Treasure.TreasureFlags.Opened);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// The "Cache Me if You Can" status the Magical Elixir grants while hunting the hidden coffer.
    /// </summary>
    private static bool IsTreasureHuntActive(Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter? player)
    {
        if (player?.StatusList is not { } statuses)
            return false;

        foreach (var status in statuses)
        {
            if (status != null && status.StatusId == PotFateTracker.TreasureHuntStatusId)
                return true;
        }

        return false;
    }

    private uint ResolveSceneryId(uint baseId)
    {
        if (_sceneryIdByBaseId.TryGetValue(baseId, out var cached))
            return cached;

        var sceneryId = _dataManager?.GetExcelSheet<Lumina.Excel.Sheets.Treasure>()?
            .GetRowOrDefault(baseId)?.SGB.RowId ?? 0u;
        _sceneryIdByBaseId[baseId] = sceneryId;
        return sceneryId;
    }
}

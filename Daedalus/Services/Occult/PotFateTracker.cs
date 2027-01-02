using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Occult;

/// <summary>
/// Times the magic-pot FATEs, which alternate between two spots per Horn. The countdown starts from
/// <see cref="ExpectedCycleSeconds"/> and switches to the measured gap once a FATE has spawned twice.
/// </summary>
public sealed class PotFateTracker
{
    /// <summary>
    /// "Cache Me if You Can": the treasure-hunt status the Magical Elixir grants after a pot FATE.
    /// </summary>
    public const uint TreasureHuntStatusId = 1531;

    /// <summary>A pot FATE every ~30 minutes, alternating between the two spots.</summary>
    public const double ExpectedCycleSeconds = 30 * 60;

    /// <summary>
    /// Matched case-insensitively against live FATE names.
    /// </summary>
    public static readonly IReadOnlyDictionary<ushort, IReadOnlyList<string>> PotFatesByZone =
        new Dictionary<ushort, IReadOnlyList<string>>
        {
            [Data.PhantomJobData.NorthHornTerritoryId] = new[] { "In a Pot of Bother", "Daylight Pottery" },
            // "Persistent Pots" the FATE is not "Persistent Pot" the escorted NPC.
            [Data.PhantomJobData.SouthHornTerritoryId] = new[] { "Pleading Pots", "Persistent Pots" },
        };

    /// <summary>
    /// Where each pot FATE sits within its own Horn.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> SpotLabels =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Daylight Pottery"] = "north pots",
            ["In a Pot of Bother"] = "south pots",
            ["Persistent Pots"] = "north pots",
            ["Pleading Pots"] = "south pots",
        };

    /// <summary>Empty for an unknown FATE.</summary>
    public static string DescribeSpot(string fateName) =>
        !string.IsNullOrWhiteSpace(fateName) && SpotLabels.TryGetValue(fateName, out var label)
            ? label
            : string.Empty;

    /// <summary>E.g. "Daylight Pottery (north pots)".</summary>
    public static string NameWithSpot(string fateName)
    {
        var spot = DescribeSpot(fateName);
        return spot.Length == 0 ? fateName : $"{fateName} ({spot})";
    }

    /// <summary>For the current zone; empty when unknown.</summary>
    public IReadOnlyList<string> PotFateNames =>
        PotFatesByZone.TryGetValue((ushort)_clientState.TerritoryType, out var names)
            ? names
            : System.Array.Empty<string>();

    public const double ImminentWarningSeconds = 60;

    private readonly IFateTable? _fateTable;
    private readonly IClientState _clientState;
    private readonly IGameGui? _gameGui;
    private readonly IDataManager? _dataManager;

    private System.Numerics.Vector3? _activePosition;

    // Keyed by zone and name so one Horn's spawn never resets the other's timer.
    private readonly Dictionary<(ushort Zone, string Name), DateTime> _lastSeenUtc = new();
    private readonly Dictionary<(ushort Zone, string Name), double> _observedCycleSeconds = new();
    private readonly HashSet<(ushort Zone, string Name)> _activeNow = new();

    private readonly Config.PhantomConfig? _config;
    private readonly System.Action? _save;

    public PotFateTracker(IFateTable? fateTable, IClientState clientState,
        IGameGui? gameGui = null, IDataManager? dataManager = null,
        Config.PhantomConfig? config = null, System.Action? save = null)
    {
        _fateTable = fateTable;
        _clientState = clientState;
        _gameGui = gameGui;
        _dataManager = dataManager;
        _config = config;
        _save = save;

        LoadHistory();
    }

    /// <summary>
    /// Keeps the countdown across a plugin reload.
    /// </summary>
    private void LoadHistory()
    {
        if (_config?.PotFateHistory is not { Count: > 0 } history)
            return;

        foreach (var entry in history)
        {
            if (!TryParseHistoryKey(entry.Key, out var key))
                continue;

            _lastSeenUtc[key] = DateTimeOffset.FromUnixTimeSeconds(entry.Value.LastSeenUnixSeconds).UtcDateTime;
            if (entry.Value.CycleSeconds is { } cycle && cycle > 0)
                _observedCycleSeconds[key] = cycle;
        }
    }

    private void SaveHistory((ushort Zone, string Name) key)
    {
        if (_config is null)
            return;

        var stored = new Config.PotFateSighting
        {
            LastSeenUnixSeconds = new DateTimeOffset(DateTime.SpecifyKind(_lastSeenUtc[key], DateTimeKind.Utc))
                .ToUnixTimeSeconds(),
            CycleSeconds = _observedCycleSeconds.TryGetValue(key, out var cycle) ? cycle : null,
        };

        _config.PotFateHistory[HistoryKey(key)] = stored;
        _save?.Invoke();
    }

    /// <summary>
    /// A no-op when already empty, since <see cref="Update"/> calls it every tick outside the zone.
    /// </summary>
    internal void ClearHistory()
    {
        var hadMemory = _lastSeenUtc.Count > 0 || _observedCycleSeconds.Count > 0 || _activeNow.Count > 0;
        var hadStored = _config is { PotFateHistory.Count: > 0 };
        if (!hadMemory && !hadStored)
            return;

        _lastSeenUtc.Clear();
        _observedCycleSeconds.Clear();
        _activeNow.Clear();
        _activePosition = null;

        if (hadStored)
        {
            _config!.PotFateHistory.Clear();
            _save?.Invoke();
        }
    }

    private static string HistoryKey((ushort Zone, string Name) key) => $"{key.Zone}:{key.Name}";

    private static bool TryParseHistoryKey(string raw, out (ushort Zone, string Name) key)
    {
        key = default;
        var split = raw.IndexOf(':');
        if (split <= 0 || split == raw.Length - 1)
            return false;
        if (!ushort.TryParse(raw[..split], out var zone))
            return false;

        key = (zone, raw[(split + 1)..]);
        return true;
    }

    /// <summary>Also true when overdue.</summary>
    public bool PotImminent => SecondsUntilNextPot() is { } s && s <= ImminentWarningSeconds;

    public bool CanOpenMap => _activePosition is not null && _gameGui is not null && _dataManager is not null;

    /// <summary>
    /// Flags the live FATE's own position; published coordinates disagree.
    /// </summary>
    public void OpenMapToActivePot()
    {
        if (_activePosition is not { } pos || _gameGui is null || _dataManager is null)
            return;

        try
        {
            var territory = (uint)_clientState.TerritoryType;
            var mapId = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>()
                ?.GetRowOrDefault(territory)?.Map.RowId ?? 0;
            if (mapId != 0)
                _gameGui.OpenMapWithMapLink(territory, mapId, pos);
        }
        catch
        {
        }
    }

    internal Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

    /// <summary>Name of the live pot FATE, or null.</summary>
    public string? ActiveFate => _activeNow.Count > 0 ? _activeNow.First().Name : null;

    /// <summary>Framework tick.</summary>
    public void Update()
    {
        var zone = (ushort)_clientState.TerritoryType;

        // The zone is instanced, so history from the last instance says nothing about the next.
        if (!Data.PhantomJobData.OccultTerritoryIds.Contains(zone))
        {
            ClearHistory();
            return;
        }

        if (_fateTable is null)
            return;
        var now = UtcNow();
        var seen = new HashSet<(ushort, string)>();

        foreach (var fate in _fateTable)
        {
            var name = fate.Name.TextValue ?? string.Empty;
            if (!IsPotFate(zone, name))
                continue;

            var key = (zone, name);
            seen.Add(key);
            _activePosition = fate.Position;
            if (_activeNow.Contains(key))
                continue;

            // New spawn: the gap since the last one is the measured cycle.
            if (_lastSeenUtc.TryGetValue(key, out var previous))
            {
                var gap = (now - previous).TotalSeconds;
                if (gap > 60)
                    _observedCycleSeconds[key] = gap;
            }

            _lastSeenUtc[key] = now;
            SaveHistory(key);
        }

        _activeNow.Clear();
        foreach (var k in seen)
            _activeNow.Add(k);

        if (seen.Count == 0)
            _activePosition = null;
    }

    public static bool IsPotFate(ushort territoryId, string fateName) =>
        PotFatesByZone.TryGetValue(territoryId, out var names)
        && names.Any(n => string.Equals(n, fateName, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Null if never seen; negative when overdue.
    /// </summary>
    public double? SecondsUntilExpected(string fateName)
    {
        var key = ((ushort)_clientState.TerritoryType, fateName);
        if (!_lastSeenUtc.TryGetValue(key, out var last))
            return null;

        var cycle = _observedCycleSeconds.TryGetValue(key, out var measured)
            ? measured
            : ExpectedCycleSeconds * 2; // the two spots alternate, so each FATE is ~1h apart
        return cycle - (UtcNow() - last).TotalSeconds;
    }

    /// <summary>True when the cycle was measured rather than the default.</summary>
    public bool CycleIsMeasured(string fateName) =>
        _observedCycleSeconds.ContainsKey(((ushort)_clientState.TerritoryType, fateName));

    /// <summary>
    /// Until the next pot FATE at either spot in this zone; null until one has been seen.
    /// </summary>
    public double? SecondsUntilNextPot()
    {
        var zone = (ushort)_clientState.TerritoryType;
        DateTime? latest = null;
        foreach (var kv in _lastSeenUtc)
        {
            if (kv.Key.Zone == zone && (latest is null || kv.Value > latest))
                latest = kv.Value;
        }

        return latest is null ? null : ExpectedCycleSeconds - (UtcNow() - latest.Value).TotalSeconds;
    }

    public DateTime? LastSeenUtc(string fateName) =>
        _lastSeenUtc.TryGetValue(((ushort)_clientState.TerritoryType, fateName), out var t) ? t : null;
}

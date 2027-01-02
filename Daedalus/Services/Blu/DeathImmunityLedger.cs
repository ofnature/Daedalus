using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Blu;

/// <summary>Death-family susceptibility for one enemy species (BNpcName id).</summary>
public enum DeathImmunityVerdict
{
    Unknown = 0,
    Vulnerable = 1,
    Immune = 2,
}

/// <summary>NameId is the language-independent species key.</summary>
public sealed class DeathLedgerEntry
{
    [JsonPropertyName("id")] public uint NameId { get; set; }
    [JsonPropertyName("n")] public string Name { get; set; } = "";
    [JsonPropertyName("z")] public string Zone { get; set; } = "";
    [JsonPropertyName("tid")] public ushort TerritoryId { get; set; }
    [JsonPropertyName("v")] public DeathImmunityVerdict Verdict { get; set; }
    [JsonPropertyName("c")] public int Confirms { get; set; }
    [JsonPropertyName("hp")] public uint MaxHpSeen { get; set; }
    [JsonPropertyName("ts")] public long LastSeenUnix { get; set; }
}

/// <summary>What the action-effect packet said a death-family cast did to the target.</summary>
public enum ProbeObservation
{
    Hit,

    /// <summary>The accuracy roll failed, which says nothing about immunity.</summary>
    Missed,

    /// <summary>Full resist, invulnerable or "has no effect".</summary>
    NoEffect,
}

public interface IDeathImmunityLedger
{
    DeathImmunityVerdict GetVerdict(uint bnpcNameId);

    /// <summary>
    /// Fallback path: re-reads the target's HP after the cast resolves. Superseded by
    /// <see cref="NotifyProbeObservation"/> when the effect packet is seen.
    /// </summary>
    void NotifyProbeCast(ulong targetGameObjectId, uint bnpcNameId, string name, uint maxHp, uint hpBefore);

    /// <summary>
    /// Authoritative; replaces any pending HP probe for the target. A miss cancels it, since untouched HP after a
    /// missed roll must not read as Immune.
    /// </summary>
    void NotifyProbeObservation(ulong targetGameObjectId, uint bnpcNameId, string name, uint maxHp, ProbeObservation observation);

    IReadOnlyList<DeathLedgerEntry> Entries { get; }

    IReadOnlyList<DeathLedgerEntry> EntriesForTerritory(ushort territoryId);

    /// <summary>Per frame: resolves pending probes and saves, debounced.</summary>
    void Update();

    void ClearAll();
}

/// <summary>
/// Learns which enemies the death-family spells work on (one shared immunity flag: Missile, Tail Screw, Launcher,
/// Level 5 Death, Ultravibration). An invulnerability phase can falsely mark Immune; a later hit flips it back.
/// </summary>
public sealed class DeathImmunityLedger : IDeathImmunityLedger
{
    private const double ResolveDelaySeconds = 3.0;  // 2.0s cast + effect/HP-sync latency
    private const float VulnerableDropRatio = 0.65f; // Missile takes about 50% of current HP
    private const float ImmuneKeepRatio = 0.90f;

    private readonly string _filePath;
    private readonly IObjectTable? _objectTable;
    private readonly Func<string>? _zoneNameProvider;
    private readonly Func<ushort>? _territoryIdProvider;
    private readonly IPluginLog? _log;

    private readonly Dictionary<uint, DeathLedgerEntry> _entries = new();
    private readonly List<PendingProbe> _pending = new();
    private bool _dirty;
    private DateTime _lastSaveUtc = DateTime.MinValue;

    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    internal int PendingProbeCount => _pending.Count;

    /// <summary>
    /// A rotation-dispatched Missile is also seen by the action-effect hook, and both call NotifyProbeCast. Longer
    /// than the 3 s resolve delay so the duplicate cannot slip in after the first probe resolves.
    /// </summary>
    private const double ProbeDedupSeconds = 4.0;

    /// <summary>Real casts are a GCD of 2.5 s or more apart.</summary>
    private const double DirectDedupSeconds = 1.5;

    private readonly Dictionary<ulong, DateTime> _lastDirectUtc = new();

    private sealed class PendingProbe
    {
        public ulong TargetId;
        public uint NameId;
        public string Name = "";
        public uint MaxHp;
        public uint HpBefore;
        public DateTime CastUtc;
    }

    public DeathImmunityLedger(
        string configDirectory,
        IObjectTable? objectTable,
        Func<string>? zoneNameProvider = null,
        IPluginLog? log = null,
        Func<ushort>? territoryIdProvider = null)
    {
        _filePath = Path.Combine(configDirectory, "death-immunity-ledger.json");
        _objectTable = objectTable;
        _zoneNameProvider = zoneNameProvider;
        _territoryIdProvider = territoryIdProvider;
        _log = log;
        Load();
    }

    public IReadOnlyList<DeathLedgerEntry> EntriesForTerritory(ushort territoryId)
    {
        if (territoryId == 0)
            return Array.Empty<DeathLedgerEntry>();
        lock (_entries)
            return _entries.Values
                .Where(e => e.TerritoryId == territoryId)
                .OrderBy(e => e.Name, StringComparer.Ordinal)
                .ToList();
    }

    public IReadOnlyList<DeathLedgerEntry> Entries
    {
        get { lock (_entries) return _entries.Values.OrderBy(e => e.Name, StringComparer.Ordinal).ToList(); }
    }

    public DeathImmunityVerdict GetVerdict(uint bnpcNameId)
    {
        lock (_entries)
            return _entries.TryGetValue(bnpcNameId, out var e) ? e.Verdict : DeathImmunityVerdict.Unknown;
    }

    public void NotifyProbeCast(ulong targetGameObjectId, uint bnpcNameId, string name, uint maxHp, uint hpBefore)
    {
        if (bnpcNameId == 0 || hpBefore == 0)
            return;

        var now = UtcNow();
        foreach (var existing in _pending)
        {
            if (existing.TargetId == targetGameObjectId
                && (now - existing.CastUtc).TotalSeconds < ProbeDedupSeconds)
                return; // same cast seen by both the dispatch path and the effect hook
        }

        _pending.Add(new PendingProbe
        {
            TargetId = targetGameObjectId,
            NameId = bnpcNameId,
            Name = name,
            MaxHp = maxHp,
            HpBefore = hpBefore,
            CastUtc = now,
        });
    }

    public void NotifyProbeObservation(ulong targetGameObjectId, uint bnpcNameId, string name, uint maxHp, ProbeObservation observation)
    {
        if (bnpcNameId == 0)
            return;

        var now = UtcNow();

        _pending.RemoveAll(p => p.TargetId == targetGameObjectId);

        if (observation == ProbeObservation.Missed)
            return;

        if (_lastDirectUtc.TryGetValue(targetGameObjectId, out var last)
            && (now - last).TotalSeconds < DirectDedupSeconds)
            return;
        _lastDirectUtc[targetGameObjectId] = now;

        Record(new PendingProbe
        {
            TargetId = targetGameObjectId,
            NameId = bnpcNameId,
            Name = name,
            MaxHp = maxHp,
            CastUtc = now,
        }, observation == ProbeObservation.Hit ? DeathImmunityVerdict.Vulnerable : DeathImmunityVerdict.Immune);
    }

    /// <summary>
    /// Dead or gone counts as Vulnerable. The band between the two ratios is inconclusive and returns Unknown.
    /// </summary>
    public static DeathImmunityVerdict ResolveProbe(float hpBefore, float hpNow, bool deadOrGone)
    {
        if (deadOrGone)
            return DeathImmunityVerdict.Vulnerable;
        if (hpBefore <= 0f)
            return DeathImmunityVerdict.Unknown;
        var ratio = hpNow / hpBefore;
        if (ratio <= VulnerableDropRatio)
            return DeathImmunityVerdict.Vulnerable;
        if (ratio >= ImmuneKeepRatio)
            return DeathImmunityVerdict.Immune;
        return DeathImmunityVerdict.Unknown;
    }

    public void Update()
    {
        var now = UtcNow();

        for (var i = _pending.Count - 1; i >= 0; i--)
        {
            var probe = _pending[i];
            if ((now - probe.CastUtc).TotalSeconds < ResolveDelaySeconds)
                continue;
            _pending.RemoveAt(i);

            uint hpNow = 0;
            var deadOrGone = true;
            var obj = _objectTable?.SearchById(probe.TargetId);
            if (obj is IBattleChara chara && !chara.IsDead)
            {
                deadOrGone = false;
                hpNow = chara.CurrentHp;
            }

            var verdict = ResolveProbe(probe.HpBefore, hpNow, deadOrGone);
            if (verdict == DeathImmunityVerdict.Unknown)
                continue;

            Record(probe, verdict);
        }

        if (_dirty && (now - _lastSaveUtc).TotalSeconds > 3)
            Save();

        if (_lastDirectUtc.Count > 64)
        {
            var stale = _lastDirectUtc.Where(kv => (now - kv.Value).TotalSeconds > 60)
                .Select(kv => kv.Key).ToList();
            foreach (var key in stale)
                _lastDirectUtc.Remove(key);
        }
    }

    private void Record(PendingProbe probe, DeathImmunityVerdict verdict)
    {
        lock (_entries)
        {
            if (!_entries.TryGetValue(probe.NameId, out var entry))
            {
                entry = new DeathLedgerEntry
                {
                    NameId = probe.NameId,
                    Name = probe.Name,
                    Zone = _zoneNameProvider?.Invoke() ?? "",
                    TerritoryId = _territoryIdProvider?.Invoke() ?? 0,
                };
                _entries[probe.NameId] = entry;
            }

            // Vulnerable always wins: an invulnerability phase can fake an Immune reading.
            if (entry.Verdict == DeathImmunityVerdict.Vulnerable && verdict == DeathImmunityVerdict.Immune)
            {
                entry.LastSeenUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                _dirty = true;
                return;
            }

            if (entry.Verdict == verdict) entry.Confirms++;
            else { entry.Verdict = verdict; entry.Confirms = 1; }

            entry.MaxHpSeen = Math.Max(entry.MaxHpSeen, probe.MaxHp);
            entry.LastSeenUnix = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _dirty = true;

            _log?.Information($"[BLU] Death ledger: {probe.Name} ({probe.NameId}) = {verdict} (×{entry.Confirms})");
        }
    }

    public void ClearAll()
    {
        lock (_entries) _entries.Clear();
        _dirty = true;
    }

    private void Load()
    {
        try
        {
            if (!File.Exists(_filePath)) return;
            var list = JsonSerializer.Deserialize<List<DeathLedgerEntry>>(File.ReadAllText(_filePath));
            if (list == null) return;
            lock (_entries)
                foreach (var e in list.Where(e => e.NameId != 0))
                    _entries[e.NameId] = e;
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[BLU] Death ledger load failed — starting empty");
        }
    }

    private void Save()
    {
        try
        {
            List<DeathLedgerEntry> snapshot;
            lock (_entries) snapshot = _entries.Values.ToList();
            File.WriteAllText(_filePath, JsonSerializer.Serialize(snapshot));
            _dirty = false;
            _lastSaveUtc = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[BLU] Death ledger save failed");
        }
    }
}

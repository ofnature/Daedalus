using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// How hard a beast is to capture, as the Gauge scan phrases it. Only tiers with a known scan
/// message are assigned. Persisted as numbers, so values are append-only.
/// </summary>
public enum BeastCaptureDifficulty : byte
{
    /// <summary>No known phrase matched; not the same as Impossible.</summary>
    Unknown = 0,

    /// <summary>"Befriending this beast should take no effort at all."</summary>
    Trivial = 1,

    /// <summary>"Befriending this beast should be easy."</summary>
    Easy = 2,

    // No scan message is known for Moderate, Hard or Extreme yet, so nothing maps to them.
    Moderate = 3,
    Hard = 4,
    Extreme = 5,

    /// <summary>
    /// "No pact can be forged with this target...": cannot be tamed at all. Never stored; the
    /// ledger drops these rows.
    /// </summary>
    Impossible = 6,

    /// <summary>
    /// "You are not yet strong enough to befriend this beast...": above the player's level. A rescan
    /// after levelling overwrites it with a real tier.
    /// </summary>
    LevelGated = 7,
}

/// <summary>One beast, as learned from Gauge scans. Keyed by name.</summary>
public sealed class BeastCaptureEntry
{
    public string Name { get; set; } = "";

    /// <summary>Read from the target object at scan time; the scan text has no level. 0 when unknown.</summary>
    public int Level { get; set; }

    public BeastCaptureDifficulty Difficulty { get; set; }

    /// <summary>Null when no known phrase has matched any scan.</summary>
    public bool? Capturable { get; set; }

    public ushort TerritoryId { get; set; }

    public string TerritoryName { get; set; } = "";

    /// <summary>The player's position when the scan fired, not the beast's spawn point.</summary>
    public float PlayerX { get; set; }

    public float PlayerY { get; set; }

    public float PlayerZ { get; set; }

    /// <summary>From the scan reply "You have already befriended this beast."; null when no scan has said.</summary>
    public bool? AlreadyCaptured { get; set; }

    public int Scans { get; set; }

    public string FirstSeenUtc { get; set; } = "";
    public string LastSeenUtc { get; set; } = "";

    /// <summary>The most recent raw scan text.</summary>
    public string RawText { get; set; } = "";

    /// <summary>
    /// Every distinct raw scan message, most recently seen last. An owned beast replies "already
    /// befriended", so a single string would lose the message that carried its difficulty.
    /// <see cref="BeastCaptureLedger.Reparse"/> re-derives every field from these.
    /// </summary>
    public List<string> RawSamples { get; set; } = [];
}

/// <summary>
/// The persisted beast-capture table, one row per beast name. Not debug-gated: collection is
/// <c>#if DEBUG</c>, but the shipped auto-capture rule reads this table, so in Release it is a
/// read-only lookup. Writes are debounced; I/O disables itself after a failure.
/// </summary>
public sealed class BeastCaptureLedger
{
    private const double SaveDebounceSeconds = 30.0;

    internal const int MaxRawSamples = 10;

    private readonly Dictionary<string, BeastCaptureEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly string? _filePath;
    private readonly string? _importPath;
    private readonly IPluginLog? _log;

    private bool _dirty;
    private bool _ioFaulted;

    // "No pact" names seen this session, in memory only, so the readout can say why a dropped row is skipped.
    private readonly HashSet<string> _noPactThisSession = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _lastSaveUtc = DateTime.MinValue;

    public BeastCaptureLedger(string? configDirectory, IPluginLog? log = null)
    {
        _log = log;
        _filePath = string.IsNullOrEmpty(configDirectory)
            ? null
            : Path.Combine(configDirectory, "beast-captures.json");
        _importPath = string.IsNullOrEmpty(configDirectory)
            ? null
            : Path.Combine(configDirectory, "beast-captures.import.json");
        Load();
        ApplyImport();
    }

    /// <summary>Ordered by name.</summary>
    public IReadOnlyList<BeastCaptureEntry> Entries =>
        _entries.Values.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ToList();

    public int Count => _entries.Count;

    public BeastCaptureEntry? Find(string? name) =>
        !string.IsNullOrWhiteSpace(name) && _entries.TryGetValue(name!, out var e) ? e : null;

    /// <summary>Needs a positive <see cref="BeastCaptureEntry.Capturable"/>; unscanned beasts are not capturable.</summary>
    public bool IsKnownCapturable(string? name)
    {
        var entry = Find(name);
        return entry is { Capturable: true }
            && entry.Difficulty is not (BeastCaptureDifficulty.Impossible or BeastCaptureDifficulty.LevelGated);
    }

    /// <summary>Capturable and not already in the Bestiary.</summary>
    public bool ShouldAutoCapture(string? name) =>
        IsKnownCapturable(name) && Find(name)?.AlreadyCaptured != true;

    /// <summary>
    /// Upserts by name; a scan that matched nothing never blanks an earlier level or tier.
    /// An <see cref="BeastCaptureDifficulty.Impossible"/> scan is not stored, removes any row under
    /// that name, and returns null.
    /// </summary>
    public BeastCaptureEntry? Record(
        string name,
        int level,
        BeastCaptureDifficulty difficulty,
        bool? capturable,
        ushort territoryId,
        string territoryName,
        Vector3 playerPosition,
        bool? alreadyCaptured,
        string rawText)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("A scan with no beast name cannot be keyed.", nameof(name));

        if (difficulty == BeastCaptureDifficulty.Impossible)
        {
            _noPactThisSession.Add(name);
            if (_entries.Remove(name))
                _dirty = true;
            return null;
        }

        var nowUtc = DateTime.UtcNow.ToString("O");

        if (!_entries.TryGetValue(name, out var entry))
        {
            entry = new BeastCaptureEntry { Name = name, FirstSeenUtc = nowUtc };
            _entries[name] = entry;
        }

        entry.Scans++;
        entry.LastSeenUtc = nowUtc;

        if (level > 0) entry.Level = level;
        Apply(entry, difficulty, capturable, alreadyCaptured);

        if (!string.IsNullOrEmpty(rawText))
        {
            entry.RawText = rawText;
            AddSample(entry, rawText);
        }

        entry.TerritoryId = territoryId;
        entry.TerritoryName = territoryName;
        entry.PlayerX = playerPosition.X;
        entry.PlayerY = playerPosition.Y;
        entry.PlayerZ = playerPosition.Z;

        _dirty = true;
        return entry;
    }

    /// <summary>
    /// Re-derives difficulty, capturability and capture state from the stored samples with the
    /// current phrase table. Samples replay oldest first so the newest wins; unrecognised samples
    /// are kept. Returns how many rows changed.
    /// </summary>
    public int Reparse(Func<string, (BeastCaptureDifficulty Tier, bool? Capturable, bool? AlreadyCaptured)?> derive)
    {
        var changed = 0;
        foreach (var entry in _entries.Values)
        {
            var before = (entry.Difficulty, entry.Capturable, entry.AlreadyCaptured);

            foreach (var sample in entry.RawSamples)
            {
                if (derive(sample) is { } d)
                    Apply(entry, d.Tier, d.Capturable, d.AlreadyCaptured);
            }

            if ((entry.Difficulty, entry.Capturable, entry.AlreadyCaptured) != before)
                changed++;
        }

        changed += DropImpossible();

        if (changed > 0)
            _dirty = true;
        return changed;
    }

    /// <summary>A scan this session said "no pact can be forged" for this name.</summary>
    public bool IsNoPact(string? name) => !string.IsNullOrWhiteSpace(name) && _noPactThisSession.Contains(name!);

    private int DropImpossible()
    {
        var gone = _entries.Values
            .Where(e => e.Difficulty == BeastCaptureDifficulty.Impossible)
            .Select(e => e.Name)
            .ToList();
        foreach (var name in gone)
        {
            _entries.Remove(name);
            _noPactThisSession.Add(name);
        }
        return gone.Count;
    }

    /// <summary>Later information wins; absent information never erases present information.</summary>
    private static void Apply(
        BeastCaptureEntry entry, BeastCaptureDifficulty difficulty, bool? capturable, bool? alreadyCaptured)
    {
        if (difficulty != BeastCaptureDifficulty.Unknown) entry.Difficulty = difficulty;
        if (capturable.HasValue) entry.Capturable = capturable;
        if (alreadyCaptured.HasValue) entry.AlreadyCaptured = alreadyCaptured;
    }

    /// <summary>Each distinct message once, moved to the end when seen again, so <see cref="Reparse"/> applies the newest last.</summary>
    private static void AddSample(BeastCaptureEntry entry, string rawText)
    {
        entry.RawSamples.RemoveAll(s => string.Equals(s, rawText, StringComparison.Ordinal));
        entry.RawSamples.Add(rawText);

        if (entry.RawSamples.Count > MaxRawSamples)
            entry.RawSamples.RemoveRange(0, entry.RawSamples.Count - MaxRawSamples);
    }

    /// <summary>Debounced save; call every frame.</summary>
    public void Tick()
    {
        if (!_dirty || _ioFaulted)
            return;

        if ((DateTime.UtcNow - _lastSaveUtc).TotalSeconds >= SaveDebounceSeconds)
            Save();
    }

    /// <summary>Markdown dump of everything collected.</summary>
    public string Export()
    {
        var rows = Entries;
        if (rows.Count == 0)
            return "No beast scans recorded yet.";

        var sb = new System.Text.StringBuilder();
        sb.AppendLine($"Beastmaster capture ledger — {rows.Count} beast(s)");
        sb.AppendLine();
        sb.AppendLine("| name | lv | difficulty | capturable | captured | territory | x,y,z (player) | scans |");
        sb.AppendLine("| --- | --- | --- | --- | --- | --- | --- | --- |");
        foreach (var e in rows)
        {
            var cap = e.Capturable is null ? "?" : e.Capturable.Value ? "yes" : "no";
            var got = e.AlreadyCaptured is null ? "?" : e.AlreadyCaptured.Value ? "yes" : "no";
            sb.AppendLine($"| {e.Name} | {(e.Level > 0 ? e.Level.ToString() : "?")} | {e.Difficulty} | {cap} | {got} "
                + $"| {e.TerritoryName} ({e.TerritoryId}) | {e.PlayerX:0.0},{e.PlayerY:0.0},{e.PlayerZ:0.0} | {e.Scans} |");
        }

        sb.AppendLine();
        sb.AppendLine("Raw scan text (verbatim, every distinct message — what a corrected parser re-reads):");
        foreach (var e in rows.Where(r => r.RawSamples.Count > 0))
        {
            sb.AppendLine();
            sb.AppendLine($"{e.Name}:");
            foreach (var s in e.RawSamples)
                sb.AppendLine($"  {s}");
        }

        return sb.ToString();
    }

    private void Load()
    {
        if (_filePath is null || !File.Exists(_filePath))
            return;

        try
        {
            var list = JsonSerializer.Deserialize<List<BeastCaptureEntry>>(File.ReadAllText(_filePath));
            if (list is null)
                return;

            foreach (var e in list.Where(e => !string.IsNullOrWhiteSpace(e.Name)))
            {
                // Rows written before RawSamples existed carry their only sample in RawText.
                e.RawSamples ??= [];
                if (e.RawSamples.Count == 0 && !string.IsNullOrEmpty(e.RawText))
                    e.RawSamples.Add(e.RawText);

                _entries[e.Name] = e;
            }

            // Older files can still hold "no pact" rows.
            if (DropImpossible() > 0)
                _dirty = true;
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[BeastCapture] load failed — starting empty");
        }
    }

    /// <summary>
    /// Merges levels from <c>beast-captures.import.json</c>, then renames it to
    /// <c>.import.applied-&lt;utc&gt;.json</c> so it applies once. A direct edit of the table would be
    /// overwritten by the next save. Only levels are taken, so a hand edit can never make auto-capture
    /// fire; names with no scanned row are skipped.
    /// </summary>
    private void ApplyImport()
    {
        if (_importPath is null || !File.Exists(_importPath))
            return;

        try
        {
            var list = JsonSerializer.Deserialize<List<BeastCaptureEntry>>(File.ReadAllText(_importPath)) ?? [];
            var applied = 0;
            foreach (var imported in list)
            {
                var entry = Find(imported.Name);
                if (entry is null)
                {
                    _log?.Information("[BeastCapture] import: no scanned row named {Name} - skipped", imported.Name);
                    continue;
                }

                if (imported.Level > 0 && imported.Level != entry.Level)
                {
                    entry.Level = imported.Level;
                    applied++;
                }
            }

            if (applied > 0)
                _dirty = true;

            File.Move(_importPath, Path.Combine(
                Path.GetDirectoryName(_importPath)!,
                $"beast-captures.import.applied-{DateTime.UtcNow:yyyyMMddHHmmss}.json"));
            _log?.Information("[BeastCapture] import applied: {Count} level(s) set", applied);
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[BeastCapture] import failed - left in place for the next load");
        }
    }

    /// <summary>Call directly on dispose.</summary>
    public void Save()
    {
        // An empty table is written only when something was removed.
        if (_filePath is null || _ioFaulted || (_entries.Count == 0 && !_dirty))
            return;

        try
        {
            File.WriteAllText(
                _filePath,
                JsonSerializer.Serialize(Entries, new JsonSerializerOptions { WriteIndented = true }));
            _dirty = false;
            _lastSaveUtc = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _ioFaulted = true;
            _log?.Warning(ex, "[BeastCapture] save failed — persistence disabled this session");
        }
    }
}

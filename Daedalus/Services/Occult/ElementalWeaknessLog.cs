using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;

namespace Daedalus.Services.Occult;

[Flags]
public enum OccultElement : byte
{
    None = 0,
    Fire = 1,
    Ice = 2,
    Lightning = 4,
    Wind = 8,
}

/// <summary>
/// A critical encounter has a boss, a FATE an elite. Ordered by significance for sorting.
/// </summary>
public enum OccultEnemyKind : byte
{
    Trash = 0,

    /// <summary>
    /// Recorded but never attackable: an untargetable encounter mechanic or a targetable friendly
    /// (the escorted Persistent Pot, the treasure bunny). Kept out of coverage counts.
    /// </summary>
    MechanicObject = 1,

    /// <summary>Big HP pool with no encounter attached.</summary>
    FieldNotorious = 2,

    FateElite = 3,

    CriticalEncounterBoss = 4,
}

public sealed class OccultWeaknessEntry
{
    public uint NameId { get; set; }
    public string Name { get; set; } = "";
    public ushort TerritoryId { get; set; }
    public OccultElement Elements { get; set; }

    /// <summary>Largest max HP observed.</summary>
    public uint MaxHp { get; set; }

    /// <summary>
    /// Seen while a critical encounter was active, bystanders included; see <see cref="BelongsToCriticalEncounter"/>.
    /// </summary>
    public bool SeenInCriticalEncounter { get; set; }

    /// <summary>
    /// Set by <see cref="ElementalWeaknessLog"/> from the zone's HP distribution.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool BelongsToCriticalEncounter { get; internal set; }

    public string CriticalEncounter { get; set; } = "";

    /// <summary>
    /// The game stamps the FATE id on the object, so no heuristic is needed.
    /// </summary>
    public bool SeenInFate { get; set; }

    public string Fate { get; set; } = "";

    public string LastSeenUtc { get; set; } = "";

    /// <summary>
    /// Scan ticks seen on; gates the verdict on <see cref="EverTargetable"/>.
    /// </summary>
    public int Sightings { get; set; }

    /// <summary>
    /// Sticky once true: real bosses spend parts of a fight untargetable.
    /// </summary>
    public bool EverTargetable { get; set; }

    /// <summary>
    /// Sticky once true. Diagnostic only, do not classify on it: the probe is range-limited while the
    /// scan covers the whole object table, so it is false for almost every real enemy.
    /// </summary>
    public bool EverAttackable { get; set; }

    /// <summary>
    /// Set by <see cref="ElementalWeaknessLog"/> from the zone's HP distribution.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public OccultEnemyKind Kind { get; internal set; }
}

/// <summary>
/// Learns Occult Crescent enemy weaknesses from the statuses the game applies when one is revealed:
/// 5322 Fire, 5323 Ice, 5324 Lightning, 5325 Wind. Persists to <c>occult-weaknesses.json</c> in the
/// plugin config directory. Records only what the game showed.
/// </summary>
public sealed class ElementalWeaknessLog
{
    private const double ScanIntervalSeconds = 2.0;
    private const double SaveDebounceSeconds = 30.0;

    /// <summary>
    /// Absolute boss HP line, used only until a zone has enough samples for the relative rule.
    /// </summary>
    public const uint BossHpThresholdFallback = 10_000_000;

    /// <summary>
    /// A boss has at least this multiple of the zone's median max HP.
    /// </summary>
    public const uint BossHpMultipleOfZoneMedian = 10;

    public const int MinZoneSamplesForRelative = 5;

    /// <summary>
    /// Multiple of the zone median that separates encounter adds from field mobs standing nearby
    /// (adds run 4-7M, field mobs near the median).
    /// </summary>
    public const uint CriticalEncounterHpMultiple = 3;

    public static bool IsCriticalEncounterParticipant(
        bool seenInCe, uint maxHp, uint zoneMedianHp, int zoneSamples)
    {
        if (!seenInCe)
            return false;
        if (zoneSamples < MinZoneSamplesForRelative || zoneMedianHp == 0)
            return true; // too few samples to judge
        return maxHp >= zoneMedianHp * CriticalEncounterHpMultiple;
    }

    /// <summary>
    /// A new max HP at or below this fraction of the stored one means the encounter was rescaled by a
    /// patch, so it replaces the stored value.
    /// </summary>
    public const float RescaleDetectionFraction = 0.5f;

    /// <summary>
    /// Lower readings are transient spawn-time values; nothing in a level-100 zone has this little max HP.
    /// </summary>
    public const uint MinCredibleMaxHp = 1_000;

    /// <summary>
    /// Sightings that must agree before a collapsed max HP is accepted as a rescale.
    /// </summary>
    public const int RescaleConfirmations = 2;

    public static bool IsCredibleMaxHp(uint observed) => observed >= MinCredibleMaxHp;

    /// <summary>
    /// Scan ticks before "never targetable" counts as evidence; under a minute at the 2s interval.
    /// </summary>
    public const int MinSightingsForTargetabilityVerdict = 20;

    /// <summary>
    /// Seen often, never targetable, no weakness revealed. Decided on evidence, not names, because real adds
    /// share the same HP band. The Forbidden Folios Pages read targetable, so they are in
    /// <see cref="InvulnerableNameIds"/> instead.
    /// </summary>
    public static bool IsMechanicObject(OccultWeaknessEntry entry) =>
        !entry.EverTargetable
        && entry.Elements == OccultElement.None
        && entry.Sightings >= MinSightingsForTargetabilityVerdict
        && WasTargetabilityActuallyRecorded(entry);

    /// <summary>
    /// When <see cref="OccultWeaknessEntry.EverTargetable"/> began being recorded.
    /// </summary>
    public static readonly DateTime TargetabilityTrackedSinceUtc = new(2026, 8, 10, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>
    /// A row last seen before the flag existed reads false because nothing wrote it, so its targetability is unknown.
    /// </summary>
    public static bool WasTargetabilityActuallyRecorded(OccultWeaknessEntry entry)
        => DateTime.TryParse(
               entry.LastSeenUtc,
               System.Globalization.CultureInfo.InvariantCulture,
               System.Globalization.DateTimeStyles.RoundtripKind,
               out var seen)
           && seen.ToUniversalTime() >= TargetabilityTrackedSinceUtc;

    /// <summary>
    /// Untargetable mechanics only. Friendlies are targetable and not detected, so they go in
    /// <see cref="NonCombatNameIds"/> by hand.
    /// </summary>
    public static bool IsNotAnEnemy(OccultWeaknessEntry entry) => IsMechanicObject(entry);

    /// <summary>
    /// Hostile in the object table but never an enemy. They skew the zone median every classification
    /// here is relative to.
    /// </summary>
    public static readonly IReadOnlySet<uint> NonCombatNameIds = new HashSet<uint>
    {
        541,    // Striking Dummy, both Horns
        7248,   // Happy Bunny, treasure-hunt bunny, both Horns
        7958,   // Hidden Trap, coffer trap, North Horn
        13967,  // Trap, coffer trap, South Horn
        13742,  // Persistent Pot, escorted in the pot FATEs; 14770 and 14773 are probably the same object
    };

    /// <summary>
    /// Targetable, flagged attackable and immune to damage, so Libra lands nothing. Neither
    /// <see cref="IsMechanicObject"/> nor <see cref="OccultWeaknessEntry.EverAttackable"/> catches them.
    /// </summary>
    public static readonly IReadOnlySet<uint> InvulnerableNameIds = new HashSet<uint>
    {
        // Forbidden Folios (North Horn) books, all sharing one 74,755,100 HP pool.
        14521,  // Page 16
        14522,  // Page 8
        14528,  // Page 512
        3915,   // Page 64
    };

    /// <summary>
    /// Applied when loading both the seed and the character's file, which the log rewrites wholesale.
    /// A row with a learned element is always kept.
    /// </summary>
    public static bool IsWorthKeeping(OccultWeaknessEntry entry)
    {
        if (entry.NameId == 0)
            return false;
        if (NonCombatNameIds.Contains(entry.NameId))
            return false;

        if (entry.Elements != OccultElement.None)
            return true;

        if (InvulnerableNameIds.Contains(entry.NameId))
            return false;

        // Dropped rather than hidden; a later targetable sighting re-adds the row.
        if (IsNotAnEnemy(entry))
            return false;

        if (string.IsNullOrWhiteSpace(entry.Name))
            return false;

        // Stored rows only: new entries are built in Record, not loaded.
        return IsCredibleMaxHp(entry.MaxHp);
    }

    /// <summary>
    /// A credible reading that collapsed against the stored value.
    /// </summary>
    public static bool LooksLikeRescale(uint stored, uint observed) =>
        stored > 0 && IsCredibleMaxHp(observed) && observed <= stored * RescaleDetectionFraction;

    private readonly IObjectTable _objectTable;
    private readonly Dalamud.Plugin.Services.IFateTable? _fateTable;
    private readonly IClientState _clientState;
    private readonly IPluginLog _log;
    private readonly Debug.DebugLogService? _debugLog;
    private readonly string? _filePath;

    /// <summary>
    /// Keyed by zone and NameId: the same NameId has different stats in each Horn.
    /// </summary>
    private readonly Dictionary<ulong, OccultWeaknessEntry> _entries = new();

    private static ulong Key(ushort territoryId, uint nameId) => ((ulong)territoryId << 32) | nameId;

    /// <summary>Unconfirmed rescales: key to (observed value, agreeing sightings).</summary>
    private readonly Dictionary<ulong, (uint Value, int Count)> _pendingRescale = new();
    private DateTime _lastScanUtc = DateTime.MinValue;
    private DateTime _lastSaveUtc = DateTime.MinValue;
    private bool _dirty;
    private bool _ioFaulted;

    public ElementalWeaknessLog(
        IObjectTable objectTable,
        IClientState clientState,
        IPluginLog log,
        string? configDirectory,
        Debug.DebugLogService? debugLog = null,
        Dalamud.Plugin.Services.IFateTable? fateTable = null)
    {
        _objectTable = objectTable;
        _fateTable = fateTable;
        _clientState = clientState;
        _log = log;
        _debugLog = debugLog;
        _filePath = string.IsNullOrEmpty(configDirectory)
            ? null
            : Path.Combine(configDirectory, "occult-weaknesses.json");
        LoadSeed();
        Load();     // the character's own observations win over the seed

    }

    /// <summary>
    /// Above the big-HP line (zone median times <see cref="BossHpMultipleOfZoneMedian"/>, or
    /// <see cref="BossHpThresholdFallback"/> with too few samples) the encounter decides between boss and elite.
    /// </summary>
    /// <param name="isEncounterTopMember">The largest thing recorded in its named encounter.</param>
    public static OccultEnemyKind Classify(
        uint maxHp, bool seenInCriticalEncounter, uint zoneMedianHp, int zoneSamples,
        bool seenInFate = false, bool isMechanicObject = false, bool isEncounterTopMember = false)
    {
        // First: a mechanic object can carry an encounter-sized HP pool.
        if (isMechanicObject)
            return OccultEnemyKind.MechanicObject;

        // An encounter's target is its boss or elite whatever its HP (some elites have less HP than trash).
        // Promote only: other members still go by the HP line.
        if (isEncounterTopMember && (seenInCriticalEncounter || seenInFate))
        {
            return seenInCriticalEncounter
                ? OccultEnemyKind.CriticalEncounterBoss
                : OccultEnemyKind.FateElite;
        }

        var line = zoneSamples >= MinZoneSamplesForRelative && zoneMedianHp > 0
            ? zoneMedianHp * BossHpMultipleOfZoneMedian
            : BossHpThresholdFallback;

        if (maxHp < line)
            return OccultEnemyKind.Trash;
        if (seenInCriticalEncounter)
            return OccultEnemyKind.CriticalEncounterBoss;
        return seenInFate ? OccultEnemyKind.FateElite : OccultEnemyKind.FieldNotorious;
    }

    /// <summary>0 when nothing is recorded there.</summary>
    public uint ZoneMedianHp(ushort territoryId)
    {
        var hps = _entries.Values.Where(e => e.TerritoryId == territoryId && e.MaxHp > 0)
            .Select(e => e.MaxHp).OrderBy(h => h).ToList();
        return hps.Count == 0 ? 0u : hps[hps.Count / 2];
    }

    /// <summary>Bosses first.</summary>
    public IReadOnlyList<OccultWeaknessEntry> Entries
    {
        get
        {
            var all = _entries.Values.ToList();

            // The biggest enemy per named encounter is its boss or elite; mechanic objects do not count.
            var encounterTop = new Dictionary<string, uint>();
            foreach (var e in all)
            {
                var key = EncounterKey(e);
                if (key is null || IsNotAnEnemy(e))
                    continue;
                if (!encounterTop.TryGetValue(key, out var best) || e.MaxHp > best)
                    encounterTop[key] = e.MaxHp;
            }

            foreach (var e in all)
            {
                var median = ZoneMedianHp(e.TerritoryId);
                var samples = _entries.Values.Count(x => x.TerritoryId == e.TerritoryId && x.MaxHp > 0);
                var key = EncounterKey(e);
                var isTop = key is not null
                    && encounterTop.TryGetValue(key, out var top)
                    && e.MaxHp == top
                    && !IsNotAnEnemy(e);

                e.Kind = Classify(e.MaxHp, e.SeenInCriticalEncounter, median, samples,
                    e.SeenInFate, IsNotAnEnemy(e), isTop);
                e.BelongsToCriticalEncounter =
                    IsCriticalEncounterParticipant(e.SeenInCriticalEncounter, e.MaxHp, median, samples);
            }

            return all.OrderByDescending(e => e.Kind).ThenByDescending(e => e.MaxHp).ToList();
        }
    }

    /// <summary>
    /// CE before FATE; null for field enemies.
    /// </summary>
    private static string? EncounterKey(OccultWeaknessEntry e)
    {
        if (e.SeenInCriticalEncounter && !string.IsNullOrWhiteSpace(e.CriticalEncounter))
            return $"c{e.TerritoryId}|{e.CriticalEncounter}";
        if (e.SeenInFate && !string.IsNullOrWhiteSpace(e.Fate))
            return $"f{e.TerritoryId}|{e.Fate}";
        return null;
    }

    public string? FilePath => _filePath;

    public bool IsWeakTo(uint nameId, OccultElement element) =>
        _entries.TryGetValue(Key((ushort)_clientState.TerritoryType, nameId), out var e)
        && (e.Elements & element) != 0;

    /// <summary>
    /// Null means unknown, not "no weakness".
    /// </summary>
    public OccultElement? KnownWeakness(uint nameId) => KnownWeakness(nameId, null);

    /// <summary>
    /// Falls back to rows with the same NameId or name: the game gives one creature several NameIds
    /// (Crescent Void Viper is 13896 and 13907), and the weakness belongs to the creature.
    /// </summary>
    public OccultElement? KnownWeakness(uint nameId, string? name)
    {
        var territory = (ushort)_clientState.TerritoryType;

        if (_entries.TryGetValue(Key(territory, nameId), out var exact) && exact.Elements != OccultElement.None)
            return exact.Elements;

        return ResolveFallback(_entries.Values, territory, nameId, name);
    }

    /// <summary>
    /// Same NameId in either Horn first, then the same name in this zone.
    /// </summary>
    internal static OccultElement? ResolveFallback(
        IEnumerable<OccultWeaknessEntry> entries, ushort territory, uint nameId, string? name)
    {
        foreach (var e in entries)
        {
            if (e.NameId == nameId && e.Elements != OccultElement.None)
                return e.Elements;
        }

        if (string.IsNullOrWhiteSpace(name))
            return null;

        foreach (var e in entries)
        {
            if (e.TerritoryId == territory
                && e.Elements != OccultElement.None
                && string.Equals(e.Name, name, StringComparison.Ordinal))
            {
                return e.Elements;
            }
        }

        return null;
    }

    /// <summary>Framework tick; scans every 2s.</summary>
    public void Update()
    {
        try
        {
            var territory = (ushort)_clientState.TerritoryType;
            if (!PhantomJobData.OccultTerritoryIds.Contains(territory))
                return;

            var now = DateTime.UtcNow;
            if ((now - _lastScanUtc).TotalSeconds < ScanIntervalSeconds)
                return;
            _lastScanUtc = now;
            var (ceActive, ceName) = ReadCriticalEncounter();

            // Every enemy is recorded, not only revealed ones, so the zone median is not biased.
            foreach (var obj in _objectTable)
            {
                if (obj.ObjectKind != ObjectKind.BattleNpc || obj is not IBattleNpc npc)
                    continue;
                if (npc.BattleNpcKind == BattleNpcSubKind.Pet)
                    continue;
                if (npc.MaxHp == 0)
                    continue;
                var (inFate, fateName) = ReadFate(npc);
                Record(npc, ReadRevealedElements(npc), territory, now, ceActive, ceName, inFate, fateName);
            }

            if (_dirty && (now - _lastSaveUtc).TotalSeconds >= SaveDebounceSeconds)
                Save();
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "[OccultWeakness] scan failed");
        }
    }

    /// <summary>
    /// Occult CEs are dynamic events; the container reports the active one.
    /// </summary>
    private unsafe (bool Active, string Name) ReadCriticalEncounter()
    {
        try
        {
            var container = FFXIVClientStructs.FFXIV.Client.Game.InstanceContent.DynamicEventContainer.GetInstance();
            if (container == null || container->CurrentEventIndex < 0)
                return (false, string.Empty);

            var ev = container->GetCurrentEvent();
            var name = ev == null ? string.Empty : ev->Name.ToString();
            return (true, name);
        }
        catch
        {
            return (false, string.Empty);
        }
    }

    private static OccultElement ReadRevealedElements(IBattleNpc npc)
    {
        if (npc.StatusList == null)
            return OccultElement.None;

        var found = OccultElement.None;
        foreach (var status in npc.StatusList)
        {
            found |= status.StatusId switch
            {
                5322 => OccultElement.Fire,
                5323 => OccultElement.Ice,
                5324 => OccultElement.Lightning,
                5325 => OccultElement.Wind,
                _ => OccultElement.None,
            };
        }

        return found;
    }

    /// <summary>
    /// FateId 0 is no FATE. An id with no fate table row still counts, unnamed.
    /// </summary>
    private unsafe (bool InFate, string Name) ReadFate(IBattleNpc npc)
    {
        try
        {
            var obj = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)npc.Address;
            if (obj == null || obj->FateId == 0)
                return (false, string.Empty);

            var id = obj->FateId;
            if (_fateTable != null)
            {
                foreach (var fate in _fateTable)
                {
                    if (fate.FateId == id)
                        return (true, fate.Name.TextValue ?? string.Empty);
                }
            }

            return (true, string.Empty);
        }
        catch
        {
            return (false, string.Empty);
        }
    }

    private void Record(IBattleNpc npc, OccultElement element, ushort territory, DateTime now, bool ceActive, string ceName, bool inFate, string fateName)
    {
        var nameId = npc.NameId;
        if (nameId == 0)
            return;
        if (NonCombatNameIds.Contains(nameId))
            return;

        var key = Key(territory, nameId);
        if (!_entries.TryGetValue(key, out var entry))
        {
            entry = new OccultWeaknessEntry
            {
                NameId = nameId,
                Name = npc.Name?.TextValue ?? $"#{nameId}",
                TerritoryId = territory,
            };
            _entries[key] = entry;
        }

        var isNew = (entry.Elements & element) != element;
        entry.Elements |= element;

        entry.Sightings++;
        if (npc.IsTargetable)
            entry.EverTargetable = true;
        if (!entry.EverAttackable && Daedalus.Services.Targeting.EnemyAttackability.IsPlayerAttackable(npc))
            entry.EverAttackable = true;

        // Keep the largest max HP, except a confirmed collapse, which is a patch rescale.
        if (!IsCredibleMaxHp(npc.MaxHp))
        {
            // Transient reading: ignore.
        }
        else if (npc.MaxHp > entry.MaxHp)
        {
            entry.MaxHp = npc.MaxHp;
            _pendingRescale.Remove(key);
        }
        else if (LooksLikeRescale(entry.MaxHp, npc.MaxHp))
        {
            // Only a value seen again on a later sighting replaces the stored one.
            var agreeing = _pendingRescale.TryGetValue(key, out var pending) && pending.Value == npc.MaxHp
                ? pending.Count + 1
                : 1;

            if (agreeing >= RescaleConfirmations)
            {
                _debugLog?.Log(Debug.DebugLogCategory.General, Debug.DebugLogSeverity.Info,
                    $"occult rescale confirmed: {entry.Name} max HP {entry.MaxHp:N0} -> {npc.MaxHp:N0}");
                entry.MaxHp = npc.MaxHp;
                _pendingRescale.Remove(key);
            }
            else
            {
                _pendingRescale[key] = (npc.MaxHp, agreeing);
            }
        }
        else
        {
            _pendingRescale.Remove(key);
        }
        if (inFate)
        {
            entry.SeenInFate = true;
            if (!string.IsNullOrEmpty(fateName))
                entry.Fate = fateName;
        }
        if (ceActive)
        {
            entry.SeenInCriticalEncounter = true;
            if (!string.IsNullOrEmpty(ceName))
                entry.CriticalEncounter = ceName;
        }
        entry.LastSeenUtc = now.ToString("O");
        _dirty = true;

        if (isNew)
        {
            _debugLog?.Log(Debug.DebugLogCategory.General, Debug.DebugLogSeverity.Info,
                $"occult weakness learned: {entry.Name} — {entry.Elements} " +
                $"({entry.MaxHp:N0} HP, territory {territory})");
        }
    }

    /// <summary>
    /// The embedded <c>Data/OccultWeaknessSeed.json</c>, loaded first so the character's own rows replace it.
    /// </summary>
    private void LoadSeed()
    {
        try
        {
            var asm = typeof(ElementalWeaknessLog).Assembly;
            var resource = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("OccultWeaknessSeed.json", StringComparison.Ordinal));
            if (resource is null)
                return;

            using var stream = asm.GetManifestResourceStream(resource);
            if (stream is null)
                return;
            using var reader = new StreamReader(stream);
            var list = JsonSerializer.Deserialize<List<OccultWeaknessEntry>>(reader.ReadToEnd());
            if (list is null)
                return;

            var kept = 0;
            foreach (var e in list)
            {
                if (!IsWorthKeeping(e))
                    continue;
                _entries[Key(e.TerritoryId, e.NameId)] = e;
                kept++;
            }

            _log.Information("[OccultWeakness] seeded {0} enemies from the shipped table", kept);
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "[OccultWeakness] shipped seed unreadable — starting from the local file only");
        }
    }

    private void Load()
    {
        if (_filePath is null || !File.Exists(_filePath))
            return;
        try
        {
            var json = File.ReadAllText(_filePath);
            var list = JsonSerializer.Deserialize<List<OccultWeaknessEntry>>(json);
            if (list is null)
                return;

            // Save() rewrites the file from _entries, so rows dropped here leave the disk too.
            var dropped = 0;
            foreach (var e in list)
            {
                if (!IsWorthKeeping(e))
                {
                    dropped++;
                    continue;
                }

                _entries[Key(e.TerritoryId, e.NameId)] = e;
            }

            if (dropped > 0)
                _log.Information("[OccultWeakness] dropped {0} non-enemy/unusable row(s) from the local table", dropped);
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "[OccultWeakness] load failed — starting empty");
        }
    }

    /// <summary>Debounced during play; call directly on dispose.</summary>
    public void Save()
    {
        if (_filePath is null || _ioFaulted || _entries.Count == 0)
            return;
        try
        {
            var json = JsonSerializer.Serialize(
                _entries.Values.OrderBy(e => e.Name).ToList(),
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_filePath, json);
            _dirty = false;
            _lastSaveUtc = DateTime.UtcNow;
        }
        catch (Exception ex)
        {
            _ioFaulted = true;
            _log.Warning(ex, "[OccultWeakness] save failed — persistence disabled this session");
        }
    }
}

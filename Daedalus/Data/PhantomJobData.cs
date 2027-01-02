using System;
using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>
/// Occult Crescent phantom job. The active job and its level come from a permanent player status
/// whose stack count is the level (255 means no level). Only one is active at a time.
/// </summary>
public enum PhantomJob : byte
{
    None = 0,
    Freelancer,
    Knight,
    Berserker,
    Monk,
    Ranger,
    Samurai,
    Bard,
    Geomancer,
    TimeMage,
    Cannoneer,
    Chemist,
    Oracle,
    Thief,
    MysticKnight,
    Gladiator,
    Dancer,

    // North Horn jobs, status ids 5328-5335.
    PhantomNinja,
    PhantomWhiteMage,
    PhantomBlackMage,
    PhantomDragoon,
    PhantomSummoner,
    PhantomBlueMage,
    PhantomRedMage,
    Necromancer,
}

/// <summary>
/// Status ids from RSR's StatusID enum; item ids from RSR's PhantomRotation.
/// </summary>
public static class PhantomJobData
{
    public const ushort SouthHornTerritoryId = 1252;

    public const ushort NorthHornTerritoryId = 1346;

    public static readonly IReadOnlySet<ushort> OccultTerritoryIds = new HashSet<ushort>
    {
        SouthHornTerritoryId,
        NorthHornTerritoryId,
    };

    /// <summary>Stack count sentinel meaning "status present but no phantom level".</summary>
    public const byte NoLevelStacks = byte.MaxValue;

    /// <summary>
    /// Per-job level statuses; the stack count is the phantom level.
    /// </summary>
    public static readonly IReadOnlyList<KeyValuePair<PhantomJob, uint>> LevelStatuses =
    [
        new(PhantomJob.Freelancer,   4242u),
        new(PhantomJob.Knight,       4358u),
        new(PhantomJob.Berserker,    4359u),
        new(PhantomJob.Monk,         4360u),
        new(PhantomJob.Ranger,       4361u),
        new(PhantomJob.Samurai,      4362u),
        new(PhantomJob.Bard,         4363u),
        new(PhantomJob.Geomancer,    4364u),
        new(PhantomJob.TimeMage,     4365u),
        new(PhantomJob.Cannoneer,    4366u),
        new(PhantomJob.Chemist,      4367u),
        new(PhantomJob.Oracle,       4368u),
        new(PhantomJob.Thief,        4369u),
        new(PhantomJob.MysticKnight, 4803u),
        new(PhantomJob.Gladiator,    4804u),
        new(PhantomJob.Dancer,       4805u),
        new(PhantomJob.PhantomNinja,     5328u),
        new(PhantomJob.PhantomWhiteMage, 5329u),
        new(PhantomJob.PhantomBlackMage, 5330u),
        new(PhantomJob.PhantomDragoon,   5331u),
        new(PhantomJob.PhantomSummoner,  5332u),
        new(PhantomJob.PhantomBlueMage,  5333u),
        new(PhantomJob.PhantomRedMage,   5334u),
        new(PhantomJob.Necromancer,      5335u),
    ];

    // Zone currencies are items: read balances from the inventory. OccultCrescentState's Silver
    // field does not match the real balance.
    public const uint SilverPieceItemId = 45043; // Enlightenment Silver Piece (South Horn)
    public const uint GoldPieceItemId = 45044;   // Enlightenment Gold Piece (South Horn)
    public const uint SilverObolItemId = 51975;  // Enlightenment Silver Obol (North Horn)
    public const uint GoldObolItemId = 51976;    // Enlightenment Gold Obol (North Horn)

    /// <summary>Currency item pair for a territory; anything other than North Horn gets the South Horn pair.</summary>
    public static (uint Silver, uint Gold) CurrencyItemIds(ushort territoryId) =>
        territoryId == NorthHornTerritoryId
            ? (SilverObolItemId, GoldObolItemId)
            : (SilverPieceItemId, GoldPieceItemId);

    // Occult Ether consumes an Occult Potion (there is no ether item). Zeninage consumes an Occult Coffer.
    public const uint ZeninageCofferItemId = 47740;
    public const uint OccultPotionItemId = 47741;
    public const uint OccultElixirItemId = 47743;

    public static readonly IReadOnlyList<uint> ConsumableItemIds =
    [
        OccultPotionItemId,
        OccultElixirItemId,
        ZeninageCofferItemId,
    ];

    /// <summary>
    /// Critical encounters that drop a job's Soul Shard or Soul Stone, matched case-insensitively
    /// against the live DynamicEvent name.
    /// </summary>
    public static readonly IReadOnlyList<(string EncounterName, PhantomJob Job)> ShardCriticalEncounters =
    [
        ("On the Hunt", PhantomJob.Oracle),
        ("The Black Regiment", PhantomJob.Ranger),
        ("The Unbridled", PhantomJob.Berserker),
        ("Dark Artistry", PhantomJob.Necromancer),
        ("Appalling Behavior", PhantomJob.PhantomBlueMage),
    ];

    /// <summary>
    /// Running critical encounters that drop a shard for a job still locked. A job missing from
    /// <paramref name="jobLevels"/> counts as locked.
    /// </summary>
    public static IReadOnlyList<(string EncounterName, PhantomJob Job)> UnclaimedShardEncounters(
        IEnumerable<string> activeEncounterNames,
        IReadOnlyDictionary<PhantomJob, byte> jobLevels)
    {
        var result = new List<(string, PhantomJob)>();
        if (activeEncounterNames is null)
            return result;

        foreach (var name in activeEncounterNames)
        {
            if (TryMatchUnclaimedShard(name, jobLevels, out var encounterName, out var job))
                result.Add((encounterName, job));
        }

        return result;
    }

    /// <summary>As <see cref="UnclaimedShardEncounters"/>, keeping each encounter's live stage.</summary>
    /// <remarks>
    /// Not an overload: the two differ only in element type, so an empty collection literal at a
    /// call site would be ambiguous.
    /// </remarks>
    public static IReadOnlyList<(Daedalus.Services.Occult.CriticalEncounterState Encounter, PhantomJob Job)>
        UnclaimedShardEncountersWithStage(
            IEnumerable<Daedalus.Services.Occult.CriticalEncounterState> activeEncounters,
            IReadOnlyDictionary<PhantomJob, byte> jobLevels)
    {
        var result = new List<(Daedalus.Services.Occult.CriticalEncounterState, PhantomJob)>();
        if (activeEncounters is null)
            return result;

        foreach (var encounter in activeEncounters)
        {
            if (TryMatchUnclaimedShard(encounter.Name, jobLevels, out _, out var job))
                result.Add((encounter, job));
        }

        return result;
    }

    private static bool TryMatchUnclaimedShard(
        string? name,
        IReadOnlyDictionary<PhantomJob, byte> jobLevels,
        out string encounterName,
        out PhantomJob job)
    {
        encounterName = string.Empty;
        job = PhantomJob.None;

        if (string.IsNullOrWhiteSpace(name))
            return false;

        foreach (var (candidateName, candidateJob) in ShardCriticalEncounters)
        {
            if (!name.Contains(candidateName, StringComparison.OrdinalIgnoreCase))
                continue;
            if (jobLevels is not null && jobLevels.TryGetValue(candidateJob, out var level) && level > 0)
                continue;

            encounterName = candidateName;
            job = candidateJob;
            return true;
        }

        return false;
    }

    /// <summary>Row tag for the parser, such as "Oracle 4", or empty for none.</summary>
    public static string PhantomTag((PhantomJob Job, byte Level) active)
        => active.Job == PhantomJob.None ? "" : $"{GetJobDisplayName(active.Job)} {active.Level}";

    /// <summary>Active phantom job and level from (statusId, stacks) pairs; stacks of 0 or 255 are skipped.</summary>
    public static (PhantomJob Job, byte Level) ResolveActiveJob(
        IEnumerable<(uint StatusId, byte Stacks)> playerStatuses)
    {
        foreach (var (statusId, stacks) in playerStatuses)
        {
            if (stacks == 0 || stacks == NoLevelStacks)
                continue;

            foreach (var entry in LevelStatuses)
            {
                if (entry.Value == statusId)
                    return (entry.Key, stacks);
            }
        }

        return (PhantomJob.None, 0);
    }

    /// <summary>
    /// MKDSupportJob row index, which indexes OccultCrescentState's per-job exp and level arrays.
    /// Enum order matches the sheet rows.
    /// </summary>
    public static int GetSupportJobRowIndex(PhantomJob job) => (int)job - 1;

    public static string GetUnlockHint(PhantomJob job) => job switch
    {
        PhantomJob.Freelancer => "Default — always available",
        PhantomJob.Knight or PhantomJob.Monk or PhantomJob.Bard =>
            "Quest: New Job, Old Tricks (South Horn)",
        PhantomJob.TimeMage or PhantomJob.Cannoneer or PhantomJob.Chemist
            or PhantomJob.MysticKnight or PhantomJob.Dancer =>
            "Soul Shard — Expedition Antiquarian (X:38.1 Y:7.0), 1,000 E. Silver Pieces",
        PhantomJob.Samurai or PhantomJob.Geomancer or PhantomJob.Thief
            or PhantomJob.Gladiator =>
            "Soul Shard — Expedition Antiquarian (X:38.1 Y:7.0), 1,600 E. Gold Pieces",
        PhantomJob.Oracle => "Soul Shard drop — Critical Encounter: On the Hunt",
        PhantomJob.Ranger => "Soul Shard drop — Critical Encounter: The Black Regiment",
        PhantomJob.Berserker => "Soul Shard drop — Critical Encounter: The Unbridled",
        PhantomJob.Necromancer => "Soul Stone drop — Critical Encounter: Dark Artistry (North Horn)",
        PhantomJob.PhantomNinja or PhantomJob.PhantomWhiteMage or PhantomJob.PhantomBlackMage
            or PhantomJob.PhantomRedMage =>
            "Soul Shard — North Horn Currency Exchange, 1,000 E. Silver Obols",
        PhantomJob.PhantomDragoon or PhantomJob.PhantomSummoner =>
            "Soul Shard — North Horn Currency Exchange, 1,600 E. Gold Obols",
        PhantomJob.PhantomBlueMage => "Soul Shard drop — Appalling Behavior (North Horn); actions are learned from enemies, not levels",
        _ => string.Empty,
    };

    public enum UnlockKind : byte
    {
        Default,
        Quest,
        SilverShard,
        GoldShard,
        CriticalEncounter,
    }

    public const int SilverShardPrice = 1000;
    public const int GoldShardPrice = 1600;

    /// <summary>
    /// North Horn jobs. Their shards are sold for Obols at the North Horn exchange, see
    /// <see cref="IsSoldIn"/>.
    /// </summary>
    public static readonly IReadOnlySet<PhantomJob> NorthHornJobs = new HashSet<PhantomJob>
    {
        PhantomJob.PhantomNinja, PhantomJob.PhantomWhiteMage, PhantomJob.PhantomBlackMage,
        PhantomJob.PhantomDragoon, PhantomJob.PhantomSummoner, PhantomJob.PhantomBlueMage,
        PhantomJob.PhantomRedMage, PhantomJob.Necromancer,
    };

    public static bool IsSoldIn(PhantomJob job, ushort territoryId) =>
        territoryId == NorthHornTerritoryId ? NorthHornJobs.Contains(job) : !NorthHornJobs.Contains(job);

    /// <summary>Roster membership, not where the shard is sold.</summary>
    public static bool IsNorthHornJob(PhantomJob job) => NorthHornJobs.Contains(job);

    /// <summary>Display name; strips the "Phantom" prefix of the North Horn enum members.</summary>
    public static string GetJobDisplayName(PhantomJob job)
    {
        var name = job switch
        {
            PhantomJob.TimeMage => "Time Mage",
            PhantomJob.MysticKnight => "Mystic Knight",
            PhantomJob.PhantomWhiteMage => "White Mage",
            PhantomJob.PhantomBlackMage => "Black Mage",
            PhantomJob.PhantomBlueMage => "Blue Mage",
            PhantomJob.PhantomRedMage => "Red Mage",
            _ => job.ToString(),
        };

        return name.StartsWith("Phantom", System.StringComparison.Ordinal) ? name["Phantom".Length..] : name;
    }

    public static string GetZoneName(ushort territoryId) => territoryId switch
    {
        SouthHornTerritoryId => "South Horn",
        NorthHornTerritoryId => "North Horn",
        _ => "Occult Crescent",
    };

    /// <summary>Unlock source; Price is 0 for jobs that cannot be bought.</summary>
    public static (UnlockKind Kind, int Price) GetUnlockCost(PhantomJob job) => job switch
    {
        PhantomJob.Freelancer => (UnlockKind.Default, 0),
        PhantomJob.Knight or PhantomJob.Monk or PhantomJob.Bard => (UnlockKind.Quest, 0),
        PhantomJob.TimeMage or PhantomJob.Cannoneer or PhantomJob.Chemist
            or PhantomJob.MysticKnight or PhantomJob.Dancer => (UnlockKind.SilverShard, SilverShardPrice),
        PhantomJob.Samurai or PhantomJob.Geomancer or PhantomJob.Thief
            or PhantomJob.Gladiator => (UnlockKind.GoldShard, GoldShardPrice),
        // North Horn exchange: same price tiers, paid in Obols. The 1,600 tier is assumed from
        // South Horn and not yet confirmed.
        PhantomJob.PhantomNinja or PhantomJob.PhantomWhiteMage or PhantomJob.PhantomBlackMage
            or PhantomJob.PhantomRedMage => (UnlockKind.SilverShard, SilverShardPrice),
        PhantomJob.PhantomDragoon or PhantomJob.PhantomSummoner => (UnlockKind.GoldShard, GoldShardPrice),
        _ => (UnlockKind.CriticalEncounter, 0),
    };

    /// <summary>
    /// Purchasable shards the character can afford now for jobs at level 0 in <paramref name="jobLevels"/>.
    /// </summary>
    public static List<(PhantomJob Job, UnlockKind Kind, int Price)> GetAffordableLockedShards(
        IReadOnlyDictionary<PhantomJob, byte> jobLevels, uint silver, uint gold, ushort territoryId)
    {
        var result = new List<(PhantomJob, UnlockKind, int)>();
        foreach (var entry in LevelStatuses)
        {
            if (!jobLevels.TryGetValue(entry.Key, out var level) || level > 0)
                continue;
            // Balances are this zone's currency, so only this zone's shards count.
            if (!IsSoldIn(entry.Key, territoryId))
                continue;

            var (kind, price) = GetUnlockCost(entry.Key);
            var affordable = kind switch
            {
                UnlockKind.SilverShard => silver >= price,
                UnlockKind.GoldShard => gold >= price,
                _ => false,
            };
            if (affordable)
                result.Add((entry.Key, kind, price));
        }

        return result;
    }

    public static uint GetLevelStatusId(PhantomJob job)
    {
        foreach (var entry in LevelStatuses)
        {
            if (entry.Key == job)
                return entry.Value;
        }

        return 0;
    }
}

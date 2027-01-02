using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Services.Network;

namespace Daedalus.Services.Analytics;

/// <summary>
/// Hook callbacks only enqueue; resolution against the object table and accumulation run in
/// <see cref="Update"/> on the framework thread. Only friendly-to-hostile damage counts.
/// </summary>
public sealed class DpsMeterService : IDpsMeterService, IDisposable
{
    private readonly ICombatEventService combatEventService;
    private readonly ParserConfig config;
    private readonly Func<uint, uint, ResolvedDamage?> resolver;
    private readonly IObjectTable? objectTable;

    private readonly ConcurrentQueue<DamageDealtEvent> pending = new();
    private readonly ConcurrentQueue<DotTickEvent> pendingTicks = new();
    private readonly ConcurrentQueue<HealDealtEvent> pendingHeals = new();
    private readonly ConcurrentQueue<HotTickEvent> pendingHotTicks = new();
    private readonly ConcurrentQueue<LanDpsReportPayload> remoteReports = new();
    private readonly List<DpsEncounter> history = new();

    /// <summary>
    /// Sanity ceiling for one tick. The ActorControl param layout is community-documented,
    /// so a patch that shuffles params would otherwise feed absurd amounts into the meter.
    /// </summary>
    internal const int MaxPlausibleTickAmount = 2_000_000;

    /// <summary>Entity that applied status <c>effectId</c> on <c>targetId</c>, 0 when unknown.</summary>
    internal Func<uint, uint, uint> StatusSourceLookup;

    /// <summary>Sole friendly status source on the target, 0 when none or several.</summary>
    internal Func<uint, uint> SoleFriendlyStatusSourceLookup;

    internal Func<uint, bool> IsHostileTargetLookup;

    /// <summary>DoT casters on the target with relative tick-potency weights, for splitting merged ticks.</summary>
    internal Func<uint, IReadOnlyList<(uint SourceId, int Weight)>> DotSourcesLookup;

    // Null when party coordination is off.
    private CoordinationBus? bus;
    private readonly Func<ushort>? territoryProvider;
    private DateTime lastReportSentUtc = DateTime.MinValue;
    private const double ReportIntervalSeconds = 2.0;

    /// <summary>
    /// Seconds continuously out of combat before the encounter ends, so a combat-flag flicker
    /// in a phase cutscene does not split one fight in two.
    /// </summary>
    internal const double EncounterLingerSeconds = 8.0;

    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    // Per-encounter, so the object table is read once per combatant rather than per packet.
    private readonly Dictionary<uint, CombatantIdentity?> casterCache = new();
    private readonly Dictionary<uint, string?> targetCache = new();

    private DpsEncounter? current;
    private DateTime lastInCombatUtc;

    public DpsMeterService(
        ICombatEventService combatEventService,
        IObjectTable objectTable,
        ParserConfig config,
        IPartyList? partyList = null,
        Func<ushort>? territoryProvider = null)
    {
        this.combatEventService = combatEventService;
        this.objectTable = objectTable;
        this.config = config;
        this.territoryProvider = territoryProvider;
        this.resolver = DefaultResolve;
        this.IsPartyMemberName = name => IsInPartyList(partyList, name);
        this.StatusSourceLookup = DefaultStatusSourceLookup;
        this.SoleFriendlyStatusSourceLookup = DefaultSoleFriendlyStatusSourceLookup;
        this.IsHostileTargetLookup = DefaultIsHostileTarget;
        this.DotSourcesLookup = DefaultDotSourcesLookup;

        combatEventService.OnDamageDealt += OnDamageDealt;
        combatEventService.OnDotTick += OnDotTick;
        combatEventService.OnHealDealt += OnHealDealt;
        combatEventService.OnHotTick += OnHotTick;
    }

    /// <summary>Test constructor with a resolver in place of the object table.</summary>
    internal DpsMeterService(
        ICombatEventService combatEventService,
        ParserConfig config,
        Func<uint, uint, ResolvedDamage?> resolver,
        Func<string, bool>? isPartyMemberName = null,
        Func<ushort>? territoryProvider = null)
    {
        this.combatEventService = combatEventService;
        this.config = config;
        this.resolver = resolver;
        this.territoryProvider = territoryProvider;
        this.IsPartyMemberName = isPartyMemberName ?? (_ => true);
        this.StatusSourceLookup = (_, _) => 0;
        this.SoleFriendlyStatusSourceLookup = _ => 0;
        this.IsHostileTargetLookup = _ => true;
        this.DotSourcesLookup = _ => Array.Empty<(uint, int)>();

        combatEventService.OnDamageDealt += OnDamageDealt;
        combatEventService.OnDotTick += OnDotTick;
        combatEventService.OnHealDealt += OnHealDealt;
        combatEventService.OnHotTick += OnHotTick;
    }

    /// <summary>Gate for merging remote reports.</summary>
    internal Func<string, bool> IsPartyMemberName;

    private static bool IsInPartyList(IPartyList? partyList, string name)
    {
        if (partyList == null || name.Length == 0)
            return false;

        foreach (var member in partyList)
        {
            if (member.Name.TextValue == name)
                return true;
        }

        return false;
    }

    public DpsEncounter? Current => current is { IsActive: true } ? current : null;

    public IReadOnlyList<DpsEncounter> History => history;

    public string DescribeTickPipeline()
    {
        if (!combatEventService.ActorControlHookActive)
            return "DoT tick hook: NOT INSTALLED — check /xllog for the CombatEventService error.";

        var seen = combatEventService.ActorControlInvocations;
        var hotDot = combatEventService.ActorControlHotDotCount;
        if (seen == 0)
            return "DoT tick hook: installed but no ActorControl packets seen this session — hooked a dead code path.";

        var histogram = combatEventService.DescribeActorControlCategories();
        var screenLog = combatEventService.ScreenLogHookActive
            ? $"\nFly-text hook: live — {combatEventService.ScreenLogInvocations} entr(ies), {combatEventService.ScreenLogHostileTargetCount} on enemies."
            : "\nFly-text hook: NOT INSTALLED — check /xllog for the CombatEventService error.";
        return $"DoT tick hook: live — {seen} ActorControl packet(s) this session, {hotDot} HoT/DoT."
            + (histogram.Length > 0 ? $"\nCategories: {histogram}" : "")
            + screenLog;
    }

    /// <summary>Broadcasts this toon's parse every 2s in combat and merges other toons' self-reports.</summary>
    public void AttachCoordinationBus(CoordinationBus coordinationBus)
    {
        bus = coordinationBus;
        coordinationBus.OnDpsReport += (_, report) => remoteReports.Enqueue(report);
    }

    public void Update()
    {
        var now = UtcNow();
        var inCombat = combatEventService.IsInCombat;

        if (inCombat && current is not { IsActive: true })
        {
            // New pull: drop anything queued between fights.
            while (pending.TryDequeue(out _)) { }
            while (pendingTicks.TryDequeue(out _)) { }
            while (pendingHeals.TryDequeue(out _)) { }
            while (pendingHotTicks.TryDequeue(out _)) { }
            casterCache.Clear();
            targetCache.Clear();
            current = new DpsEncounter { StartUtc = now };
        }

        if (current is { IsActive: true })
        {
            if (inCombat)
            {
                lastInCombatUtc = now;
                // Wall clock from encounter start, so it survives combat-flag flickers.
                var duration = (float)(now - current.StartUtc).TotalSeconds;
                if (duration > current.DurationSeconds)
                    current.DurationSeconds = duration;
            }

            DrainQueue(current);
            DrainTicks(current);
            DrainHeals(current);
            DrainHotTicks(current);

            if (!inCombat && (now - lastInCombatUtc).TotalSeconds >= EncounterLingerSeconds)
            {
                current.IsActive = false;
                SendSelfReport(current, isFinal: true);
                if (current.TotalDamage > 0)
                {
                    history.Insert(0, current);
                    var cap = Math.Max(1, config.FightHistoryCount);
                    while (history.Count > cap)
                        history.RemoveAt(history.Count - 1);
                }
            }
            else if (inCombat && (now - lastReportSentUtc).TotalSeconds >= ReportIntervalSeconds)
            {
                lastReportSentUtc = now;
                SendSelfReport(current, isFinal: false);
            }
        }

        DrainRemoteReports();
    }

    public void Reset()
    {
        current = null;
        history.Clear();
        while (pending.TryDequeue(out _)) { }
        while (pendingTicks.TryDequeue(out _)) { }
        while (pendingHeals.TryDequeue(out _)) { }
        while (pendingHotTicks.TryDequeue(out _)) { }
        casterCache.Clear();
        targetCache.Clear();
    }

    public void Dispose()
    {
        combatEventService.OnDamageDealt -= OnDamageDealt;
        combatEventService.OnDotTick -= OnDotTick;
        combatEventService.OnHealDealt -= OnHealDealt;
        combatEventService.OnHotTick -= OnHotTick;
    }

    private void OnDamageDealt(DamageDealtEvent evt)
    {
        if (!config.Enabled)
            return;

        pending.Enqueue(evt);
    }

    private void OnDotTick(DotTickEvent evt)
    {
        if (!config.Enabled)
            return;

        pendingTicks.Enqueue(evt);
    }

    private void OnHealDealt(HealDealtEvent evt)
    {
        if (!config.Enabled)
            return;

        pendingHeals.Enqueue(evt);
    }

    private void OnHotTick(HotTickEvent evt)
    {
        if (!config.Enabled)
            return;

        pendingHotTicks.Enqueue(evt);
    }

    private void SendSelfReport(DpsEncounter encounter, bool isFinal)
    {
        if (bus == null || !config.ShareOverNetwork)
            return;

        var report = BuildSelfReport(encounter, isFinal);
        if (report == null)
            return;

        if (territoryProvider != null)
            report.TerritoryId = territoryProvider();
        bus.BroadcastDpsReport(report);
    }

    /// <summary>Null until this toon has dealt damage.</summary>
    internal static LanDpsReportPayload? BuildSelfReport(DpsEncounter encounter, bool isFinal)
    {
        foreach (var stats in encounter.GetRanked())
        {
            if (stats.Kind != CombatantKind.Self)
                continue;
            if (stats.TotalDamage <= 0)
                return null;

            return new LanDpsReportPayload
            {
                CharacterName = stats.Name,
                JobAbbrev = stats.JobAbbrev,
                EncounterStartTicks = encounter.StartUtc.Ticks,
                TotalDamage = stats.TotalDamage,
                DurationSeconds = encounter.DurationSeconds,
                CritPercent = stats.CritPercent,
                DirectHitPercent = stats.DirectHitPercent,
                IsFinal = isFinal,
            };
        }

        return null;
    }

    private void DrainRemoteReports()
    {
        while (remoteReports.TryDequeue(out var report))
        {
            if (!ShouldAcceptReport(report))
                continue;

            FindEncounterForReport(report)?.ApplyRemoteReport(report);
        }
    }

    /// <summary>
    /// LAN reports reach every toon, including ones in other fights, and start times cannot tell
    /// concurrent fights apart. Only senders in this party (and territory) are merged.
    /// </summary>
    internal bool ShouldAcceptReport(LanDpsReportPayload report)
    {
        if (report.TerritoryId != 0 && territoryProvider != null)
        {
            var territory = territoryProvider();
            if (territory != 0 && territory != report.TerritoryId)
                return false;
        }

        return IsPartyMemberName(report.CharacterName);
    }

    /// <summary>
    /// The live encounter, or after combat the newest history entry if it started within 30s of
    /// the report's, so trailing final reports still land.
    /// </summary>
    internal DpsEncounter? FindEncounterForReport(LanDpsReportPayload report)
    {
        if (current is { IsActive: true })
            return current;

        if (history.Count > 0)
        {
            var newest = history[0];
            if (Math.Abs(newest.StartUtc.Ticks - report.EncounterStartTicks) <= 30 * TimeSpan.TicksPerSecond)
                return newest;
        }

        return null;
    }

    private void DrainQueue(DpsEncounter encounter)
    {
        while (pending.TryDequeue(out var evt))
        {
            var resolved = resolver(evt.CasterEntityId, evt.TargetEntityId);
            if (resolved == null)
                continue;

            encounter.AddDamage(resolved.Value.Caster, resolved.Value.TargetName, evt.Amount, evt.IsCrit, evt.IsDirectHit);
        }
    }

    /// <summary>
    /// Uses the damage resolver so a combatant keeps one row. The target name is dropped so a
    /// heal never renames the encounter.
    /// </summary>
    private void DrainHeals(DpsEncounter encounter)
    {
        while (pendingHeals.TryDequeue(out var evt))
        {
            var resolved = resolver(evt.CasterEntityId, evt.TargetEntityId);
            if (resolved == null)
                continue;

            encounter.AddHeal(resolved.Value.Caster, evt.Amount, evt.Overheal, evt.IsCrit);
        }
    }

    /// <summary>Category 1540 carries the source entity, so HoT ticks need no attribution guess.</summary>
    private void DrainHotTicks(DpsEncounter encounter)
    {
        while (pendingHotTicks.TryDequeue(out var tick))
        {
            encounter.HotTicksProcessed++;

            if (tick.Amount <= 0 || tick.Amount > MaxPlausibleTickAmount)
                continue;
            if (tick.SourceEntityId == 0 || tick.SourceEntityId == Data.FFXIVConstants.InvalidTargetId)
                continue;

            var resolved = resolver(tick.SourceEntityId, tick.TargetEntityId);
            if (resolved == null)
                continue;

            // The tick packet carries no overheal, so HoT overheal is not counted.
            encounter.AddHotTick(resolved.Value.Caster, tick.Amount);
        }
    }

    private void DrainTicks(DpsEncounter encounter)
    {
        while (pendingTicks.TryDequeue(out var tick))
        {
            encounter.DotTicksProcessed++;

            if (tick.Amount <= 0 || tick.Amount > MaxPlausibleTickAmount)
                continue;

            var resolved = TryAttributeTick(tick);
            if (resolved == null)
            {
                // Split the merged tick by relative potency of the known DoTs on the target.
                // Otherwise count it as unattributed, on hostile targets only.
                if (config.EstimateSharedDotTicks && TrySplitAggregatedTick(encounter, tick))
                    continue;
                if (IsHostileTargetLookup(tick.TargetEntityId))
                    encounter.AddUnattributedDot(tick.Amount);
                continue;
            }

            encounter.AddDotDamage(resolved.Value.Caster, resolved.Value.TargetName, tick.Amount);
        }
    }

    /// <summary>
    /// Packet source id when present, else whoever applied the ticking status, else the only
    /// friendly with any status on the enemy. Null when several could own it.
    /// </summary>
    internal ResolvedDamage? TryAttributeTick(in DotTickEvent tick)
    {
        if (tick.PossibleSourceId != 0 && tick.PossibleSourceId != Data.FFXIVConstants.InvalidTargetId)
        {
            var direct = resolver(tick.PossibleSourceId, tick.TargetEntityId);
            if (direct != null)
                return direct;
        }

        if (tick.EffectId != 0)
        {
            var sourceId = StatusSourceLookup(tick.TargetEntityId, tick.EffectId);
            if (sourceId != 0)
                return resolver(sourceId, tick.TargetEntityId);
        }

        // Merged tick with no source and no effect id.
        var sole = SoleFriendlyStatusSourceLookup(tick.TargetEntityId);
        if (sole != 0)
            return resolver(sole, tick.TargetEntityId);

        return null;
    }

    private uint DefaultStatusSourceLookup(uint targetId, uint effectId)
    {
        var obj = objectTable?.SearchById(targetId);
        if (obj is not IBattleChara chara)
            return 0;

        var statusList = chara.StatusList;
        if (statusList == null)
            return 0;

        foreach (var status in statusList)
        {
            if (status != null && status.StatusId == effectId)
                return status.SourceId;
        }

        return 0;
    }

    private uint DefaultSoleFriendlyStatusSourceLookup(uint targetId)
    {
        var obj = objectTable?.SearchById(targetId);
        if (obj is not IBattleChara chara)
            return 0;

        var statusList = chara.StatusList;
        if (statusList == null)
            return 0;

        uint sole = 0;
        foreach (var status in statusList)
        {
            if (status == null || status.SourceId == 0)
                continue;

            var sourceId = status.SourceId;
            if (!casterCache.TryGetValue(sourceId, out var identity))
            {
                identity = ResolveCaster(sourceId);
                casterCache[sourceId] = identity;
            }
            if (identity == null)
                continue; // not a countable friendly, e.g. an enemy self-buff

            if (sole == 0)
                sole = sourceId;
            else if (sole != sourceId)
                return 0;
        }

        return sole;
    }

    private bool DefaultIsHostileTarget(uint targetId) => ResolveHostileTargetName(targetId) != null;

    /// <summary>False when no known DoT is on the target.</summary>
    private bool TrySplitAggregatedTick(DpsEncounter encounter, in DotTickEvent tick)
    {
        var sources = DotSourcesLookup(tick.TargetEntityId);
        if (sources.Count == 0)
            return false;

        long totalWeight = 0;
        foreach (var (_, weight) in sources)
            totalWeight += weight;
        if (totalWeight <= 0)
            return false;

        var remaining = tick.Amount;
        for (var i = 0; i < sources.Count; i++)
        {
            var share = i == sources.Count - 1
                ? remaining
                : (int)((long)tick.Amount * sources[i].Weight / totalWeight);
            remaining -= share;
            if (share <= 0)
                continue;

            var resolved = resolver(sources[i].SourceId, tick.TargetEntityId);
            if (resolved != null)
                encounter.AddDotDamage(resolved.Value.Caster, resolved.Value.TargetName, share);
            else
                encounter.AddUnattributedDot(share);
        }

        return true;
    }

    private IReadOnlyList<(uint SourceId, int Weight)> DefaultDotSourcesLookup(uint targetId)
    {
        var obj = objectTable?.SearchById(targetId);
        if (obj is not IBattleChara chara)
            return Array.Empty<(uint, int)>();

        var statusList = chara.StatusList;
        if (statusList == null)
            return Array.Empty<(uint, int)>();

        List<(uint, int)>? sources = null;
        foreach (var status in statusList)
        {
            if (status == null || status.SourceId == 0)
                continue;
            if (!DotStatusWeights.TryGetWeight(status.StatusId, out var weight))
                continue;

            sources ??= new List<(uint, int)>(4);
            sources.Add((status.SourceId, weight));
        }

        return sources ?? (IReadOnlyList<(uint, int)>)Array.Empty<(uint, int)>();
    }

    private ResolvedDamage? DefaultResolve(uint casterId, uint targetId)
    {
        var targetName = ResolveHostileTargetName(targetId);
        if (targetName == null)
            return null;

        if (!casterCache.TryGetValue(casterId, out var identity))
        {
            identity = ResolveCaster(casterId);
            casterCache[casterId] = identity;
        }

        if (identity == null)
            return null;

        return new ResolvedDamage(identity.Value, targetName);
    }

    /// <summary>Null unless the target is a hostile battle NPC.</summary>
    private string? ResolveHostileTargetName(uint targetId)
    {
        if (targetCache.TryGetValue(targetId, out var cached))
            return cached;

        string? name = null;
        var obj = objectTable?.SearchById(targetId);
        if (obj is IBattleNpc enemy && IsHostile(enemy))
            name = enemy.Name.TextValue;

        targetCache[targetId] = name;
        return name;
    }

    private CombatantIdentity? ResolveCaster(uint casterId)
    {
        if (objectTable == null)
            return null;

        var localPlayer = objectTable.LocalPlayer;
        if (localPlayer != null && casterId == localPlayer.EntityId)
            return new CombatantIdentity(casterId, CombatantKind.Self, localPlayer.Name.TextValue, GetJobAbbrev(localPlayer), GetPhantomTag(localPlayer));

        var obj = objectTable.SearchById(casterId);
        if (obj is IPlayerCharacter player)
            return new CombatantIdentity(casterId, CombatantKind.Player, player.Name.TextValue, GetJobAbbrev(player), GetPhantomTag(player));

        if (obj is IBattleNpc npc)
        {
            // Before the owner merge: Trust avatars are their own combatants, not pets.
            if (Rotation.Common.Helpers.BasePartyHelper.IsValidTrustNpc(obj, out _, includeDead: true))
                return new CombatantIdentity(casterId, CombatantKind.Support, npc.Name.TextValue, GetJobAbbrev(npc));

            // Pets, summons and chocobos merge into the owner's row.
            if (npc.OwnerId != 0 && npc.OwnerId != Data.FFXIVConstants.InvalidTargetId)
            {
                if (casterCache.TryGetValue(npc.OwnerId, out var owner))
                    return owner;
                var resolvedOwner = ResolveCaster(npc.OwnerId);
                casterCache[npc.OwnerId] = resolvedOwner;
                return resolvedOwner;
            }

            if (IsHostile(npc))
                return null;

            return new CombatantIdentity(casterId, CombatantKind.Support, npc.Name.TextValue, GetJobAbbrev(npc));
        }

        return null;
    }

    /// <summary>Same test the targeting service uses: combatant subkind, or subkind 0.</summary>
    private static bool IsHostile(IBattleNpc npc)
        => (byte)npc.BattleNpcKind == Compat.BattleNpcKinds.Combatant || npc.SubKind == 0;

    /// <summary>Each phantom job is a permanent status whose stack count is its level.</summary>
    private static string GetPhantomTag(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return "";

        var statuses = new List<(uint StatusId, byte Stacks)>();
        foreach (var status in chara.StatusList)
        {
            if (status != null && status.StatusId != 0)
                statuses.Add((status.StatusId, (byte)status.Param));
        }

        return Data.PhantomJobData.PhantomTag(Data.PhantomJobData.ResolveActiveJob(statuses));
    }

    private static string GetJobAbbrev(IBattleChara chara)
    {
        var job = chara.ClassJob;
        return job.RowId != 0 ? job.Value.Abbreviation.ToString() : "";
    }
}

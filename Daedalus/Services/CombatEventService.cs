using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using Daedalus.Services.Calculation;

namespace Daedalus.Services;

/// <summary>A heal from the local player.</summary>
public record HealEvent(DateTime Timestamp, uint TargetId, string TargetName, uint ActionId, int Amount, int OverhealAmount);

/// <summary>
/// Per-target outcome of a local action-effect packet. Any damage wins; a lone Miss is a failed accuracy roll;
/// NoEffect is full resist, invulnerable or "has no effect".
/// </summary>
public enum LocalActionOutcome
{
    Unknown = 0,
    DamageDealt = 1,
    Missed = 2,
    NoEffect = 3,

    /// <summary>The debuff did not take (BMR ActionEffectType FullResistStatus 55 / StatusNoEffect 20).</summary>
    StatusResisted = 4,
}

/// <summary>Hooks ActionEffectHandler.Receive to see HP changes before the game's HP bars update.</summary>
public sealed unsafe class CombatEventService : ICombatEventService, IDisposable
{
    private readonly IPluginLog log;
    private readonly IObjectTable objectTable;
    private readonly Configuration? configuration;

    private bool DumpRawPackets => configuration?.Debug.DumpRawCombatPackets == true;
    private readonly Hook<ActionEffectHandler.Delegates.Receive>? receiveHook;
    private readonly Hook<ProcessActorControlDelegate>? actorControlHook;

    // ProcessPacketActorControl, the same signature BMR (WorldStateGameSync) and RSR hook.
    private delegate void ProcessActorControlDelegate(
        uint actorId, uint category, uint p1, uint p2, uint p3, uint p4,
        uint p5, uint p6, uint p7, uint p8, ulong targetId, byte replaying);

    private const string ActorControlSignature = "E8 ?? ?? ?? ?? 0F B7 0B 83 E9 64";

    // BMR "HotDot=23". Now only carries out-of-combat self-regen (p1=0, p2=kind, p3=amount, p4=source);
    // player-targeted ticks are dropped downstream, so it cannot double-count an enemy tick.
    private const uint ActorControlHotDot = 23;

    // DoT tick, per source per target every ~3s: p1 = status id (0 = the source's DoTs merged),
    // p2 = amount incl. crits, p3 = source entity id, p4 = 0xFFFFFFFF.
    private const uint ActorControlDotTick = 1541;

    // HoT tick: p1 = status id, p2 = heal, p3 = source entity id, p4 = 1. Goes to OnHotTick only; on
    // OnDotTick it would count as healer damage.
    private const uint ActorControlHotTick = 1540;

    /// <summary>Target entity id.</summary>
    public event System.Action<uint>? OnLocalPlayerHealLanded;

    /// <summary>Damage to any party member: (entityId, damageAmount).</summary>
    public event System.Action<uint, int>? OnDamageReceived;

    /// <summary>Heals from any source: (healerEntityId, targetEntityId, healAmount).</summary>
    public event System.Action<uint, uint, int>? OnAnyHealReceived;

    /// <inheritdoc />
    public event System.Action<HealDealtEvent>? OnHealDealt;

    /// <inheritdoc />
    public event System.Action<HotTickEvent>? OnHotTick;

    /// <summary>(sourceEntityId, actionId).</summary>
    public event System.Action<uint, uint>? OnAbilityUsed;
    public event System.Action<uint, int>? OnLocalAbilityResolved;

    /// <summary>(targetEntityId, damageAmount, actionId).</summary>
    public event System.Action<uint, int, uint>? OnLocalPlayerDamageDealt;

    /// <summary>
    /// Once per target for every local action-effect packet, whatever the outcome, so a fully resisted cast is
    /// seen too: (actionId, targetId, outcome).
    /// </summary>
    public event System.Action<uint, uint, LocalActionOutcome>? OnLocalActionOnTarget;

    /// <summary>Damage from any caster in range. Raised on the hook thread; subscribers must enqueue.</summary>
    public event System.Action<DamageDealtEvent>? OnDamageDealt;

    /// <summary>ActorControl DoT ticks, which never appear in ActionEffect. Raised on the hook thread; subscribers must enqueue.</summary>
    public event System.Action<DotTickEvent>? OnDotTick;

    // LastActionUpdate keeps InitializeHp from overwriting an action-effect change before game HP catches up.
    private readonly ConcurrentDictionary<uint, (uint Hp, DateTime LastActionUpdate)> shadowHp = new();

    // Without it a heal could be cast twice while game HP lags.
    private const int ActionUpdateProtectionMs = 3000;

    private readonly Queue<HealEvent> recentHeals = new();
    private const int MaxHealHistory = 20;
    private readonly object healLock = new();

    private readonly Dictionary<uint, DateTime> lastLocalAbilityUsedUtc = new();
    private readonly object abilityUseLock = new();

    private readonly Dictionary<uint, SpellOverhealStats> spellOverhealStats = new();
    private readonly Dictionary<uint, TargetOverhealStats> targetOverhealStats = new();
    private readonly Queue<OverhealEvent> recentOverhealEvents = new();
    private const int MaxOverhealHistory = 50;
    private readonly object overhealLock = new();
    private DateTime sessionStartTime = DateTime.UtcNow;

    private sealed class SpellOverhealStats
    {
        public string SpellName { get; set; } = "";
        public int TotalHealing { get; set; }
        public int TotalOverheal { get; set; }
        public int CastCount { get; set; }
    }

    private sealed class TargetOverhealStats
    {
        public string TargetName { get; set; } = "";
        public int TotalHealing { get; set; }
        public int TotalOverheal { get; set; }
        public int HealCount { get; set; }
    }

    public record OverhealEvent(DateTime Timestamp, string SpellName, string TargetName, int HealAmount, int OverhealAmount);

    // Last predicted heal without the correction factor, for calibration. Written on the framework thread,
    // read on the hook thread, so both go through Interlocked.
    private int _lastPredictedHealRaw;
    private long _lastPredictionTimeTicks;

    private readonly object _combatStateLock = new();
    private DateTime? _combatStartTime;
    private volatile bool _isInCombat;

    // ActionEffectType values (FFXIVClientStructs, BMR Data/ActionEffect.cs).
    private const byte EffectTypeMiss = 1;
    private const byte EffectTypeFullResist = 2;
    private const byte EffectTypeDamage = 3;
    private const byte EffectTypeHeal = 4;
    private const byte EffectTypeInvulnerable = 7;
    private const byte EffectTypeNoEffectText = 8;
    private const byte EffectTypeStatusNoEffect = 20;
    private const byte EffectTypeFullResistStatus = 55;

    // As in BMR ActionEffect.cs: Param4 bit 0x40 = large value, real value = Value + Param3 * 0x10000.
    // Damage Param0: bit 0x20 = crit, bit 0x40 = direct hit.
    private const byte LargeValueFlag = 0x40;
    private const byte DamageCritFlag = 0x20;
    private const byte DamageDirectHitFlag = 0x40;

    /// <summary>Adds the high bits for values over 65,535.</summary>
    public static int DecodeEffectValue(ushort value, byte param3, byte param4)
        => value + ((param4 & LargeValueFlag) != 0 ? param3 * 0x10000 : 0);

    public CombatEventService(
        IGameInteropProvider gameInterop, IPluginLog log, IObjectTable objectTable,
        Configuration? configuration = null)
    {
        this.log = log;
        this.objectTable = objectTable;
        this.configuration = configuration;

        try
        {
            receiveHook = gameInterop.HookFromAddress<ActionEffectHandler.Delegates.Receive>(
                (nint)ActionEffectHandler.MemberFunctionPointers.Receive,
                ReceiveDetour);
            receiveHook.Enable();
            log.Info("CombatEventService: ActionEffect hook enabled");
        }
        catch (Exception ex)
        {
            log.Error(ex, "CombatEventService: Failed to create ActionEffect hook");
        }

        try
        {
            actorControlHook = gameInterop.HookFromSignature<ProcessActorControlDelegate>(
                ActorControlSignature, ActorControlDetour);
            actorControlHook.Enable();
            log.Info("CombatEventService: ActorControl hook enabled (DoT ticks)");
        }
        catch (Exception ex)
        {
            log.Error(ex, "CombatEventService: Failed to create ActorControl hook — DoT ticks will not be attributed");
        }

        try
        {
            addScreenLogHook = gameInterop.HookFromSignature<AddScreenLogDelegate>(
                AddScreenLogSignature, AddScreenLogDetour);
            addScreenLogHook.Enable();
            log.Info("CombatEventService: AddScreenLog hook enabled (fly-text tick diagnostics)");
        }
        catch (Exception ex)
        {
            log.Error(ex, "CombatEventService: Failed to create AddScreenLog hook — fly-text tick capture unavailable");
        }
    }

    // Fly-text feed (the hook DamageInfo uses), dumped for tick diagnostics. Signature is ClientStructs'
    // BattleLog.AddToScreenLogWithScreenLogKind; a 10-int shape fails Dalamud's hook verification.
    private delegate void AddScreenLogDelegate(
        BattleChara* target, BattleChara* source, int kind, byte option,
        byte actionKind, uint actionId, int val1, int val2, int val3);

    private const string AddScreenLogSignature = "E8 ?? ?? ?? ?? BF ?? ?? ?? ?? EB 39";
    private readonly Hook<AddScreenLogDelegate>? addScreenLogHook;
    private long screenLogInvocations;
    private long screenLogHostileTargetCount;
    private long screenLogDumped;
    private DateTime lastScreenLogDumpUtc;
    private const long ScreenLogDumpCap = 150;
    private const double ScreenLogDumpRearmSeconds = 30;

    public bool ScreenLogHookActive => addScreenLogHook is { IsEnabled: true };
    public long ScreenLogInvocations => Interlocked.Read(ref screenLogInvocations);
    public long ScreenLogHostileTargetCount => Interlocked.Read(ref screenLogHostileTargetCount);

    // Attached after construction: DebugLogService is built later.
    private Debug.DebugLogService? debugLog;

    public void AttachDebugLog(Debug.DebugLogService service) => debugLog = service;

    private void AddScreenLogDetour(
        BattleChara* target, BattleChara* source, int kind, byte option,
        byte actionKind, uint actionId, int val1, int val2, int val3)
    {
        Interlocked.Increment(ref screenLogInvocations);
        try
        {
            var targetId = target != null ? ((Character*)target)->GameObject.EntityId : 0u;
            var sourceId = source != null ? ((Character*)source)->GameObject.EntityId : 0u;

            // BattleNpc entity id range.
            if (targetId is >= 0x40000000 and < 0x50000000)
            {
                Interlocked.Increment(ref screenLogHostileTargetCount);

                // The dump budget re-arms after a quiet spell.
                var now = DateTime.UtcNow;
                if (screenLogDumped >= ScreenLogDumpCap
                    && (now - lastScreenLogDumpUtc).TotalSeconds > ScreenLogDumpRearmSeconds)
                {
                    screenLogDumped = 0;
                }

                if (DumpRawPackets && screenLogDumped < ScreenLogDumpCap)
                {
                    screenLogDumped++;
                    lastScreenLogDumpUtc = now;
                    var line = $"[ScreenLog] kind={kind} option={option} actionKind={actionKind} actionId={actionId} "
                        + $"val1={val1} val2={val2} val3={val3} src={sourceId:X8} tgt={targetId:X8}";
                    log.Info(line);
                    debugLog?.Log(Debug.DebugLogCategory.General, Debug.DebugLogSeverity.Info, line);
                }
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "CombatEventService: Error in AddScreenLog detour");
        }

        addScreenLogHook?.Original(target, source, kind, option, actionKind, actionId, val1, val2, val3);
    }

    // Hook liveness for the parser tooltip: no invocations means the signature hooked a dead spot.
    private long actorControlInvocations;
    private long actorControlHotDotCount;
    private long actorControlHotTickCount;
    private readonly System.Collections.Concurrent.ConcurrentDictionary<uint, long> actorControlCategoryCounts = new();
    private const long RawDumpPerCategoryCap = 5;

    public bool ActorControlHookActive => actorControlHook is { IsEnabled: true };
    public long ActorControlInvocations => System.Threading.Interlocked.Read(ref actorControlInvocations);
    public long ActorControlHotDotCount => System.Threading.Interlocked.Read(ref actorControlHotDotCount);

    /// <summary>Per-category packet counts this session, e.g. "17×204 34×41 23×2", highest first.</summary>
    public string DescribeActorControlCategories()
    {
        var parts = new List<string>();
        foreach (var pair in actorControlCategoryCounts)
            parts.Add($"{pair.Key}×{pair.Value}");
        parts.Sort((a, b) => long.Parse(b[(b.IndexOf('×') + 1)..]).CompareTo(long.Parse(a[(a.IndexOf('×') + 1)..])));
        return string.Join(" ", parts);
    }

    private void ActorControlDetour(
        uint actorId, uint category, uint p1, uint p2, uint p3, uint p4,
        uint p5, uint p6, uint p7, uint p8, ulong targetId, byte replaying)
    {
        System.Threading.Interlocked.Increment(ref actorControlInvocations);
        try
        {
            var categoryCount = actorControlCategoryCounts.AddOrUpdate(category, 1, static (_, n) => n + 1);

            // First few packets of every category, plus all tick packets.
            if (DumpRawPackets
                && (categoryCount <= RawDumpPerCategoryCap
                    || category is ActorControlHotDot or ActorControlDotTick or ActorControlHotTick))
            {
                var line = $"[ActorControl] cat={category} actor={actorId:X8} p1={p1} p2={p2} p3={p3} p4={p4} "
                    + $"p5={p5} p6={p6} p7={p7} p8={p8} target={targetId:X} replay={replaying}";
                log.Info(line);
                debugLog?.Log(Debug.DebugLogCategory.General, Debug.DebugLogSeverity.Info, line);
            }

            if (category == ActorControlHotDot)
            {
                System.Threading.Interlocked.Increment(ref actorControlHotDotCount);
                OnDotTick?.Invoke(new DotTickEvent(actorId, p1, p2, unchecked((int)p3), p4));
            }
            else if (category == ActorControlDotTick)
            {
                System.Threading.Interlocked.Increment(ref actorControlHotDotCount);
                OnDotTick?.Invoke(new DotTickEvent(
                    actorId, EffectId: p1, Kind: p4, Amount: unchecked((int)p2), PossibleSourceId: p3));
            }
            else if (category == ActorControlHotTick)
            {
                // Heals; never OnDotTick.
                System.Threading.Interlocked.Increment(ref actorControlHotTickCount);
                OnHotTick?.Invoke(new HotTickEvent(
                    actorId, StatusId: p1, Amount: unchecked((int)p2), SourceEntityId: p3));
            }
        }
        catch (Exception ex)
        {
            log.Error(ex, "CombatEventService: Error processing HotDot actor control");
        }

        actorControlHook?.Original(actorId, category, p1, p2, p3, p4, p5, p6, p7, p8, targetId, replaying);
    }

    /// <summary>Raw value without the correction factor; the next landed heal calibrates against it.</summary>
    public void RegisterPredictionForCalibration(int rawPredictedHeal)
    {
        Interlocked.Exchange(ref _lastPredictedHealRaw, rawPredictedHeal);
        Interlocked.Exchange(ref _lastPredictionTimeTicks, DateTime.UtcNow.Ticks);
    }

    public uint GetShadowHp(uint entityId, uint fallbackHp)
        => shadowHp.TryGetValue(entityId, out var entry) ? entry.Hp : fallbackHp;

    /// <summary>Each frame. Skips entries an action effect updated within the protection window.</summary>
    public void InitializeHp(uint entityId, uint currentHp)
    {
        if (shadowHp.TryGetValue(entityId, out var existing))
        {
            var timeSinceAction = (DateTime.UtcNow - existing.LastActionUpdate).TotalMilliseconds;
            if (timeSinceAction < ActionUpdateProtectionMs)
                return;

            if (existing.Hp == currentHp)
                return;
        }

        shadowHp[entityId] = (currentHp, DateTime.MinValue);
    }

    public List<(uint EntityId, uint Hp)> GetAllShadowHp()
    {
        var result = new List<(uint EntityId, uint Hp)>(shadowHp.Count);
        foreach (var kvp in shadowHp)
            result.Add((kvp.Key, kvp.Value.Hp));
        return result;
    }

    /// <summary>On zone transitions.</summary>
    public void Clear()
        => shadowHp.Clear();

    /// <summary>Newest first.</summary>
    public IReadOnlyList<HealEvent> GetRecentHeals()
    {
        lock (healLock)
        {
            return recentHeals.Reverse().ToList();
        }
    }

    public void ClearHeals()
    {
        lock (healLock)
        {
            recentHeals.Clear();
        }
    }

    public bool TryGetLastLocalAbilityUsedUtc(uint actionId, out DateTime timestampUtc)
    {
        lock (abilityUseLock)
            return lastLocalAbilityUsedUtc.TryGetValue(actionId, out timestampUtc);
    }

    private void RecordLocalAbilityUsed(uint actionId)
    {
        lock (abilityUseLock)
            lastLocalAbilityUsedUtc[actionId] = DateTime.UtcNow;
    }

    public OverhealStatistics GetOverhealStatistics()
    {
        lock (overhealLock)
        {
            var totalHealing = 0;
            var totalOverheal = 0;

            var bySpell = new List<(uint ActionId, string SpellName, int TotalHealing, int TotalOverheal, int CastCount)>();
            foreach (var kvp in spellOverhealStats)
            {
                totalHealing += kvp.Value.TotalHealing;
                totalOverheal += kvp.Value.TotalOverheal;
                bySpell.Add((kvp.Key, kvp.Value.SpellName, kvp.Value.TotalHealing, kvp.Value.TotalOverheal, kvp.Value.CastCount));
            }

            var byTarget = new List<(uint TargetId, string TargetName, int TotalHealing, int TotalOverheal, int HealCount)>();
            foreach (var kvp in targetOverhealStats)
            {
                byTarget.Add((kvp.Key, kvp.Value.TargetName, kvp.Value.TotalHealing, kvp.Value.TotalOverheal, kvp.Value.HealCount));
            }

            var recentEvents = recentOverhealEvents.Reverse().ToList();

            return new OverhealStatistics(
                sessionStartTime,
                totalHealing,
                totalOverheal,
                bySpell,
                byTarget,
                recentEvents);
        }
    }

    public void ResetOverhealStatistics()
    {
        lock (overhealLock)
        {
            spellOverhealStats.Clear();
            targetOverhealStats.Clear();
            recentOverhealEvents.Clear();
            sessionStartTime = DateTime.UtcNow;
        }
    }

    public record OverhealStatistics(
        DateTime SessionStartTime,
        int TotalHealing,
        int TotalOverheal,
        List<(uint ActionId, string SpellName, int TotalHealing, int TotalOverheal, int CastCount)> BySpell,
        List<(uint TargetId, string TargetName, int TotalHealing, int TotalOverheal, int HealCount)> ByTarget,
        List<OverhealEvent> RecentOverhealEvents)
    {
        public float OverhealPercent => TotalHealing > 0 ? (float)TotalOverheal / TotalHealing * 100f : 0f;
        public TimeSpan SessionDuration => DateTime.UtcNow - SessionStartTime;
    }

    private void ReceiveDetour(
        uint casterEntityId,
        Character* casterPtr,
        Vector3* targetPos,
        ActionEffectHandler.Header* header,
        ActionEffectHandler.TargetEffects* effects,
        GameObjectId* targetEntityIds)
    {
        if (receiveHook == null) return;

        try
        {
            ProcessEffects(casterEntityId, header, effects, targetEntityIds);
        }
        catch (Exception ex)
        {
            log.Error(ex, "CombatEventService: Error processing action effects");
        }

        receiveHook.Original(casterEntityId, casterPtr, targetPos, header, effects, targetEntityIds);
    }

    /// <summary>Damage wins, then full resist or invulnerable, then status resist, then miss.</summary>
    internal static LocalActionOutcome ClassifyLocalOutcome(
        int totalDelta, bool sawNoEffect, bool sawStatusResist, bool sawMiss)
        => totalDelta < 0 ? LocalActionOutcome.DamageDealt
            : sawNoEffect ? LocalActionOutcome.NoEffect
            : sawStatusResist ? LocalActionOutcome.StatusResisted
            : sawMiss ? LocalActionOutcome.Missed
            : LocalActionOutcome.Unknown;

    private void ProcessEffects(
        uint casterEntityId,
        ActionEffectHandler.Header* header,
        ActionEffectHandler.TargetEffects* effects,
        GameObjectId* targetEntityIds)
    {
        var localPlayer = objectTable.LocalPlayer;
        var isFromLocalPlayer = localPlayer != null && casterEntityId == localPlayer.EntityId;

        for (var i = 0; i < header->NumTargets; i++)
        {
            var targetId = (uint)targetEntityIds[i].ObjectId;
            var targetEffects = effects[i];

            var totalDelta = 0;
            var totalHeal = 0;
            var healWasCrit = false;
            var sawMiss = false;
            var sawNoEffect = false;
            var sawStatusResist = false;
            for (var j = 0; j < 8; j++)
            {
                var effect = targetEffects.Effects[j];

                switch (effect.Type)
                {
                    case EffectTypeDamage:
                        var damage = DecodeEffectValue(effect.Value, effect.Param3, effect.Param4);
                        totalDelta -= damage;
                        OnDamageDealt?.Invoke(new DamageDealtEvent(
                            casterEntityId,
                            targetId,
                            damage,
                            header->ActionId,
                            (effect.Param0 & DamageCritFlag) != 0,
                            (effect.Param0 & DamageDirectHitFlag) != 0));
                        break;
                    case EffectTypeHeal:
                        var heal = DecodeEffectValue(effect.Value, effect.Param3, effect.Param4);
                        totalDelta += heal;
                        totalHeal += heal;
                        // Same crit flag as damage; heals have no direct hit.
                        healWasCrit |= (effect.Param0 & DamageCritFlag) != 0;
                        break;
                    case EffectTypeMiss:
                        sawMiss = true;
                        break;
                    case EffectTypeFullResist:
                    case EffectTypeInvulnerable:
                    case EffectTypeNoEffectText:
                        sawNoEffect = true;
                        break;
                    case EffectTypeStatusNoEffect:
                    case EffectTypeFullResistStatus:
                        sawStatusResist = true;
                        break;
                }
            }

            // Resists and misses carry no damage effect, so this cannot come from the deltas alone.
            if (isFromLocalPlayer)
            {
                var outcome = ClassifyLocalOutcome(totalDelta, sawNoEffect, sawStatusResist, sawMiss);
                OnLocalActionOnTarget?.Invoke(header->ActionId, targetId, outcome);
            }

            // Overheal is measured against the HP before this effect.
            uint? hpBeforeEffect = shadowHp.TryGetValue(targetId, out var current) ? current.Hp : null;
            if (totalDelta != 0 && hpBeforeEffect is { } before)
            {
                var newHp = (uint)Math.Max(0, (int)before + totalDelta);
                if (objectTable.SearchById(targetId) is Dalamud.Game.ClientState.Objects.Types.ICharacter { MaxHp: > 0 } hit)
                    newHp = Math.Min(newHp, hit.MaxHp);
                shadowHp[targetId] = (newHp, DateTime.UtcNow);
            }

            if (totalDelta < 0)
            {
                OnDamageReceived?.Invoke(targetId, -totalDelta);

                if (isFromLocalPlayer)
                {
                    OnLocalPlayerDamageDealt?.Invoke(targetId, -totalDelta, header->ActionId);
                }
            }

            if (totalHeal > 0)
            {
                OnAnyHealReceived?.Invoke(casterEntityId, targetId, totalHeal);

                // Every caster's overheal, for the parser. Shadow HP because CurrentHp is stale at hook time.
                var parserOverheal = 0;
                if (objectTable.SearchById(targetId)
                    is Dalamud.Game.ClientState.Objects.Types.ICharacter healTarget
                    && healTarget.MaxHp > 0)
                {
                    var shadow = hpBeforeEffect ?? healTarget.CurrentHp;
                    parserOverheal = Math.Max(0, totalHeal - (int)(healTarget.MaxHp - shadow));
                }

                OnHealDealt?.Invoke(new HealDealtEvent(
                    casterEntityId,
                    targetId,
                    totalHeal,
                    parserOverheal,
                    header->ActionId,
                    healWasCrit));
            }

            if (isFromLocalPlayer && totalHeal > 0)
            {
                var targetName = "Unknown";
                uint targetMaxHp = 0;
                uint targetCurrentHp = 0;
                var targetObj = objectTable.SearchById(targetId);
                if (targetObj != null)
                {
                    targetName = targetObj.Name.TextValue;
                    if (targetObj is Dalamud.Game.ClientState.Objects.Types.ICharacter character)
                    {
                        targetMaxHp = character.MaxHp;
                        // The game has not applied the heal yet.
                        targetCurrentHp = character.CurrentHp;
                    }
                }

                var overhealAmount = 0;
                if (targetMaxHp > 0)
                {
                    var shadowHpValue = hpBeforeEffect ?? targetCurrentHp;
                    var missingHp = (int)(targetMaxHp - shadowHpValue);
                    overhealAmount = Math.Max(0, totalHeal - missingHp);
                }

                var healEvent = new HealEvent(
                    DateTime.UtcNow,
                    targetId,
                    targetName,
                    header->ActionId,
                    totalHeal,
                    overhealAmount);

                lock (healLock)
                {
                    recentHeals.Enqueue(healEvent);
                    if (recentHeals.Count > MaxHealHistory)
                        recentHeals.Dequeue();
                }

                lock (overhealLock)
                {
                    if (!spellOverhealStats.TryGetValue(header->ActionId, out var spellStats))
                    {
                        spellStats = new SpellOverhealStats { SpellName = $"Action{header->ActionId}" };
                        spellOverhealStats[header->ActionId] = spellStats;
                    }
                    spellStats.TotalHealing += totalHeal;
                    spellStats.TotalOverheal += overhealAmount;
                    spellStats.CastCount++;

                    if (!targetOverhealStats.TryGetValue(targetId, out var targetStats))
                    {
                        targetStats = new TargetOverhealStats { TargetName = targetName };
                        targetOverhealStats[targetId] = targetStats;
                    }
                    targetStats.TargetName = targetName;
                    targetStats.TotalHealing += totalHeal;
                    targetStats.TotalOverheal += overhealAmount;
                    targetStats.HealCount++;

                    if (overhealAmount > 0)
                    {
                        recentOverhealEvents.Enqueue(new OverhealEvent(
                            DateTime.UtcNow,
                            $"Action{header->ActionId}",
                            targetName,
                            totalHeal,
                            overhealAmount));

                        if (recentOverhealEvents.Count > MaxOverhealHistory)
                            recentOverhealEvents.Dequeue();
                    }
                }
            }

            if (isFromLocalPlayer && totalHeal > 0)
            {
                OnLocalPlayerHealLanded?.Invoke(targetId);

                // Only against a prediction from the last 3 seconds.
                var predictionTicks = Interlocked.Read(ref _lastPredictionTimeTicks);
                var timeSincePrediction = predictionTicks == 0
                    ? double.MaxValue
                    : (DateTime.UtcNow - new DateTime(predictionTicks, DateTimeKind.Utc)).TotalSeconds;
                var predictedHeal = Interlocked.Exchange(ref _lastPredictedHealRaw, 0);
                if (predictedHeal > 0 && timeSincePrediction < 3.0)
                {
                    HealingCalculator.CalibrateFromActual(predictedHeal, totalHeal);
                }
            }
        }

        // Once per action, not per target.
        OnAbilityUsed?.Invoke(casterEntityId, header->ActionId);

        if (isFromLocalPlayer)
        {
            RecordLocalAbilityUsed(header->ActionId);
            OnLocalAbilityResolved?.Invoke(header->ActionId, (int)header->NumTargets);
        }
    }

    public void UpdateCombatState(bool inCombat)
    {
        lock (_combatStateLock)
        {
            if (inCombat && !_isInCombat)
            {
                // The flag is never set without a start time.
                _combatStartTime = DateTime.UtcNow;
                _isInCombat = true;
            }
            else if (!inCombat && _isInCombat)
            {
                _isInCombat = false;
                _combatStartTime = null;
            }
        }
    }

    /// <summary>0 when not in combat.</summary>
    public float GetCombatDurationSeconds()
    {
        lock (_combatStateLock)
        {
            if (!_isInCombat || !_combatStartTime.HasValue)
                return 0f;

            return (float)(DateTime.UtcNow - _combatStartTime.Value).TotalSeconds;
        }
    }

    public bool IsInCombat => _isInCombat;

    public void Dispose()
    {
        receiveHook?.Dispose();
        actorControlHook?.Dispose();
        addScreenLogHook?.Dispose();
        shadowHp.Clear();
        log.Info("CombatEventService: Disposed");
    }
}

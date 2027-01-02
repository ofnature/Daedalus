using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Occult;
using Daedalus.Services.Party;
using Daedalus.Timeline;

namespace Daedalus.Rotation.Phantom;

/// <summary>
/// Variant dungeon duty actions, on the same BaseRotation pre/post hooks as <see cref="PhantomActionLayer"/>.
/// Each push needs the instance-granted Set status and the action on the duty bar. Inert outside the variant
/// territories.
/// </summary>
public sealed class VariantActionLayer
{
    // Lower wins. Raise goes ahead of Cure, or any ally under the Cure threshold would starve the raise.
    private const int PrioRaise = 5;
    private const int PrioCure = 10;
    private const int PrioRampart = 30;
    private const int PrioDartAndShot = 40;
    private const int PrioUltimatum = 50;

    private const ushort RaisePendingStatusId = 148;
    private const float RaiseRangeSquared = 900f; // 30y
    private const int RaiseCastMs = 8000;
    private const float RangeBufferYalms = 0.5f;

    private readonly ActionService _actionService;
    private readonly Configuration _configuration;
    private readonly PhantomJobService _dutyState;
    private readonly IPartyCoordinationService? _partyCoordination;
    private readonly Daedalus.Services.Combat.ITimeToKillService? _timeToKill;
    private readonly RotationScheduler _scheduler;
    private readonly IPluginLog _log;

    private readonly Dictionary<uint, AbilityBehavior> _behaviorCache = [];
    private readonly Dictionary<ulong, DateTime> _deadSince = [];
    private readonly List<string> _pushRejects = [];
    private bool _dispatchedThisFrame;
    private bool _raiseQueuedThisFrame;
    private bool _framePrepared;
    private bool _isMovingThisFrame;

    public VariantActionLayer(
        ActionService actionService,
        IJobGauges jobGauges,
        Configuration configuration,
        PhantomJobService dutyState,
        ITimelineService? timelineService,
        IErrorMetricsService? errorMetrics,
        IPluginLog log,
        IPartyCoordinationService? partyCoordination = null,
        Daedalus.Services.Combat.ITimeToKillService? timeToKill = null)
    {
        _actionService = actionService;
        _configuration = configuration;
        _dutyState = dutyState;
        _partyCoordination = partyCoordination;
        _timeToKill = timeToKill;
        _log = log;
        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);
    }

    /// <summary>Runs before the job's modules; Cure and Raise take the GCD ahead of the job.</summary>
    public void ExecutePreModules(IRotationContext ctx, bool isMoving, bool inCombat)
    {
        try
        {
            _framePrepared = false;
            PreModulesCore(ctx, isMoving, inCombat);
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "VariantActionLayer: pre-modules failed");
        }
    }

    /// <summary>Runs after the job's modules; queued oGCDs go into leftover weave slots.</summary>
    public void ExecutePostModules(IRotationContext ctx, bool isMoving, bool inCombat)
    {
        try
        {
            if (!_framePrepared)
                return;

            if (_actionService.CanExecuteOgcd)
                _scheduler.DispatchOgcd(ctx);
            if (_actionService.CanExecuteGcd && (_raiseQueuedThisFrame || !RaisePendingForJob(ctx)))
                _scheduler.DispatchGcd(ctx);

            var queued = _scheduler.InspectGcdQueue().Count + _scheduler.InspectOgcdQueue().Count;
            _dutyState.VariantLastEvent = _dispatchedThisFrame
                ? "dispatched"
                : queued > 0
                    ? $"waiting — {queued} queued, no free slot"
                    : _pushRejects.Count > 0
                        ? $"blocked — {_pushRejects[0]}"
                        : "idle — nothing eligible";
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "VariantActionLayer: post-modules failed");
        }
    }

    private void PreModulesCore(IRotationContext ctx, bool isMoving, bool inCombat)
    {
        var cfg = _configuration.Variant;
        if (!cfg.EnableVariantActions || !_dutyState.IsInVariantDungeon)
            return;

        var player = ctx.Player;

        _scheduler.Reset();
        _dispatchedThisFrame = false;
        _raiseQueuedThisFrame = false;
        _isMovingThisFrame = isMoving;
        _pushRejects.Clear();
        _framePrepared = true;

        PushCure(ctx, cfg);
        PushRaise(ctx, cfg);
        PushRampart(ctx, cfg, inCombat);
        PushDamage(ctx, cfg, inCombat);
        PushUltimatum(ctx, cfg, inCombat);

        // Never ahead of the job's own raise, or a healer here would never cast it.
        if (_actionService.CanExecuteGcd && (_raiseQueuedThisFrame || !RaisePendingForJob(ctx)))
            _scheduler.DispatchGcd(ctx);

        // Variant weaves take the first weave slot, or Spirit Dart starves behind the job's opener.
        // They are rare, and real recasts stop the post pass firing the same one twice.
        if (_actionService.CanExecuteOgcd)
            _scheduler.DispatchOgcd(ctx);
    }

    /// <summary>Variant Cure is a targeted 30y heal; it goes on the lowest member under the threshold.</summary>
    private void PushCure(IRotationContext ctx, Config.VariantConfig cfg)
    {
        var target = PickCureTarget(ctx, cfg);
        if (target is null)
            return;

        TryPush(ctx, VariantAction.Cure, PrioCure, target.GameObjectId, target);
    }

    private static IBattleChara? PickCureTarget(IRotationContext ctx, Config.VariantConfig cfg)
    {
        IBattleChara? worst = null;
        var worstPct = float.MaxValue;

        void Consider(IBattleChara chara, bool isSelf)
        {
            if (chara.IsDead || chara.MaxHp == 0)
                return;
            if (!VariantBandRules.CureTargetAllowed(cfg, isSelf))
                return;

            var pct = (float)chara.CurrentHp / chara.MaxHp;
            if (!VariantBandRules.ShouldCure(cfg, pct) || pct >= worstPct)
                return;

            worst = chara;
            worstPct = pct;
        }

        Consider(ctx.Player, isSelf: true);

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is IBattleChara chara && chara.GameObjectId != ctx.Player.GameObjectId)
                Consider(chara, isSelf: false);
        }

        return worst;
    }

    /// <summary>A healer with any dead ally in raise range that has no raise pending.</summary>
    private bool RaisePendingForJob(IRotationContext ctx)
    {
        var jobCanRaise = JobRegistry.IsHealer(ctx.Player.ClassJob.RowId);
        if (!jobCanRaise)
            return false;

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is not IBattleChara chara || chara.GameObjectId == ctx.Player.GameObjectId)
                continue;
            if (!chara.IsDead)
                continue;
            if (HasStatus(chara, RaisePendingStatusId))
                continue;
            if (System.Numerics.Vector3.DistanceSquared(ctx.Player.Position, chara.Position) > RaiseRangeSquared)
                continue;

            return VariantBandRules.ShouldYieldGcdForRaise(jobCanRaise, raisableCorpseInRange: true);
        }

        return false;
    }

    private static void ReportRaise(string state)
        => Daedalus.Services.Diagnostics.ReviveDiagnostics.Report(
            Daedalus.Services.Diagnostics.ReviveSource.VariantRaise, state);

    private void PushRaise(IRotationContext ctx, Config.VariantConfig cfg)
    {
        PruneDeadSince(ctx);
        var (deadHealer, deadOther, livingHealer) = ScanParty(ctx);

        // Step in once the living healer has had its chance, or with a healer alive nobody else ever raises.
        if (livingHealer && deadOther is not null
            && SecondsDown(deadOther.GameObjectId) > VariantBandRules.LivingHealerGraceSeconds)
        {
            livingHealer = false;
            _pushRejects.Add("healer has not raised in time — stepping in");
        }

        var decision = VariantBandRules.DecideRaise(cfg, deadHealer != null, deadOther != null, livingHealer);
        if (decision == VariantRaiseDecision.None)
        {
            if (deadOther is not null && livingHealer)
            {
                var waiting = $"waiting on the healer ({SecondsDown(deadOther.GameObjectId):F0}s)";
                _pushRejects.Add(waiting);
                ReportRaise(waiting);
            }
            else
            {
                ReportRaise("nobody to raise");
            }

            return;
        }

        // TryPush's Set-status gate is silent, so with a body down the reason is reported here.
        var raiseDef = VariantActionData.Get(VariantAction.Raise);
        if (!_actionService.PlayerHasStatus(raiseDef.SetStatusId))
        {
            _pushRejects.Add("Variant Raise was not selected for this run on this character");
            ReportRaise("not selected for this run on this character");
            return;
        }

        var target = decision == VariantRaiseDecision.RaiseHealer ? deadHealer! : deadOther!;
        var targetId = (uint)target.GameObjectId;

        // Shared raise reservation, also over LAN when enabled.
        if (_partyCoordination?.IsRaiseTargetReservedByOther(targetId) == true)
        {
            _pushRejects.Add("raise target reserved by another toon");
            ReportRaise("reserved by another toon");
            return;
        }

        _raiseQueuedThisFrame = TryPush(ctx, VariantAction.Raise, PrioRaise, target.GameObjectId, target,
            onExtraDispatched: actionId =>
                _partyCoordination?.ReserveRaiseTarget(targetId, actionId, RaiseCastMs, usingSwiftcast: false));

        ReportRaise(_raiseQueuedThisFrame
            ? $"queued on {target.Name?.TextValue ?? "target"}"
            : _pushRejects.Count > 0 ? _pushRejects[^1] : "blocked");
    }

    private void PushRampart(IRotationContext ctx, Config.VariantConfig cfg, bool inCombat)
    {
        var buffActive = _actionService.PlayerHasStatus(VariantActionData.VulnerabilityDownStatusId);
        if (VariantBandRules.ShouldRampart(cfg, inCombat, buffActive))
            TryPush(ctx, VariantAction.Rampart, PrioRampart);
    }

    private void PushDamage(IRotationContext ctx, Config.VariantConfig cfg, bool inCombat)
    {
        if (!inCombat)
            return;

        var target = ctx.TargetingService.GetUserEnemyTarget() ?? ctx.Player.TargetObject as IBattleChara;
        if (target is null || target.IsDead)
            return;

        // Sustained Damage stacks per source, so only our own dart counts.
        var ttk = _timeToKill?.GetTtkSeconds(target) ?? float.MaxValue;
        if (VariantBandRules.ShouldMaintainDart(cfg, GetOwnDotRemaining(ctx, target), ttk))
            TryPush(ctx, VariantAction.SpiritDart, PrioDartAndShot, target.GameObjectId, target);

        if (cfg.UseEagleEyeShot)
            TryPush(ctx, VariantAction.EagleEyeShot, PrioDartAndShot + 1, target.GameObjectId, target);
    }

    private void PushUltimatum(IRotationContext ctx, Config.VariantConfig cfg, bool inCombat)
    {
        if (cfg.UseUltimatum && inCombat)
            TryPush(ctx, VariantAction.Ultimatum, PrioUltimatum);
    }

    private float GetOwnDotRemaining(IRotationContext ctx, IBattleChara target)
    {
        if (target.StatusList == null)
            return 0f;

        foreach (var status in target.StatusList)
        {
            // Status.SourceId is the EntityId; compared with GameObjectId it never matches.
            if (status != null
                && status.StatusId == VariantActionData.SustainedDamageStatusId
                && status.SourceId == ctx.Player.EntityId)
                return status.RemainingTime;
        }

        return 0f;
    }

    /// <summary>Skips bodies with a raise pending and anything out of the 30y cast range.</summary>
    private (IBattleChara? DeadHealer, IBattleChara? DeadOther, bool LivingHealerPresent) ScanParty(IRotationContext ctx)
    {
        IBattleChara? deadHealer = null;
        IBattleChara? deadOther = null;
        var livingHealer = false;

        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is not IBattleChara chara || chara.GameObjectId == ctx.Player.GameObjectId)
                continue;

            var jobId = TrustPartyRoleHelper.ResolveJobId(chara, ctx.PartyList);
            var isHealer = JobRegistry.IsHealer(jobId);

            if (!chara.IsDead)
            {
                if (isHealer)
                    livingHealer = true;
                continue;
            }

            if (HasStatus(chara, RaisePendingStatusId))
                continue;
            if (System.Numerics.Vector3.DistanceSquared(ctx.Player.Position, chara.Position) > RaiseRangeSquared)
                continue;

            if (isHealer)
                deadHealer ??= chara;
            else
                deadOther ??= chara;
        }

        return (deadHealer, deadOther, livingHealer);
    }

    private double SecondsDown(ulong gameObjectId)
        => _deadSince.TryGetValue(gameObjectId, out var since)
            ? (DateTime.UtcNow - since).TotalSeconds
            : 0d;

    /// <summary>Starts a clock for anyone newly down and forgets anyone who got up, so a later death starts fresh.</summary>
    private void PruneDeadSince(IRotationContext ctx)
    {
        var stillDown = new HashSet<ulong>();
        foreach (var member in ctx.PartyList)
        {
            if (member?.GameObject is IBattleChara chara && chara.IsDead)
            {
                stillDown.Add(chara.GameObjectId);
                _deadSince.TryAdd(chara.GameObjectId, DateTime.UtcNow);
            }
        }

        if (_deadSince.Count == stillDown.Count)
            return;

        var gone = new List<ulong>();
        foreach (var id in _deadSince.Keys)
        {
            if (!stillDown.Contains(id))
                gone.Add(id);
        }

        foreach (var id in gone)
            _deadSince.Remove(id);
    }

    private static bool HasStatus(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status != null && status.StatusId == statusId)
                return true;
        }

        return false;
    }

    /// <summary>Target 0 is self.</summary>
    private bool TryPush(IRotationContext ctx, VariantAction kind, int priority,
        ulong targetId = 0, IBattleChara? rangeTarget = null, Action<uint>? onExtraDispatched = null)
    {
        var def = VariantActionData.Get(kind);

        if (!_actionService.PlayerHasStatus(def.SetStatusId))
        {
            // Not one of this run's two picks; not reported.
            return false;
        }

        var actionId = ResolveSlottedId(def);
        if (actionId == 0)
        {
            _pushRejects.Add($"{def.Name} not on duty bar");
            return false;
        }

        if (!_actionService.IsActionReady(actionId))
        {
            _pushRejects.Add($"{def.Name} on cooldown");
            return false;
        }

        if (!_behaviorCache.TryGetValue(actionId, out var behavior))
        {
            behavior = new AbilityBehavior { Action = _dutyState.GetOrBuildDefinition(actionId, def.Name) };
            _behaviorCache[actionId] = behavior;
        }

        if (behavior.Action.CastTime > 0 && _isMovingThisFrame)
        {
            _pushRejects.Add($"{def.Name} needs a hard cast (moving)");
            return false;
        }

        if (rangeTarget is not null && behavior.Action.Range > 0)
        {
            var dist = System.Numerics.Vector3.Distance(ctx.Player.Position, rangeTarget.Position)
                       - rangeTarget.HitboxRadius;
            if (dist > behavior.Action.Range + RangeBufferYalms)
            {
                _pushRejects.Add($"{def.Name} out of range");
                return false;
            }
        }

        var name = def.Name;
        Action<IRotationContext> onDispatched = _ =>
        {
            _dispatchedThisFrame = true;
            _dutyState.VariantLastDispatch = $"{DateTime.Now:HH:mm:ss} {name}";
            onExtraDispatched?.Invoke(actionId);
        };

        if (behavior.Action.IsGCD)
            _scheduler.PushGcd(behavior, targetId, priority, onDispatched);
        else
            _scheduler.PushOgcd(behavior, targetId, priority, onDispatched);

        return true;
    }

    /// <summary>Which per-tier action id is on the duty bar, allowing for button replacement, or 0.</summary>
    private uint ResolveSlottedId(VariantActionDef def)
    {
        var slots = _dutyState.GetDutySlotIds();
        foreach (var candidate in def.ActionIds)
        {
            foreach (var slotId in slots)
            {
                if (slotId == 0)
                    continue;
                if (slotId == candidate || _actionService.GetAdjustedActionId(slotId) == candidate)
                    return candidate;
            }
        }

        return 0;
    }
}

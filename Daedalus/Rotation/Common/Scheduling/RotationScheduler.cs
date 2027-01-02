using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Services.Action;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services;
using Daedalus.Timeline;

namespace Daedalus.Rotation.Common.Scheduling;

/// <summary>Per-frame priority scheduler: modules push candidates, the first one that passes every gate in each queue is dispatched.</summary>
public sealed class RotationScheduler
{
    private readonly IActionService _actionService;
    private readonly IJobGauges _jobGauges;
    private readonly Configuration _configuration;
    private readonly ITimelineService? _timelineService;
    private readonly IErrorMetricsService? _errorMetrics;

    private readonly List<AbilityCandidate> _gcdQueue = new(capacity: 32);
    private readonly List<AbilityCandidate> _ogcdQueue = new(capacity: 32);
    private readonly List<string> _lastFailReasons = new(capacity: 16);

    /// <summary>Healers only: lets a CanTargetDead submit hard-target the corpse briefly, since the client's auto-face follows only the hard target.</summary>
    public Daedalus.Services.Targeting.ITargetingService? TargetingService { get; set; }
    private int _insertionCounter;

    public RotationScheduler(
        IActionService actionService,
        IJobGauges jobGauges,
        Configuration configuration,
        ITimelineService? timelineService = null,
        IErrorMetricsService? errorMetrics = null)
    {
        _actionService = actionService;
        _jobGauges = jobGauges;
        _configuration = configuration;
        _timelineService = timelineService;
        _errorMetrics = errorMetrics;
    }

    public void Reset()
    {
        _gcdQueue.Clear();
        _ogcdQueue.Clear();
        _lastFailReasons.Clear();
        _insertionCounter = 0;
    }

    public void PushGcd(AbilityBehavior behavior, ulong targetId, int priority,
                        Action<IRotationContext>? onDispatched = null)
    {
        // One GCD candidate per action id per cycle.
        foreach (var existing in _gcdQueue)
        {
            if (existing.Behavior.Action.ActionId == behavior.Action.ActionId)
                return;
        }

        _gcdQueue.Add(new AbilityCandidate
        {
            Behavior = behavior,
            TargetId = targetId,
            Priority = priority,
            InsertionOrder = _insertionCounter++,
            OnDispatched = onDispatched,
        });
    }

    public void PushOgcd(AbilityBehavior behavior, ulong targetId, int priority,
                         Action<IRotationContext>? onDispatched = null)
        => _ogcdQueue.Add(new AbilityCandidate
        {
            Behavior = behavior,
            TargetId = targetId,
            Priority = priority,
            InsertionOrder = _insertionCounter++,
            OnDispatched = onDispatched,
        });

    public void PushGroundTargetedOgcd(AbilityBehavior behavior, Vector3 position, int priority,
                                       Action<IRotationContext>? onDispatched = null)
        => _ogcdQueue.Add(new AbilityCandidate
        {
            Behavior = behavior,
            TargetId = 0,
            GroundPosition = position,
            Priority = priority,
            InsertionOrder = _insertionCounter++,
            OnDispatched = onDispatched,
        });

    public SchedulerDispatchResult DispatchGcd(IRotationContext ctx)
        => Dispatch(_gcdQueue, ctx, isOgcd: false, maxPriority: null);

    public SchedulerDispatchResult DispatchOgcd(IRotationContext ctx)
        => Dispatch(_ogcdQueue, ctx, isOgcd: true, maxPriority: null);

    /// <summary>Only candidates with priority at or below <paramref name="maxPriority"/> are considered.</summary>
    public SchedulerDispatchResult DispatchOgcd(IRotationContext ctx, int maxPriority)
        => Dispatch(_ogcdQueue, ctx, isOgcd: true, maxPriority: maxPriority);

    internal IReadOnlyList<AbilityCandidate> InspectGcdQueue() => _gcdQueue;

    internal IReadOnlyList<AbilityCandidate> InspectOgcdQueue() => _ogcdQueue;

    private SchedulerDispatchResult Dispatch(List<AbilityCandidate> queue, IRotationContext ctx, bool isOgcd, int? maxPriority)
    {
        _lastFailReasons.Clear();
        if (queue.Count == 0)
            return SchedulerDispatchResult.Empty;

        queue.Sort(static (a, b) =>
        {
            var cmp = a.Priority.CompareTo(b.Priority);
            return cmp != 0 ? cmp : a.InsertionOrder.CompareTo(b.InsertionOrder);
        });

        foreach (var candidate in queue)
        {
            if (maxPriority is int cap && candidate.Priority > cap)
                continue;
            var effective = ResolveLevelReplacement(candidate.Behavior, ctx.Player.Level);

            if (ctx.Player.Level < effective.MinLevel)
            {
                RecordFail(candidate, $"Level<{effective.MinLevel}");
                continue;
            }

            // Job quest unlock (status 565).
            if (!_actionService.IsActionLearned(effective.ActionId))
            {
                RecordFail(candidate, "NotLearned");
                continue;
            }

            if (candidate.Behavior.Toggle is { } toggle && !toggle(_configuration))
            {
                RecordFail(candidate, "Toggle");
                continue;
            }

            if (candidate.Behavior.ProcBuff is { } procId && !_actionService.PlayerHasStatus(procId))
            {
                RecordFail(candidate, $"ProcBuff {procId}");
                continue;
            }

            if (candidate.Behavior.ComboStep is { } comboStep)
            {
                bool stepOk;
                try { stepOk = comboStep(_jobGauges); }
                catch (Exception ex)
                {
                    _errorMetrics?.RecordError("Scheduler", $"ComboStep threw: {ex.Message}");
                    RecordFail(candidate, "ComboStep threw");
                    continue;
                }
                if (!stepOk)
                {
                    RecordFail(candidate, "ComboStep");
                    continue;
                }
            }

            // The repeat-GCD guard exempts global-recast repeats in the queue window, so it cannot catch this.
            if (!isOgcd && candidate.Behavior.BlockImmediateRepeat
                && _actionService.WasLastGcd(effective.ActionId))
            {
                RecordFail(candidate, "GaugeSpentRepeat (just fired — gauge read is stale)");
                continue;
            }

            if (candidate.Behavior.AdjustedActionProbe is { } probeId)
            {
                var adjusted = _actionService.GetAdjustedActionId(probeId);
                if (adjusted != effective.ActionId)
                {
                    RecordFail(candidate, $"AdjustedActionProbe (expected {effective.ActionId}, got {adjusted})");
                    continue;
                }
            }

            // TargetId 0 means self or ground targeted: no target checks.
            Vector3? targetPosition = null;
            if (candidate.TargetId != 0 && ctx.ObjectTable is { } objectTable)
            {
                var target = objectTable.SearchById(candidate.TargetId);
                if (target is null)
                {
                    RecordFail(candidate, "Target missing");
                    continue;
                }

                // Dead targets linger in the object table briefly; submitting at one toasts "Invalid target."
                if (target.IsDead && !effective.CanTargetDead)
                {
                    RecordFail(candidate, "Target dead");
                    continue;
                }

                // An out-of-range submit toasts on every attempt, so fail it here and let the ranged
                // fallback win. The 0.5y flex lets near-range submits queue while the approach closes.
                if (effective.Range > 0f)
                {
                    var dist = Vector3.Distance(ctx.Player.Position, target.Position)
                               - target.HitboxRadius - ctx.Player.HitboxRadius;
                    if (dist > effective.Range + 0.5f)
                    {
                        RecordFail(candidate, $"OutOfRange ({dist:F0}y > {effective.Range:F0}y)");
                        continue;
                    }
                }

                targetPosition = target.Position;
            }

            // No cooldown pre-check for plain GCDs: on the global recast group GetCurrentCharges reads 0
            // during the roll and would reject valid queue-window submits. UseAction handles those.
            if (candidate.Behavior.ChargeHold is { } hold)
            {
                var holdChargeId = candidate.Behavior.ChargeSource ?? effective.ActionId;
                var charges = _actionService.GetCurrentCharges(holdChargeId);
                if (charges == 0)
                {
                    RecordFail(candidate, $"Cooldown (no charges on {holdChargeId})");
                    continue;
                }

                bool inBurst;
                try { inBurst = hold.InBurst(ctx); }
                catch (Exception ex)
                {
                    _errorMetrics?.RecordError("Scheduler", $"ChargeHold.InBurst threw: {ex.Message}");
                    RecordFail(candidate, "ChargeHold threw");
                    continue;
                }

                if (!inBurst && charges <= hold.HoldCharges)
                {
                    RecordFail(candidate, $"ChargeHold (reserve {hold.HoldCharges} for burst)");
                    continue;
                }
            }
            else if (candidate.Behavior.ChargeSource is { } chargeId)
            {
                if (_actionService.GetCurrentCharges(chargeId) == 0)
                {
                    RecordFail(candidate, $"Cooldown (no charges on {chargeId})");
                    continue;
                }
            }
            else if (isOgcd && !_actionService.IsActionReady(effective.ActionId))
            {
                var remaining = _actionService.GetCooldownRemaining(effective.ActionId);
                RecordFail(candidate, $"Cooldown {remaining:F1}s");
                continue;
            }

            // Area attack that would also hit a mob in no fight. Checked here because attacks that splash
            // without an enemy count first (Hammer Stamp, Phlegma, Ruin IV) are missed by the jobs' checks.
            if (targetPosition is { } aim && _configuration.Targeting.AvoidSplashOnIdleEnemies
                && ctx.TargetingService is { } splashTargeting)
            {
                var splash = _actionService.GetSplashShape(_actionService.GetAdjustedActionId(effective.ActionId));
                if (splashTargeting.SplashWouldPullIdleEnemy(splash, aim, candidate.TargetId, ctx.Player))
                {
                    RecordFail(candidate, "Splash would pull an idle mob");
                    continue;
                }
            }

            if (candidate.Behavior.MechanicGate && effective.CastTime > 0f && _timelineService is not null)
            {
                if (MechanicCastGate.ShouldBlock(ctx, effective.CastTime))
                {
                    RecordFail(candidate, "Mechanic");
                    continue;
                }
            }

            // GCD only, and skipped in the queue window: GetActionStatus reads 583 while the GCD rolls
            // but UseAction still accepts the queued submit. Raw-dispatch candidates bypass it.
            if (!isOgcd && candidate.Behavior.ReplacementBaseId is null)
            {
                var gcdRemaining = _actionService.GcdRemaining;
                var inQueueWindow = gcdRemaining > 0f && gcdRemaining <= FFXIVTimings.QueueWindow;
                if (!inQueueWindow)
                {
                    var adjustedId = _actionService.GetAdjustedActionId(effective.ActionId);
                    if (!_actionService.CanExecuteActionId(adjustedId))
                    {
                        var code = _actionService.GetActionStatusCode(adjustedId, candidate.TargetId);
                        if (code == 566)
                            _actionService.NotifyFacingRejection(candidate.TargetId); // re-face now, or every candidate starves
                        RecordFail(candidate, $"ActionStatus {code}{DescribeStatusCode(code)}");
                        continue;
                    }
                }
            }

            bool dispatched;
            if (candidate.GroundPosition is { } position)
            {
                dispatched = _actionService.ExecuteGroundTargetedOgcd(effective, position);
            }
            else if (candidate.Behavior.ReplacementBaseId is { } rawId)
            {
                dispatched = isOgcd
                    ? _actionService.ExecuteOgcdRaw(effective, rawId, candidate.TargetId)
                    : _actionService.ExecuteGcdRaw(effective, rawId, candidate.TargetId);
            }
            else if (effective.CanTargetDead && TargetingService is { } targeting && candidate.TargetId != 0)
            {
                // The corpse is the hard target for this submit only; the restore leaves a target changed mid-swap alone.
                var previousHardTarget = targeting.SwapHardTargetForSubmit(candidate.TargetId);
                _actionService.FaceTarget(candidate.TargetId);
                try
                {
                    dispatched = isOgcd
                        ? _actionService.ExecuteOgcd(effective, candidate.TargetId)
                        : _actionService.ExecuteGcd(effective, candidate.TargetId);
                }
                finally
                {
                    targeting.RestoreHardTargetAfterSubmit(previousHardTarget, candidate.TargetId);
                }
            }
            else
            {
                dispatched = isOgcd
                    ? _actionService.ExecuteOgcd(effective, candidate.TargetId)
                    : _actionService.ExecuteGcd(effective, candidate.TargetId);
            }

            if (dispatched)
            {
                candidate.OnDispatched?.Invoke(ctx);
                return new SchedulerDispatchResult
                {
                    Dispatched = true,
                    Winner = candidate.Behavior,
                    GateFailReasons = _lastFailReasons.ToArray(),
                };
            }

            var rejectReason = DescribeReject(candidate, effective, ctx, isOgcd);
            if (rejectReason.Contains("facing", StringComparison.OrdinalIgnoreCase))
                _actionService.NotifyFacingRejection(candidate.TargetId);
            RecordFail(candidate, rejectReason);
        }

        return new SchedulerDispatchResult
        {
            Dispatched = false,
            Winner = null,
            GateFailReasons = _lastFailReasons.ToArray(),
        };
    }

    private void RecordFail(in AbilityCandidate candidate, string reason)
    {
        if (_lastFailReasons.Count >= 16) return;
        _lastFailReasons.Add($"{candidate.Behavior.Action.Name}: {reason}");
    }

    /// <summary>Labels for GetActionStatus codes (LogMessage ids).</summary>
    private static string DescribeStatusCode(uint code) => code switch
    {
        562 => " (out of range)",
        563 => " (no line of sight)",
        565 => " (not unlocked)",
        566 => " (facing)",
        572 => " (requirements not met — \"Cannot use yet\")",
        574 => " (wrong job / foreign id)",
        582 => " (not ready / duplicate)",
        583 => " (GCD rolling)",
        _ => "",
    };

    /// <summary>Explains why UseAction refused a dispatch.</summary>
    private string DescribeReject(in AbilityCandidate candidate, ActionDefinition effective, IRotationContext ctx, bool isOgcd)
    {
        // ActionService's own guard reason, GCD only; null means the game refused.
        if (!isOgcd && _actionService.LastGcdRejectReason is { Length: > 0 } internalReason)
            return internalReason;

        if (candidate.TargetId != 0
            && ctx.ObjectTable.SearchById(candidate.TargetId) is { } target
            && effective.Range > 0f)
        {
            var dist = Vector3.Distance(ctx.Player.Position, target.Position)
                       - target.HitboxRadius - ctx.Player.HitboxRadius;
            if (dist > effective.Range + 0.5f)
                return $"out of range ({dist:F0}y > {effective.Range:F0}y)";
        }

        var adjustedId = _actionService.GetAdjustedActionId(effective.ActionId);

        // The target-less query reads 0 for facing, range and line of sight, so pass the target.
        var status = candidate.TargetId != 0
            ? _actionService.GetActionStatusCode(adjustedId, candidate.TargetId)
            : _actionService.GetActionStatusCode(adjustedId);

        var mapped = DescribeActionStatusCode(status);
        if (mapped is not null)
            return mapped;
        if (status != 0)
            return $"rejected (game status {status})";

        return "rejected (line-of-sight / facing / moving?)";
    }

    /// <summary>Null for codes without a label; the caller prints the raw code.</summary>
    private static string? DescribeActionStatusCode(uint status) => status switch
    {
        0 => null,
        565 => "not unlocked",
        566 => "not facing target",
        562 => "out of range",
        563 => "target not in line of sight",
        _ => null,
    };

    private ActionDefinition ResolveLevelReplacement(AbilityBehavior behavior, byte playerLevel)
    {
        if (behavior.LevelReplacements is null)
            return behavior.Action;

        var current = behavior.Action;
        byte bestLevel = 0;
        foreach (var (level, replacement) in behavior.LevelReplacements)
        {
            if (playerLevel >= level && level >= bestLevel
                && ActionAvailability.MeetsLevelAndLearned(playerLevel, _actionService, replacement))
            {
                current = replacement;
                bestLevel = level;
            }
        }

        return current;
    }
}

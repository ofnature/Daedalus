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

/// <summary>
/// Per-rotation, per-frame priority scheduler. Modules push candidates into
/// the GCD and oGCD queues during <c>CollectCandidates</c>; the scheduler
/// dispatches the best-fit candidate per queue in priority order.
/// </summary>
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

    /// <summary>
    /// Optional, healers only: lets a CanTargetDead submit momentarily hard-target its corpse so
    /// the client's auto-face works — proven necessary on the phantom raise, where rotation
    /// writes alone lost the race to the job's own auto-face every frame.
    /// </summary>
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
        // Duplicate GCD guard: during one scheduler cycle, keep only one
        // candidate per action id to avoid queue flooding (e.g. repeated V3 pushes).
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

    /// <summary>
    /// Push a ground-targeted oGCD candidate. Dispatch routes through
    /// <c>ExecuteGroundTargetedOgcd(action, position)</c>. Used for healer
    /// abilities like Asylum, Liturgy of the Bell, and Earthly Star.
    /// </summary>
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

    /// <summary>
    /// Dispatches the highest-priority oGCD candidate at or below <paramref name="maxPriority"/>.
    /// Used for pre-pull Kardia (priority 0) while out of combat.
    /// </summary>
    public SchedulerDispatchResult DispatchOgcd(IRotationContext ctx, int maxPriority)
        => Dispatch(_ogcdQueue, ctx, isOgcd: true, maxPriority: maxPriority);

    /// <summary>Test-only inspection of the GCD queue contents.</summary>
    internal IReadOnlyList<AbilityCandidate> InspectGcdQueue() => _gcdQueue;

    /// <summary>Test-only inspection of the oGCD queue contents.</summary>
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

            // Gate: level
            if (ctx.Player.Level < effective.MinLevel)
            {
                RecordFail(candidate, $"Level<{effective.MinLevel}");
                continue;
            }

            // Gate: job quest / unlock (status 565)
            if (!_actionService.IsActionLearned(effective.ActionId))
            {
                RecordFail(candidate, "NotLearned");
                continue;
            }

            // Gate: toggle
            if (candidate.Behavior.Toggle is { } toggle && !toggle(_configuration))
            {
                RecordFail(candidate, "Toggle");
                continue;
            }

            // Gate: proc buff
            if (candidate.Behavior.ProcBuff is { } procId && !_actionService.PlayerHasStatus(procId))
            {
                RecordFail(candidate, $"ProcBuff {procId}");
                continue;
            }

            // Gate: combo step (typed gauge predicate)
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

            // Gate: full-gauge spender repeat (see AbilityBehavior.BlockImmediateRepeat). The
            // repeat-GCD guard's queue-window exemption can't catch this — Iaijutsu sits on the
            // global recast, exactly the class the exemption exists for (Glare→Glare chains).
            if (!isOgcd && candidate.Behavior.BlockImmediateRepeat
                && _actionService.WasLastGcd(effective.ActionId))
            {
                RecordFail(candidate, "GaugeSpentRepeat (just fired — gauge read is stale)");
                continue;
            }

            // Gate: adjusted action probe
            if (candidate.Behavior.AdjustedActionProbe is { } probeId)
            {
                var adjusted = _actionService.GetAdjustedActionId(probeId);
                if (adjusted != effective.ActionId)
                {
                    RecordFail(candidate, $"AdjustedActionProbe (expected {effective.ActionId}, got {adjusted})");
                    continue;
                }
            }

            // Gate: target. Skipped when TargetId == 0 (self-targeted, ground-targeted, or intentional).
            Vector3? targetPosition = null;
            if (candidate.TargetId != 0 && ctx.ObjectTable is { } objectTable)
            {
                var target = objectTable.SearchById(candidate.TargetId);
                if (target is null)
                {
                    RecordFail(candidate, "Target missing");
                    continue;
                }

                // Dead targets linger in the object table for a beat — submitting at one gets the
                // client's "Invalid target." toast (trash-pack deaths mid-queue, field 2026-07-28).
                if (target.IsDead && !effective.CanTargetDead)
                {
                    RecordFail(candidate, "Target dead");
                    continue;
                }

                // Gate: range. A clearly-out-of-range submit is refused by the client with a
                // "Target is not in range." toast on EVERY attempt (field 2026-07-28: SAM at
                // range toasted each cycle before falling through to Enpi). Fail it here so
                // the in-range fallback (Enpi/Tomahawk/etc.) wins without asking the game.
                // Same math as DescribeReject, same +0.5y flex — near-range submits still go
                // through so the server-side queue fires them the instant the approach closes.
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

            // Gate: cooldown / charges
            //
            // ChargeSource: pre-check charges. Only failing when actually out of charges
            // (GetCurrentCharges is stable across the global GCD roll for charge-based actions).
            //
            // Non-charge oGCDs: pre-check via IsActionReady. oGCDs have their own cooldown
            // groups separate from the global GCD (group 57), so GetCurrentCharges reflects
            // only the oGCD's own state.
            //
            // Non-charge GCDs: skip the pre-check. For plain GCDs on the global recast group,
            // GetCurrentCharges returns 0 during the GCD roll — that would incorrectly reject
            // valid queue-window dispatches (the server-side action queue accepts UseAction
            // in the last ~0.5s of the GCD and fires the action on rollover). ExecuteGcd
            // delegates to UseAction which handles the queue window correctly; if the GCD
            // is on its own independent cooldown (Sonic Break, Gnashing Fang, etc.) UseAction
            // returns false and we fall through to DispatchRejected at the bottom of the loop.
            if (candidate.Behavior.ChargeHold is { } hold)
            {
                // P5 charge-hold: reserve charges for the burst window so a multi-charge oGCD
                // never dumps its last charge off-burst (RSR usedUp semantics).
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

            // Gate: an area attack that would also hit a mob in no fight at all (opt-in, IdleSplashPolicy).
            // Here rather than in each job: the attacks that splash without counting enemies first
            // (Hammer Stamp, Mog of the Ages, Phlegma, Ruin IV) are the ones the count checks never see.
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

            // Gate: mechanic
            if (candidate.Behavior.MechanicGate && effective.CastTime > 0f && _timelineService is not null)
            {
                if (MechanicCastGate.ShouldBlock(ctx, effective.CastTime))
                {
                    RecordFail(candidate, "Mechanic");
                    continue;
                }
            }

            // Gate: action-manager status (RSR ActionManagerStatusValid parity).
            // GCD path only. Skipped during the queue window: GetActionStatus returns 583 while
            // the global GCD rolls, but UseAction still accepts queue submission (see ExecuteGcd).
            // Skipped for ReplacementBaseId / ExecuteGcdRaw paths that intentionally bypass status.
            if (!isOgcd && candidate.Behavior.ReplacementBaseId is null)
            {
                var gcdRemaining = _actionService.GcdRemaining;
                var inQueueWindow = gcdRemaining > 0f && gcdRemaining <= FFXIVTimings.QueueWindow;
                if (!inQueueWindow)
                {
                    var adjustedId = _actionService.GetAdjustedActionId(effective.ActionId);
                    if (!_actionService.CanExecuteActionId(adjustedId))
                    {
                        // Include the raw LogMessage code (target-evaluated) — "ActionStatus"
                        // alone cost a field session guessing mechanic-lockout vs real bug
                        // (Lugae's toad phase reads identically to a targeting failure without it).
                        var code = _actionService.GetActionStatusCode(adjustedId, candidate.TargetId);
                        if (code == 566)
                            _actionService.NotifyFacingRejection(candidate.TargetId); // re-face NOW, or every candidate starves
                        RecordFail(candidate, $"ActionStatus {code}{DescribeStatusCode(code)}");
                        continue;
                    }
                }
            }

            bool dispatched;
            if (candidate.GroundPosition is { } position)
            {
                // Ground-targeted dispatch (oGCD only). Asylum, Liturgy of the Bell,
                // Earthly Star, Sacred Soil, etc.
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
                // Swap-fire-restore: the corpse becomes the hard target for exactly this submit,
                // because auto-face obeys the hard target and nothing else. Restored before the
                // job's modules can observe it; refuses to clobber a target changed mid-swap.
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

    /// <summary>Human label for the GetActionStatus codes we've field-decoded (LogMessage ids).</summary>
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

    /// <summary>
    /// Explains why the game's UseAction refused a dispatch (the generic "DispatchRejected"). Checks
    /// range first (computable), then the raw GetActionStatus code; if the action is in range and the
    /// status is clear, the rejection is a transient execution-time refusal (line of sight / facing /
    /// movement) — common while AutoDuty runs the character around corners.
    /// </summary>
    private string DescribeReject(in AbilityCandidate candidate, ActionDefinition effective, IRotationContext ctx, bool isOgcd)
    {
        // Internal ActionService guard (repeat-GCD / submit latch / charge / backoff) — the accurate
        // reason. GCD path only; null means the game refused (enriched below).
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

        // Query the status WITH the target so target-dependent refusals (facing / range / line of sight)
        // resolve to a real code instead of the generic guess. The target-less query reports 0 for those
        // because it has nothing to check against — which is how a stuck dispatch read as "?" before.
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

    /// <summary>
    /// Maps the FFXIV GetActionStatus LogMessage codes we recognize to a human reason. Returns null for
    /// codes we don't have a confident label for (the caller prints the raw code instead).
    /// </summary>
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

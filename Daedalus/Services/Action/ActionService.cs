using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Daedalus.Data;
using Daedalus.Models;
using Daedalus.Models.Action;

namespace Daedalus.Services.Action;

public enum GcdState
{
    Ready,
    Rolling,
    WeaveWindow,
    Casting,
    AnimationLock
}

/// <summary>Executes the best action each frame; nothing is queued here.</summary>
public sealed unsafe class ActionService : IActionService
{
    private readonly IActionTracker _actionTracker;
    private readonly IErrorMetricsService? _errorMetrics;
    private readonly IObjectTable? _objectTable;
    private readonly IDataManager? _dataManager;
    private readonly WeaveOptimizer _weaveOptimizer;

    private float _lastGcdTotal;
    private float _lastGcdElapsed;

    // Group 57 reports a 0 total while the GCD is ready, which is when modules evaluate the next cast.
    private float _lastKnownGcdTotal = 2.5f;
    private float _lastAnimationLock;
    private bool _lastIsCasting;
    // A hard cast was seen this GCD cycle; marks the post-cast tail where casters get a weave slot.
    private bool _castSeenThisCycle;

    private ActionDefinition? _lastExecutedAction;
    private DateTime _lastExecuteTime;
    private string? _lastGcdRejectReason;

    private readonly Daedalus.Services.Debug.DebugLogService? _debugLog;
    private string _lastSubmittedActionName = "";

    // The game queues submits and only the last one per GCD window fires, so the last submit is held here
    // and logged to the ActionTracker only when a new GCD really fires.
    private bool _hasPendingGcdLog;
    private uint _pendingGcdLogActionId;
    private ulong _pendingGcdLogTargetId;
    private float _pendingGcdLogDuration;
    private float _pendingGcdLogAoeRadius;

    private readonly ActionHistory _history = new();

    private int _ogcdsUsedThisCycle;
    private float _prevGcdRemaining;
    private float _prevRecastElapsed;

    // Stops UseAction every frame while GcdRemaining stays 0 after a submit, before group 57 activates.
    private bool _gcdSubmittedThisCycle;
    private readonly GcdRecastCycleTracker _recastCycle = new();
    // Adjusted GCD id accepted this group-57 cycle; blocks a duplicate UseAction (e.g. Phlegma III double-feed)
    // if the submit guard flaps in the queue window. Cleared on rollover.
    private uint _blockedRepeatGcdDispatchId;
    // Blocks an instant oGCD dispatched during CollectCandidates (SGE Eukrasia) until the game's cooldown catches up.
    private uint _blockedRepeatOgcdId;
    private DateTime _blockedRepeatOgcdUntil = DateTime.MinValue;
    private DateTime _lastChargeBasedGcdSubmitUtc = DateTime.MinValue;
    private DateTime _nextGcdAttemptAllowed = DateTime.MinValue;
    // Last GCD submitted (adjusted id and target), to explain and face-recover a submit that never commits.
    private uint _lastSubmittedDispatchId;
    private ulong _lastSubmittedTargetId;
    // GetActionStatus LogMessage: target not within the facing cone.
    private const uint StatusNotFacing = 566;

    private const double UncommittedSubmitStaleSeconds = 0.5;
    private const double PartialRecastStaleSeconds = 1.5;
    private const double FailedSubmitBackoffSeconds = 0.1;

    /// <summary>
    /// Uptime credit floor for sub-1s GCDs (NIN mudra signs): animation lock and latency hold the real cadence
    /// near 0.75s whatever the 0.5s recast says.
    /// </summary>
    private const float ShortGcdEffectiveCadenceSeconds = 0.75f;

    /// <summary>
    /// How long the GCD may sit idle before the weave window opens anyway, so oGCDs such as Lucid Dreaming still
    /// fire when no GCD is castable (BLM out of MP).
    /// </summary>
    private const double GcdStallWeaveSeconds = 1.5;

    /// <summary>
    /// How long the GCD may read Ready with an uncommitted submit before the queued action counts as dropped at
    /// fire time and is requeued. A committed queue submit starts its recast within 1-2 frames of rollover.
    /// </summary>
    private const double ReadyUncommittedGraceSeconds = 0.15;

    /// <summary>
    /// Commit grace for cast-time GCDs: a queued cast needs a server round-trip before its recast starts, so the
    /// instant grace reported casts that were committing as dropped.
    /// </summary>
    private const double CastCommitGraceSeconds = 0.6;

    private bool _lastSubmittedIsCast;
    private DateTime _readyUncommittedSinceUtc = DateTime.MinValue;

    public GcdState CurrentGcdState { get; private set; } = GcdState.Ready;

    public float GcdRemaining => Math.Max(0, _lastGcdTotal - _lastGcdElapsed);

    /// <summary>Group 57 total; the last rolling value while ready, 2.5s before the first GCD.</summary>
    public float GcdDuration => _lastKnownGcdTotal;

    public string? LastGcdRejectReason => _lastGcdRejectReason;

    public double SecondsSinceLastAction =>
        _lastExecuteTime == default ? double.MaxValue : (DateTime.UtcNow - _lastExecuteTime).TotalSeconds;

    public float AnimationLockRemaining => Math.Max(0, _lastAnimationLock);

    public bool IsCasting => _lastIsCasting;

    /// <summary>
    /// Also true in the queue window (last <see cref="FFXIVTimings.QueueWindow"/>s), so the next GCD goes into the
    /// server-side queue instead of costing a round-trip.
    /// </summary>
    public bool CanExecuteGcd => CurrentGcdState == GcdState.Ready;

    public bool CanExecuteOgcd => IsInWeaveWindow();

    public Func<ulong, bool>? KardiaRecastGuard { get; set; }

    public Action<ulong>? FaceTargetOnStuck { get; set; }

    public Func<ulong>? HardTargetIdProvider { get; set; }

    public ActionDefinition? LastExecutedAction => _lastExecutedAction;

    public uint LastOgcdId => _history.LastOgcdId;

    public bool WasLastGcd(uint actionId) => _history.WasLastGcd(actionId);

    public bool WasLastOgcd(uint actionId) => _history.WasLastOgcd(actionId);

    public bool WasLastAction(uint actionId) => _history.WasLastAction(actionId);

    public void RecordActionExecuted(uint actionId) => _history.RecordAction(actionId);

    public void RecordGcdExecuted(uint actionId) => _history.RecordGcd(actionId);

    public void NotifyActionExecuted(ActionDefinition action, uint recordActionId = 0)
    {
        var historyId = recordActionId != 0 ? recordActionId : action.ActionId;

        _lastExecutedAction = action;
        _lastExecuteTime = DateTime.UtcNow;

        if (action.IsGCD)
        {
            _history.RecordGcd(historyId);
            _gcdSubmittedThisCycle = true;
            var dispatchId = recordActionId != 0 ? recordActionId : action.ActionId;
            _blockedRepeatGcdDispatchId = dispatchId;
            RecordChargeBasedGcdSubmit(dispatchId);

            // Raw dispatches (Hermes mudra, ninjutsu, TCJ) bypass ExecuteGcd but still use the GCD.
            var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
            if (actionManager is not null)
            {
                var recastActionId = recordActionId != 0 ? recordActionId : action.ActionId;
                var gcdDuration = actionManager->GetRecastTime(ActionType.Action, recastActionId);
                if (gcdDuration > 0f && gcdDuration < 1f)
                    gcdDuration = Math.Max(gcdDuration, ShortGcdEffectiveCadenceSeconds);
                _actionTracker.LogGcdCast(gcdDuration);
            }
        }
        else
        {
            _history.RecordOgcd(historyId);
        }

        _actionTracker.LogAttempt(action.ActionId, null, null, ActionResult.Success, 0);
        RaiseActionExecuted(action);
    }

    /// <summary>Raised after a successful action; feeds the action feed overlay.</summary>
    public event Action<ActionExecutedEvent>? ActionExecuted;

    public IWeaveOptimizer WeaveOptimizer => _weaveOptimizer;

    public ActionService(
        IActionTracker actionTracker,
        IErrorMetricsService? errorMetrics = null,
        IObjectTable? objectTable = null,
        IDataManager? dataManager = null,
        Daedalus.Services.Debug.DebugLogService? debugLog = null)
    {
        _actionTracker = actionTracker;
        _errorMetrics = errorMetrics;
        _objectTable = objectTable;
        _dataManager = dataManager;
        _debugLog = debugLog;
        _weaveOptimizer = new WeaveOptimizer();
    }

    /// <summary>Called every frame.</summary>
    public void Update(bool isCasting)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return;

        _lastIsCasting = isCasting;
        if (isCasting)
            _castSeenThisCycle = true;
        UpdateGcdState(actionManager);

        _weaveOptimizer.Update(GcdRemaining, _lastGcdTotal, AnimationLockRemaining, _ogcdsUsedThisCycle);
    }

    private void UpdateGcdState(ActionManager* actionManager)
    {
        // Recast group 57 (0-indexed) is the global GCD for every job.
        var recastDetail = actionManager->GetRecastGroupDetail(57);
        var recastActive = recastDetail is not null && recastDetail->IsActive;

        // The submit guard carries "next GCD already queued" into the new cycle; it is released at about 85%,
        // or by the stale-guard timeouts below if the queued action never committed.
        var transition = _recastCycle.Observe(
            recastActive,
            recastActive ? recastDetail->Elapsed : 0f,
            recastActive ? recastDetail->Total : 0f,
            _gcdSubmittedThisCycle,
            out var releaseGuard);

        if (recastActive && _gcdSubmittedThisCycle)
            _readyUncommittedSinceUtc = DateTime.MinValue;

        if (releaseGuard)
            _gcdSubmittedThisCycle = false;

        if (transition != GcdRecastTransition.None)
        {
            if (!_gcdSubmittedThisCycle
                && (DateTime.UtcNow - _lastExecuteTime).TotalSeconds > 0.5)
            {
                _blockedRepeatGcdDispatchId = 0;
            }
            _lastChargeBasedGcdSubmitUtc = DateTime.MinValue;
        }

        var secondsSinceSubmit = (DateTime.UtcNow - _lastExecuteTime).TotalSeconds;

        // Stale guard: the submit was accepted but nothing is in flight, either because the recast never started
        // (queued action refused at fire time) or because it ended with the latch still set. Neither the 85%
        // release nor the partial-recast guard clears the second case, so without !recastActive it latches
        // forever. Cast submits get the extra commit grace.
        if (_gcdSubmittedThisCycle && (!_recastCycle.RecastSeenSinceSubmit || !recastActive)
            && secondsSinceSubmit > UncommittedSubmitStaleSeconds
                                    + (_lastSubmittedIsCast ? CastCommitGraceSeconds : 0d))
        {
            _gcdSubmittedThisCycle = false;
            _nextGcdAttemptAllowed = DateTime.UtcNow.AddSeconds(FailedSubmitBackoffSeconds);
            ReportDroppedQueuedGcd();
        }

        // Stale guard: a recast blip without a full roll.
        if (_gcdSubmittedThisCycle && _recastCycle.RecastSeenSinceSubmit && !_recastCycle.HasCompletedSubmittedRecast
            && secondsSinceSubmit > PartialRecastStaleSeconds)
        {
            _gcdSubmittedThisCycle = false;
            _nextGcdAttemptAllowed = DateTime.UtcNow.AddSeconds(FailedSubmitBackoffSeconds);
        }

        _lastAnimationLock = actionManager->AnimationLock;

        if (recastActive)
        {
            _lastGcdTotal = recastDetail->Total;
            _lastGcdElapsed = recastDetail->Elapsed;
            if (_lastGcdTotal > 0)
                _lastKnownGcdTotal = _lastGcdTotal;
        }
        else
        {
            _lastGcdTotal = 0;
            _lastGcdElapsed = 0;
        }

        // A GCD fired through the queue window: GcdRemaining jumped up and Elapsed restarted. This resets the
        // weave count (or it builds up across queued GCDs such as Heat Blast) and is when a queued GCD commits,
        // so the deferred log is flushed. The Elapsed restart is required because Total/Elapsed jitter can
        // raise GcdRemaining without a new cast.
        var recastElapsedNow = recastActive ? recastDetail->Elapsed : 0f;
        var recastRestarted = recastActive
            && (_prevRecastElapsed <= 0f || recastElapsedNow < _prevRecastElapsed - 0.05f);
        if (GcdRemaining > _prevGcdRemaining + 0.3f && recastRestarted)
        {
            _ogcdsUsedThisCycle = 0;
            _castSeenThisCycle = false;
            FlushPendingGcdLog();
        }
        _prevGcdRemaining = GcdRemaining;
        _prevRecastElapsed = recastElapsedNow;

        if (_lastIsCasting)
        {
            CurrentGcdState = GcdState.Casting;
        }
        else if (_lastAnimationLock > FFXIVConstants.WeaveWindowBuffer)
        {
            CurrentGcdState = GcdState.AnimationLock;
        }
        else if (GcdRemaining <= 0)
        {
            CurrentGcdState = GcdState.Ready;
            _ogcdsUsedThisCycle = 0;
            // A submit that was accepted but has no recast yet keeps the latch for a short grace from the
            // first Ready frame; clearing it every frame re-submits about 5 times a second. Past the grace
            // the game dropped the queued action at fire time.
            var submitUncommitted = _gcdSubmittedThisCycle && !_recastCycle.RecastSeenSinceSubmit;
            if (submitUncommitted)
            {
                if (_readyUncommittedSinceUtc == DateTime.MinValue)
                    _readyUncommittedSinceUtc = DateTime.UtcNow;

                var commitGrace = _lastSubmittedIsCast ? CastCommitGraceSeconds : ReadyUncommittedGraceSeconds;
                if ((DateTime.UtcNow - _readyUncommittedSinceUtc).TotalSeconds > commitGrace)
                {
                    _gcdSubmittedThisCycle = false;
                    _nextGcdAttemptAllowed = DateTime.UtcNow.AddSeconds(FailedSubmitBackoffSeconds);
                    _readyUncommittedSinceUtc = DateTime.MinValue;
                    // The queued submit never fired, so its pending log entry is dropped.
                    _hasPendingGcdLog = false;
                    ReportDroppedQueuedGcd();
                }
            }
            else
            {
                _readyUncommittedSinceUtc = DateTime.MinValue;
                _gcdSubmittedThisCycle = false;

                // Idle with a pending entry never declared dropped: it really cast. Flush it now, or the next
                // submit overwrites it under another name; the rollover resets the seen flag the overwrite gate uses.
                if (_hasPendingGcdLog)
                    FlushPendingGcdLog();
            }
            // Also released here, not only on the rollover frame: if that clear was missed and no further GCD
            // fires, the rollover never recurs and the block deadlocks the rotation.
            _blockedRepeatGcdDispatchId = 0;
        }
        else if (GcdRemaining <= FFXIVTimings.QueueWindow)
        {
            CurrentGcdState = GcdState.Ready;
        }
        else if (IsInWeaveWindow())
        {
            CurrentGcdState = GcdState.WeaveWindow;
        }
        else
        {
            CurrentGcdState = GcdState.Rolling;
        }
    }

    public bool ExecuteGcd(ActionDefinition action, ulong targetId)
    {
        if (!action.IsGCD)
            return false;
        _lastGcdRejectReason = null;

        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
        {
            _lastGcdRejectReason = "action manager unavailable";
            return false;
        }

        if (_gcdSubmittedThisCycle)
        {
            _lastGcdRejectReason = "already submitted this GCD cycle";
            return false;
        }

        // The last submit at this target failed facing. The rotation is written just before our own submit, the
        // one moment movement cannot overwrite it; never during a look-away mechanic.
        if (_faceRetryTargetId != 0 && _faceRetryTargetId == targetId)
        {
            if (!Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.IsLookAwayMechanicActive(_objectTable))
                FaceTargetDirectly(targetId);
            _faceRetryTargetId = 0;
        }

        var dispatchId = actionManager->GetAdjustedActionId(action.ActionId);
        if (ShouldBlockRepeatGcd(dispatchId, actionManager))
        {
            _lastGcdRejectReason = "repeat-GCD guard (awaiting recast roll-over)";
            return false;
        }

        if (IsChargeBasedGcd(action.ActionId, actionManager) && IsChargeBasedGcdSubmitBlocked())
        {
            _lastGcdRejectReason = "charge-GCD submit guard";
            return false;
        }

        if (DateTime.UtcNow < _nextGcdAttemptAllowed)
        {
            _lastGcdRejectReason = "submit backoff (recent failed submit)";
            return false;
        }

        // No GetActionStatus pre-check: while the GCD rolls it returns 583 ("not ready"), yet UseAction accepts
        // the call in the last ~0.5s and queues it for rollover.
        var result = actionManager->UseAction(ActionType.Action, dispatchId, targetId);
        if (!result)
        {
            _lastGcdRejectReason = null; // the scheduler adds range/status/LoS
            TryFaceRecovery(dispatchId, targetId);

            // Without a backoff a standing refusal such as out of range re-submits every frame; it also gives
            // the face recovery a few frames to land.
            _nextGcdAttemptAllowed = DateTime.UtcNow.AddSeconds(FailedSubmitBackoffSeconds);

            LogCastRefusal(action.Name, dispatchId, targetId, submittedNotCast: false);
        }

        if (result)
        {
            _gcdSubmittedThisCycle = true;
            _lastSubmittedDispatchId = dispatchId;
            _lastSubmittedTargetId = targetId;
            _lastSubmittedActionName = action.Name;
            _lastSubmittedIsCast = action.CastTime > 0f;
            _blockedRepeatGcdDispatchId = dispatchId;
            RecordChargeBasedGcdSubmit(dispatchId);
            _recastCycle.OnSubmit();
            _readyUncommittedSinceUtc = DateTime.MinValue;

            _lastExecutedAction = action;
            _lastExecuteTime = DateTime.UtcNow;
            _history.RecordGcd(action.ActionId);

            // The log waits for commit. If the pending cast's recast already started, it really fired: flush it
            // before it is overwritten under this submit's name.
            if (_hasPendingGcdLog && _recastCycle.RecastSeenSinceSubmit)
                FlushPendingGcdLog();
            _pendingGcdLogActionId = action.ActionId;
            _pendingGcdLogTargetId = targetId;
            _pendingGcdLogDuration = actionManager->GetRecastTime(ActionType.Action, dispatchId);
            _pendingGcdLogAoeRadius = action.Radius;
            _hasPendingGcdLog = true;
            RaiseActionExecuted(action);
        }

        return result;
    }

    public bool ExecuteOgcd(ActionDefinition action, ulong targetId)
    {
        if (!action.IsOGCD)
            return false;

        if (action.ActionId == ActionIds.Kardia
            && KardiaRecastGuard?.Invoke(targetId) == true)
        {
            return false;
        }

        if (action.ActionId == _blockedRepeatOgcdId && DateTime.UtcNow < _blockedRepeatOgcdUntil)
        {
            // Charge-based oGCDs re-fire the same id back to back (BLU Surpanakha); the charge count guards those.
            if (GetMaxCharges(action.ActionId, 0) <= 1 || GetCurrentCharges(action.ActionId) == 0)
                return false;
        }

        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return false;

        if (actionManager->GetActionStatus(ActionType.Action, action.ActionId) != 0)
            return false;

        var result = actionManager->UseAction(ActionType.Action, action.ActionId, targetId);
        if (!result)
            LogCastRefusal(action.Name, action.ActionId, targetId, submittedNotCast: false);

        if (result)
        {
            _lastExecutedAction = action;
            _lastExecuteTime = DateTime.UtcNow;
            _history.RecordOgcd(action.ActionId);
            _ogcdsUsedThisCycle++;
            _blockedRepeatOgcdId = action.ActionId;
            _blockedRepeatOgcdUntil = DateTime.UtcNow.AddSeconds(1.0);
            var (oName, oHp) = ResolveTargetInfo(targetId);
            _actionTracker.LogAttempt(action.ActionId, oName, oHp, ActionResult.Success, 0);
            RaiseActionExecuted(action);
        }

        return result;
    }

    public bool ExecuteGroundTargetedOgcd(ActionDefinition action, Vector3 targetPosition)
    {
        if (!action.IsOGCD)
            return false;

        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return false;

        if (actionManager->GetActionStatus(ActionType.Action, action.ActionId) != 0)
            return false;

        var result = actionManager->UseActionLocation(ActionType.Action, action.ActionId, 0xE0000000, &targetPosition);
        if (!result)
            LogCastRefusal(action.Name, action.ActionId, targetId: 0, submittedNotCast: false);

        if (result)
        {
            _lastExecutedAction = action;
            _lastExecuteTime = DateTime.UtcNow;
            _history.RecordOgcd(action.ActionId);
            _ogcdsUsedThisCycle++;
            _blockedRepeatOgcdId = action.ActionId;
            _blockedRepeatOgcdUntil = DateTime.UtcNow.AddSeconds(1.0);
            _actionTracker.LogAttempt(action.ActionId, null, null, ActionResult.Success, 0);
            RaiseActionExecuted(action);
        }

        return result;
    }

    public bool ExecuteDirectionalGcd(ActionDefinition action, ulong optimalTargetId)
    {
        return ExecuteGcd(action, optimalTargetId);
    }

    public bool ExecuteGcdRaw(ActionDefinition action, uint rawDispatchId, ulong targetId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return false;

        // Raw skips validation only; cycle accounting still applies.
        if (_gcdSubmittedThisCycle)
            return false;

        if (ShouldBlockRepeatGcd(rawDispatchId, actionManager))
            return false;

        if (IsChargeBasedGcd(action.ActionId, actionManager) && IsChargeBasedGcdSubmitBlocked())
            return false;

        if (DateTime.UtcNow < _nextGcdAttemptAllowed)
            return false;

        var result = actionManager->UseAction(ActionType.Action, rawDispatchId, targetId);
        if (!result)
            LogCastRefusal(action.Name, rawDispatchId, targetId, submittedNotCast: false);

        if (result)
        {
            _gcdSubmittedThisCycle = true;
            _lastSubmittedIsCast = action.CastTime > 0f;
            _blockedRepeatGcdDispatchId = actionManager->GetAdjustedActionId(rawDispatchId);
            RecordChargeBasedGcdSubmit(rawDispatchId);
            _recastCycle.OnSubmit();
            _readyUncommittedSinceUtc = DateTime.MinValue;

            _lastExecutedAction = action;
            _lastExecuteTime = DateTime.UtcNow;
            _history.RecordGcd(action.ActionId);

            _pendingGcdLogActionId = action.ActionId;
            _pendingGcdLogTargetId = targetId;
            _pendingGcdLogDuration = actionManager->GetRecastTime(ActionType.Action, rawDispatchId);
            _pendingGcdLogAoeRadius = action.Radius;
            _hasPendingGcdLog = true;
            RaiseActionExecuted(action);
        }

        return result;
    }

    public bool ExecuteOgcdRaw(ActionDefinition action, uint rawDispatchId, ulong targetId)
    {
        if (action.ActionId == _blockedRepeatOgcdId && DateTime.UtcNow < _blockedRepeatOgcdUntil)
            return false;

        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return false;

        // A refused UseAction here makes the client toast "cannot use action right now", so it is logged.
        var result = actionManager->UseAction(ActionType.Action, rawDispatchId, targetId);
        if (!result)
            LogCastRefusal(action.Name, rawDispatchId, targetId, submittedNotCast: false);

        if (result)
        {
            _lastExecutedAction = action;
            _lastExecuteTime = DateTime.UtcNow;
            _history.RecordOgcd(action.ActionId);
            _ogcdsUsedThisCycle++;
            _blockedRepeatOgcdId = action.ActionId;
            _blockedRepeatOgcdUntil = DateTime.UtcNow.AddSeconds(1.0);
            var (rwName, rwHp) = ResolveTargetInfo(targetId);
            _actionTracker.LogAttempt(action.ActionId, rwName, rwHp, ActionResult.Success, 0);
            RaiseActionExecuted(action);
        }

        return result;
    }

    public bool ExecuteItem(uint itemId, bool preferHq, ulong targetId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null) return false;

        var resolvedId = preferHq ? itemId + 1_000_000u : itemId;
        // extraParam 0xFFFF: the item "use any quality" value.
        return actionManager->UseAction(ActionType.Item, resolvedId, targetId, 0xFFFF);
    }

    private readonly System.Collections.Generic.Dictionary<uint, Daedalus.Services.Targeting.AreaSplash> _splashShapes = new();

    public Daedalus.Services.Targeting.AreaSplash GetSplashShape(uint actionId)
    {
        if (_splashShapes.TryGetValue(actionId, out var known))
            return known;

        var shape = default(Daedalus.Services.Targeting.AreaSplash);
        var row = _dataManager?.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(actionId);
        if (row is { } action && action.CanTargetHostile)
        {
            shape = Daedalus.Services.Targeting.AreaSplash.FromSheet(
                action.CastType, action.EffectRange, action.XAxisModifier);
        }

        _splashShapes[actionId] = shape;
        return shape;
    }

    public uint GetAdjustedActionId(uint baseActionId)
    {
        var am = SafeGameAccess.GetActionManager(_errorMetrics);
        if (am == null) return baseActionId;
        return am->GetAdjustedActionId(baseActionId);
    }

    /// <summary>
    /// Blocks the same GCD dispatch id twice in one cycle, unless the slot has combo-advanced (Total Eclipse to
    /// Prominence).
    /// </summary>
    private bool ShouldBlockRepeatGcd(uint useActionId, ActionManager* actionManager)
    {
        if (_blockedRepeatGcdDispatchId == 0 || useActionId != _blockedRepeatGcdDispatchId)
            return false;

        // In the queue window the same filler may be queued again (Glare after Glare); a second submit there
        // is still stopped by _gcdSubmittedThisCycle. Only GCDs with a short own recast qualify: a recast-group
        // GCD's cooldown starts only when the cast commits, so a same-id requeue would fire it twice.
        if (GcdRemaining > 0f && GcdRemaining <= FFXIVTimings.QueueWindow)
        {
            var ownRecast = actionManager->GetRecastTime(ActionType.Action, useActionId);
            if (ownRecast <= 5f)
                return false;
        }

        var slotAdjusted = actionManager->GetAdjustedActionId(useActionId);
        return slotAdjusted == useActionId;
    }

    /// <summary>Logs the committed GCD; called when a new GCD actually fires, not on submit.</summary>
    private void FlushPendingGcdLog()
    {
        if (!_hasPendingGcdLog)
            return;
        _hasPendingGcdLog = false;
        _actionTracker.LogGcdCast(_pendingGcdLogDuration);
        var (name, hp) = ResolveTargetInfo(_pendingGcdLogTargetId);
        var aoeCount = CountEnemiesNearTarget(_pendingGcdLogTargetId, _pendingGcdLogAoeRadius);
        _actionTracker.LogAttempt(_pendingGcdLogActionId, name, hp, ActionResult.Success, 0, aoeTargetCount: aoeCount);
    }

    private (string? name, uint? hp) ResolveTargetInfo(ulong targetId)
    {
        if (targetId == 0 || _objectTable == null)
            return (null, null);
        var obj = _objectTable.SearchById(targetId);
        if (obj is IBattleChara bc)
            return (bc.Name?.TextValue, bc.CurrentHp);
        return (obj?.Name?.TextValue, null);
    }

    /// <summary>
    /// Living hostile NPCs within <paramref name="radius"/> yalms of the target, for the action log. A circle, so
    /// cones and lines over-count. Null for radius 0 or an unknown target.
    /// </summary>
    private int? CountEnemiesNearTarget(ulong targetId, float radius)
    {
        if (radius <= 0f || targetId == 0 || _objectTable == null)
            return null;
        var center = _objectTable.SearchById(targetId);
        if (center == null)
            return null;

        var centerPos = center.Position;
        var radiusSq = radius * radius;
        var count = 0;
        foreach (var obj in _objectTable)
        {
            if (obj is not IBattleNpc npc) continue;
            if (!Daedalus.Services.Targeting.EnemyAttackability.IsHostileBattleNpcKind(npc)) continue;
            if (npc.CurrentHp == 0 || !npc.IsTargetable) continue;
            if (Vector3.DistanceSquared(npc.Position, centerPos) > radiusSq) continue;
            count++;
        }
        return count;
    }

    public bool PlayerHasStatus(uint statusId)
    {
        var player = _objectTable?.LocalPlayer;
        if (player?.StatusList == null) return false;
        foreach (var status in player.StatusList)
        {
            if (status != null && status.StatusId == statusId) return true;
        }
        return false;
    }

    /// <summary>The GCD queue window (last 0.5s) is kept for the next GCD's early submit.</summary>
    public bool IsInWeaveWindow()
    {
        var availableSlots = GetAvailableWeaveSlots();
        if (_lastIsCasting || AnimationLockRemaining >= FFXIVConstants.WeaveWindowBuffer)
            return false;
        if (availableSlots <= _ogcdsUsedThisCycle)
            return false;
        if (GcdRemaining > 0 && GcdRemaining <= FFXIVTimings.QueueWindow)
            return false;
        return true;
    }

    public bool IsSafeToWeave(float oGcdAnimationLock = FFXIVTimings.AnimationLockBase)
    {
        if (_lastIsCasting || AnimationLockRemaining > FFXIVConstants.WeaveWindowBuffer)
            return false;

        var requiredTime = oGcdAnimationLock + FFXIVTimings.ClipPreventionBuffer;
        return GcdRemaining >= requiredTime;
    }

    public bool WouldClipGcd(float oGcdAnimationLock = FFXIVTimings.AnimationLockBase)
    {
        if (GcdRemaining <= 0)
            return false;

        var animationEndTime = AnimationLockRemaining + oGcdAnimationLock;
        return animationEndTime > GcdRemaining;
    }

    public int OgcdsUsedThisCycle => _ogcdsUsedThisCycle;

    public bool CanWeaveAnother => GetAvailableWeaveSlots() > _ogcdsUsedThisCycle;

    public float GetCooldownRemaining(uint actionId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return float.MaxValue;

        var elapsed = actionManager->GetRecastTimeElapsed(ActionType.Action, actionId);
        var total = actionManager->GetRecastTime(ActionType.Action, actionId);

        // Some actions (GNB Bloodfest, 16164) read 0 by id while on cooldown; the recast group detail is right.
        if (total <= 0)
        {
            var group = ActionUnlockHelper.GetCooldownGroup(_dataManager, actionId);
            if (group > 0)
            {
                var detail = actionManager->GetRecastGroupDetail((byte)(group - 1));
                if (detail is not null && detail->IsActive && detail->Total > 0)
                {
                    total = detail->Total;
                    elapsed = detail->Elapsed;
                }
            }
        }

        if (total <= 0)
            return 0;

        return Math.Max(0, total - elapsed);
    }

    public float GetRecastTimeElapsed(uint actionId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return 0f;

        return actionManager->GetRecastTimeElapsed(ActionType.Action, actionId);
    }

    /// <summary>True when any charge is available.</summary>
    public bool IsActionReady(uint actionId)
    {
        return GetCurrentCharges(actionId) > 0;
    }

    public bool CanExecuteAction(ActionDefinition action)
        => CanExecuteActionId(GetAdjustedActionId(action.ActionId));

    public bool CanExecuteActionId(uint actionId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return false;

        return actionManager->GetActionStatus(ActionType.Action, actionId) == 0;
    }

    public uint GetActionStatusCode(uint actionId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return 0;

        return actionManager->GetActionStatus(ActionType.Action, actionId);
    }

    public uint GetActionStatusCode(uint actionId, ulong targetId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return 0;

        return actionManager->GetActionStatus(ActionType.Action, actionId, targetId);
    }

    /// <summary>GetActionStatus LogMessage codes; matches the scheduler's DescribeActionStatusCode.</summary>
    private static string? DescribeStatusReason(uint status) => status switch
    {
        565 => "not unlocked",
        566 => "not facing target",
        562 => "out of range",
        563 => "target not in line of sight",
        _ => null,
    };

    private static string NameOr(string name, string fallback)
        => string.IsNullOrEmpty(name) ? fallback : name;

    /// <summary>Per-action rate limit for the suppressed-refusal entries (562/582).</summary>
    private const double SuppressedRefusalLogIntervalSeconds = 3.0;
    private readonly Dictionary<uint, DateTime> _suppressedRefusalLogUtc = new();

    /// <summary>Live state (job, casting, gauges) appended to refusal log lines; set by Plugin.</summary>
    public Func<string>? DebugStateProbe { get; set; }

    private string StateSuffix()
    {
        if (DebugStateProbe is null)
            return string.Empty;
        try
        {
            var sinceSubmit = (DateTime.UtcNow - _lastExecuteTime).TotalSeconds;
            return $" [state: {DebugStateProbe()}, gcd {GcdRemaining:F2}, seen {(_recastCycle.RecastSeenSinceSubmit ? "y" : "n")}, " +
                   $"cast {(_lastSubmittedIsCast ? "y" : "n")}, sinceSubmit {sinceSubmit:F2}s]";
        }
        catch { return string.Empty; }
    }

    /// <summary>Writes a refused cast to the debug log.</summary>
    private void LogCastRefusal(string actionName, uint dispatchId, ulong targetId, bool submittedNotCast)
    {
        if (_debugLog is null)
            return;

        // Mid-cast this is a duplicate probe of the rolling cast, not a refusal. It still makes the client toast,
        // so it is logged at Info, rate-limited.
        if (_lastIsCasting)
        {
            var midCastNowUtc = DateTime.UtcNow;
            if (!_suppressedRefusalLogUtc.TryGetValue(dispatchId, out var lastMidCast) ||
                (midCastNowUtc - lastMidCast).TotalSeconds >= SuppressedRefusalLogIntervalSeconds)
            {
                _suppressedRefusalLogUtc[dispatchId] = midCastNowUtc;
                _debugLog.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                    Daedalus.Services.Debug.DebugLogSeverity.Info,
                    $"mid-cast refusal: {NameOr(actionName, "Action")} submitted while a cast is rolling" +
                    $"{(submittedNotCast ? " [submitted but not cast]" : string.Empty)}");
            }

            return;
        }

        var status = targetId != 0 ? GetActionStatusCode(dispatchId, targetId) : 0u;
        // 562 = out of range; 582 = not ready, a duplicate probe of a GCD already in flight. Neither is a real
        // failure, but both make the client toast, so they are logged at Info, rate-limited per action.
        if (status == 562 || status == 582)
        {
            var nowUtc = DateTime.UtcNow;
            if (!_suppressedRefusalLogUtc.TryGetValue(dispatchId, out var last) ||
                (nowUtc - last).TotalSeconds >= SuppressedRefusalLogIntervalSeconds)
            {
                _suppressedRefusalLogUtc[dispatchId] = nowUtc;
                _debugLog.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
                    Daedalus.Services.Debug.DebugLogSeverity.Info,
                    $"suppressed refusal: {NameOr(actionName, "Action")} — status {status} " +
                    $"({(status == 562 ? "out of range" : "not ready / duplicate probe")})" +
                    $"{(submittedNotCast ? " [submitted but not cast]" : string.Empty)}");
            }

            return;
        }

        var label = DescribeStatusReason(status)
            ?? (status != 0 ? $"game status {status}" : "facing / line-of-sight / moving?");

        // Auto-face turns only toward the hard target, so a different action target keeps failing facing.
        // Self-targeted actions are never a mismatch.
        var selfId = _objectTable?.LocalPlayer?.GameObjectId ?? 0;
        string targetTag;
        if (targetId != 0 && targetId == selfId)
        {
            targetTag = " [self-targeted]";
        }
        else
        {
            var hardId = HardTargetIdProvider?.Invoke() ?? 0;
            targetTag = hardId == 0
                ? " [no hard target]"
                : hardId == targetId
                    ? " [hard target matches]"
                    : " [hard target MISMATCH — auto-face turns elsewhere]";
        }

        var targetName = targetId != 0 ? ResolveTargetInfo(targetId).name ?? "Target" : "Target";
        var verb = submittedNotCast ? "submitted but not cast" : "unable to cast";
        _debugLog.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
            Daedalus.Services.Debug.DebugLogSeverity.Warning,
            $"{verb}: {NameOr(actionName, "Action")} -> {targetName} — {label}{targetTag}{StateSuffix()}");
    }

    /// <summary>A queue-accepted GCD never started its recast: explains it, tries face recovery, and logs it.</summary>
    private void ReportDroppedQueuedGcd()
    {
        if (_lastSubmittedTargetId == 0)
            return;

        var status = GetActionStatusCode(_lastSubmittedDispatchId, _lastSubmittedTargetId);
        var reason = DescribeStatusReason(status);
        _lastGcdRejectReason = reason is not null
            ? $"submitted but not cast — {reason}"
            : status != 0
                ? $"submitted but not cast (game status {status})"
                : "submitted but not cast (line-of-sight / facing / moving?)";
        TryFaceRecovery(_lastSubmittedDispatchId, _lastSubmittedTargetId);
        _faceRetryTargetId = _lastSubmittedTargetId;
        LogCastRefusal(_lastSubmittedActionName, _lastSubmittedDispatchId, _lastSubmittedTargetId,
            submittedNotCast: true);
    }

    /// <summary>
    /// For ally-targeted submits such as a raise: auto-face turns only toward the hard target, and recovering after
    /// the refusal loses to the job's next GCD turning the character back, so facing must happen just before the
    /// submit.
    /// </summary>
    public void FaceTarget(ulong targetId) => FaceTargetDirectly(targetId);

    /// <summary>
    /// Runs face recovery on status 566 or 0. Facing is checked at UseAction time and usually reads as 0, not 566;
    /// 562/563 (range, line of sight) need movement instead.
    /// </summary>
    private void TryFaceRecovery(uint dispatchId, ulong targetId)
    {
        if (targetId == 0)
            return;
        var status = GetActionStatusCode(dispatchId, targetId);
        if (status == StatusNotFacing || status == 0)
        {
            FaceTargetOnStuck?.Invoke(targetId);
            FaceTargetDirectly(targetId);
        }
    }

    private DateTime _lastFacingRecoveryUtc = DateTime.MinValue;

    /// <summary>
    /// A GCD at this target was dropped for facing; the next submit faces it first, once. Writing the rotation every
    /// frame would fight BMR's dodge.
    /// </summary>
    private ulong _faceRetryTargetId;

    public void NotifyFacingRejection(ulong targetId)
    {
        if (targetId == 0)
            return;
        if ((DateTime.UtcNow - _lastFacingRecoveryUtc).TotalSeconds < 0.5)
            return;
        _lastFacingRecoveryUtc = DateTime.UtcNow;

        FaceTargetOnStuck?.Invoke(targetId); // hard target, so client auto-face helps too
        FaceTargetDirectly(targetId);
    }

    /// <summary>
    /// Writes the player's rotation toward the target; setting the hard target alone does not turn the model. Not
    /// while casting.
    /// </summary>
    private void FaceTargetDirectly(ulong targetId)
    {
        try
        {
            var localPlayer = _objectTable?.LocalPlayer;
            var target = _objectTable?.SearchById(targetId);
            if (localPlayer == null || target == null)
                return;
            if (localPlayer.IsCasting)
                return;

            // Never turn toward a target during a look-away mechanic; checked here so every caller is covered.
            if (Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.IsLookAwayMechanicActive(_objectTable))
                return;

            var dx = target.Position.X - localPlayer.Position.X;
            var dz = target.Position.Z - localPlayer.Position.Z;
            if (dx * dx + dz * dz < 0.01f)
                return;

            // Rotation 0 faces +Z; forward is (sin, cos), as in TargetingService.
            var yaw = MathF.Atan2(dx, dz);
            var obj = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)localPlayer.Address;
            obj->SetRotation(yaw);
        }
        catch (Exception ex)
        {
            _errorMetrics?.RecordError("ActionService", $"Face recovery failed: {ex.Message}");
        }
    }

    private const uint ActionStatusNotLearned = 565;

    public bool IsActionLearned(uint actionId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return false;

        var adjustedId = actionManager->GetAdjustedActionId(actionId);
        var status = actionManager->GetActionStatus(
            ActionType.Action,
            adjustedId,
            checkRecastActive: false,
            checkCastingActive: false);

        // A trait upgrade that is not 565 proves the chain is unlocked even when the base row's UnlockLink reads
        // unsatisfied (Howling Fist to Enlightenment).
        if (adjustedId != actionId && status != ActionStatusNotLearned)
            return true;

        return status != ActionStatusNotLearned
            && ActionUnlockHelper.IsActionQuestUnlocked(_dataManager, actionId);
    }

    public int GetAvailableWeaveSlots()
    {
        if (AnimationLockRemaining > FFXIVConstants.WeaveWindowBuffer || _lastIsCasting)
            return 0;

        // With the GCD stalled (BLM waiting for MP) the arithmetic below gives 0, which would also block the
        // Lucid Dreaming that fixes the stall. One slot stays open; the animation-lock gate still spaces oGCDs.
        if (GcdRemaining <= 0f && SecondsSinceLastAction >= GcdStallWeaveSeconds)
            return _ogcdsUsedThisCycle + 1;

        // The queue window is reserved for the next GCD's early submit, except for short GCDs (Heat Blast 1.5s)
        // and the tail after a hard cast, where the reserve would leave no room for a single ~0.6s weave.
        var postCastTail = _castSeenThisCycle && !_lastIsCasting;
        var queueReserve = postCastTail || (_lastKnownGcdTotal > 0 && _lastKnownGcdTotal <= 1.6f)
            ? 0f
            : FFXIVTimings.QueueWindow;
        var availableTime = GcdRemaining - queueReserve - FFXIVConstants.WeaveWindowBuffer;
        var slots = (int)(availableTime / FFXIVTimings.AnimationLockBase);

        return Math.Max(0, Math.Min(2, slots));
    }

    public string GetDebugInfo()
    {
        var lastAction = _lastExecutedAction?.Name ?? "none";
        var timeSinceLast = (DateTime.UtcNow - _lastExecuteTime).TotalSeconds;

        return $"GCD: {CurrentGcdState} ({GcdRemaining:F2}s) | " +
               $"AnimLock: {AnimationLockRemaining:F2}s | " +
               $"Last: {lastAction} ({timeSinceLast:F1}s ago)";
    }

    public uint GetCurrentCharges(uint actionId)
    {
        var actionManager = SafeGameAccess.GetActionManager(_errorMetrics);
        if (actionManager is null)
            return 0;

        var maxCharges = ActionManager.GetMaxCharges(actionId, 0);
        if (maxCharges <= 1)
        {
            // Single-charge actions on their own recast group (Drill, Air Anchor) can report 1 charge on cooldown.
            // Group 57 is skipped: its cooldown is the GCD roll.
            var adjustedId = actionManager->GetAdjustedActionId(actionId);
            var recastGroup = actionManager->GetRecastGroup((int)ActionType.Action, adjustedId);
            if (recastGroup != 57)
            {
                var remaining = GetCooldownRemaining(actionId);
                return remaining <= 0f ? 1u : 0u;
            }
        }

        return actionManager->GetCurrentCharges(actionId);
    }

    /// <summary>Level 0 means the current level.</summary>
    public ushort GetMaxCharges(uint actionId, uint level)
    {
        return ActionManager.GetMaxCharges(actionId, level);
    }

    private bool IsChargeBasedGcdSubmitBlocked()
        => ChargeGcdSubmitGuard.ShouldBlock(_lastChargeBasedGcdSubmitUtc, _lastKnownGcdTotal, DateTime.UtcNow);

    private static bool IsChargeBasedGcd(uint baseActionId, ActionManager* actionManager)
    {
        var dispatchId = actionManager->GetAdjustedActionId(baseActionId);
        return ActionManager.GetMaxCharges(dispatchId, 0) > 1;
    }

    private void RecordChargeBasedGcdSubmit(uint baseActionId)
    {
        if (ActionManager.GetMaxCharges(baseActionId, 0) <= 1)
            return;

        _lastChargeBasedGcdSubmitUtc = DateTime.UtcNow;
    }

    private void RaiseActionExecuted(ActionDefinition action)
    {
        var handler = ActionExecuted;
        if (handler is null)
            return;

        handler(new ActionExecutedEvent(
            ActionId: action.ActionId,
            ActionName: action.Name,
            IsGcd: action.IsGCD,
            TimestampUtc: _lastExecuteTime));
    }
}

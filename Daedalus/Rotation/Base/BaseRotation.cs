using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cache;
using Daedalus.Services.Combat;
using Daedalus.Services.Debuff;
using Daedalus.Services.Debug;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Base;

public abstract class BaseRotation<TContext, TModule> : IRotation, IDisposable
    where TContext : IRotationContext
    where TModule : IRotationModule<TContext>
{
    #region Abstract Members

    public abstract string Name { get; }

    public abstract uint[] SupportedJobIds { get; }

    public abstract DebugState DebugState { get; }

    /// <summary>Sorted by priority, lower first.</summary>
    protected abstract List<TModule> Modules { get; }

    protected abstract TContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving);

    protected abstract void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat);

    #endregion

    #region Protected Fields (accessible by derived classes)

    protected readonly IPluginLog Log;
    protected readonly Configuration Configuration;
    protected readonly ActionService ActionService;
    protected readonly IActionTracker ActionTracker;
    protected readonly ICombatEventService CombatEventService;
    protected readonly IDamageIntakeService DamageIntakeService;
    protected readonly IDamageTrendService DamageTrendService;
    protected readonly IMpForecastService MpForecastService;
    protected readonly IObjectTable ObjectTable;
    protected readonly IPartyList PartyList;
    protected readonly ITargetingService TargetingService;
    protected readonly IHpPredictionService HpPredictionService;
    protected readonly IPlayerStatsService PlayerStatsService;
    protected readonly IDebuffDetectionService DebuffDetectionService;
    protected readonly IErrorMetricsService? ErrorMetrics;
    protected readonly IBurstWindowService? BurstWindowService;
    protected readonly Daedalus.Services.Consumables.ITinctureDispatcher? TinctureDispatcher;
    protected readonly Daedalus.Rotation.Common.Modules.PrePullModule? PrePullModule;
    protected readonly FrameScopedCache FrameCache = new();

    #endregion

    #region Private Fields

    private DateTime _lastErrorTime = DateTime.MinValue;
    private int _suppressedErrorCount;

    private string? _errorKeySeh;
    private string? _errorKeyNullRef;
    private string? _errorKeyGeneral;

    private Vector3 _lastPosition;
    private DateTime _lastMovementTime = DateTime.MinValue;

    // Edge flags, so each engage is logged once.
    private bool _automationEngageActive;
    private bool _bossPullActive;

    // Set once at the start of ExecuteInternal.
    protected DateTime FrameTimestamp;

    #endregion

    #region Constructor

    protected BaseRotation(
        IPluginLog log,
        IActionTracker actionTracker,
        ICombatEventService combatEventService,
        IDamageIntakeService damageIntakeService,
        IDamageTrendService damageTrendService,
        Configuration configuration,
        IObjectTable objectTable,
        IPartyList partyList,
        ITargetingService targetingService,
        IHpPredictionService hpPredictionService,
        ActionService actionService,
        IPlayerStatsService playerStatsService,
        IDebuffDetectionService debuffDetectionService,
        IErrorMetricsService? errorMetrics = null,
        IMpForecastService? mpForecastService = null,
        IBurstWindowService? burstWindowService = null,
        Daedalus.Services.Consumables.ITinctureDispatcher? tinctureDispatcher = null,
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null)
    {
        Log = log;
        ActionTracker = actionTracker;
        CombatEventService = combatEventService;
        DamageIntakeService = damageIntakeService;
        DamageTrendService = damageTrendService;
        MpForecastService = mpForecastService ?? new MpForecastService();
        Configuration = configuration;
        ObjectTable = objectTable;
        PartyList = partyList;
        TargetingService = targetingService;
        HpPredictionService = hpPredictionService;
        ActionService = actionService;
        // A GCD refused for facing re-faces by hard-targeting: the game only turns the character on a successful cast.
        ActionService.FaceTargetOnStuck = TargetingService.EnsureHardTarget;
        ActionService.HardTargetIdProvider = TargetingService.GetGameHardTargetId;
        PlayerStatsService = playerStatsService;
        DebuffDetectionService = debuffDetectionService;
        ErrorMetrics = errorMetrics;
        BurstWindowService = burstWindowService;
        TinctureDispatcher = tinctureDispatcher;

        if (tinctureDispatcher is not null && pullIntentService is not null)
        {
            PrePullModule = new Daedalus.Rotation.Common.Modules.PrePullModule(pullIntentService);
            PrePullModule.Register(new Daedalus.Rotation.Common.Modules.TinctureCandidate(tinctureDispatcher));
        }
    }

    #endregion

    #region IRotation Implementation

    /// <summary>Called every frame. Memory errors disable the rotation; other errors are counted and throttled.</summary>
    public void Execute(IPlayerCharacter player)
    {
        try
        {
            ExecuteInternal(player);
        }
        catch (SEHException ex)
        {
            HandleCriticalError("SEHException", ex);
        }
        catch (AccessViolationException ex)
        {
            HandleCriticalError("AccessViolation", ex);
        }
        catch (NullReferenceException ex)
        {
            HandleNullReferenceError(ex);
        }
        catch (Exception ex)
        {
            HandleThrottledError(ex);
        }
    }

    public virtual void OnTerritoryChanged(ushort territoryType) { }

    #endregion

    #region Core Execution

    protected virtual unsafe void ExecuteInternal(IPlayerCharacter player)
    {
        FrameTimestamp = DateTime.UtcNow;

        FrameCache.InvalidateAll();

        var actionManager = SafeGameAccess.GetActionManager(ErrorMetrics);
        if (actionManager == null)
            return;

        ActionService.Update(player.IsCasting);

        UpdateMpForecast(player);

        var (isMoving, _) = UpdateMovement(player);

        // Transcendent (raise immunity) lasts until the character acts, so hold every action while it is up.
        // Minerva and BossMod steer from their own plugins and still walk the character clear.
        var raiseImmune = HasPostReviveInvulnerability(player);
        ReviveGrace.NoteFrame(
            raiseImmune,
            IsClearOfDangerAfterRaise(player, isMoving),
            Configuration.ReviveHoldMinSeconds,
            Configuration.ReviveHoldSeconds,
            raiseImmune ? RotationServices.BossModSafety?.NextRaidwideInSeconds ?? float.MaxValue : float.MaxValue);
        LogReviveHold(ReviveGrace.IsActive);
        if (ReviveGrace.IsActive)
            return;

        // Condition flag first, then StatusFlags, then party members (Trust and squadron).
        var inCombat = IsGameConditionInCombat();
        if (!inCombat)
            inCombat = (player.StatusFlags & StatusFlags.InCombat) != 0;
        if (!inCombat && Configuration.EnableOnAutoAttack)
            inCombat = IsAutoAttacking();
        if (!inCombat && Configuration.EnableOnPartyInCombat)
            inCombat = PartyCombatHelper.IsAnyGroupMemberInCombat(player, PartyList, ObjectTable);
        // While an automation plugin holds the combat override, a live hard target counts as combat: the
        // plugin waits for us to kill it. Not while mounted, where the game refuses actions.
        var automationEngaged = false;
        if (!inCombat && Configuration.ExternalCombatOverride
            && !IsMounted()
            && TargetingService.GetUserEnemyTarget() is { IsDead: false })
        {
            inCombat = true;
            automationEngaged = true;
        }
        // The boss engine's PullTarget means nobody else will start this fight (only Trust or Duty Support NPCs,
        // who wait for you): open on that boss.
        var bossPull = false;
        if (!inCombat && !IsMounted()
            && TargetingService.GetUserEnemyTarget() is { IsDead: false } pullTarget
            && Daedalus.Services.Pull.BossPullPolicy.Opens(
                Configuration.Nav.PullWhenNobodyElseWill,
                RotationServices.BossModSafety?.PullTargetId ?? 0,
                pullTarget.GameObjectId)
            && !HoldsBossPull(player))
        {
            inCombat = true;
            bossPull = true;
        }
        if (bossPull && !_bossPullActive)
            Log.Info("{0}: boss pull -- opening on the boss nobody else will pull.", Name);
        _bossPullActive = bossPull;

        if (automationEngaged && !_automationEngageActive)
            Log.Info("{0}: automation engage — opening on hard target (external override).", Name);
        _automationEngageActive = automationEngaged;
        DebugState.AutomationState = !Configuration.ExternalCombatOverride ? ""
            : automationEngaged ? "override on — engaged (hard target)"
            : inCombat ? "override on — in combat"
            : IsMounted() ? "override on — waiting (mounted)"
            : "override on — waiting (no live hard target)";
        UpdateCombatState(inCombat);

        UpdateJobSpecificServices(player, inCombat);

        if (inCombat)
        {
            TrackGcdState(player);
        }

        var context = CreateContext(player, inCombat, isMoving);

        UpdateModuleDebugStates(context);

        // Another plugin can hold all our actions for a moment. It is a lease, so a crashed holder cannot
        // stick; the game's auto-attack keeps swinging.
        if (RotationServices.ActionHold.IsHeld(DateTime.UtcNow))
        {
            if (Configuration.ExternalCombatOverride)
                DebugState.AutomationState = $"held by {RotationServices.ActionHold.HeldBy(DateTime.UtcNow)}";
            return;
        }

        // A pomander transformation leaves one action on the bar; the layer presses it instead of the job.
        if (RotationServices.TransformLayer?.Execute(context, isMoving, inCombat) == true)
            return;

        // Playing another character in a quest battle; the layer presses that character's actions.
        if (RotationServices.RoleplayLayer?.Execute(context, isMoving) == true)
            return;

        // Duty-action layers go before the job, or the job rotation wins every GCD window. Each is inert
        // outside its territories.
        RotationServices.PhantomLayer?.ExecutePreModules(context, isMoving, inCombat);
        RotationServices.VariantLayer?.ExecutePreModules(context, isMoving, inCombat);
        RotationServices.BozjaLayer?.ExecutePreModules(context, isMoving, inCombat);
        RotationServices.LogosLayer?.ExecutePreModules(context, isMoving, inCombat);

        ExecuteModules(context, isMoving, inCombat);

        // Post-pass: duty oGCDs take the leftover weave slots.
        RotationServices.PhantomLayer?.ExecutePostModules(context, isMoving, inCombat);
        RotationServices.VariantLayer?.ExecutePostModules(context, isMoving, inCombat);
        RotationServices.BozjaLayer?.ExecutePostModules(context, isMoving, inCombat);
        RotationServices.LogosLayer?.ExecutePostModules(context, isMoving, inCombat);
    }

    protected abstract void UpdateMpForecast(IPlayerCharacter player);

    protected (bool isMoving, bool positionChanged) UpdateMovement(IPlayerCharacter player)
    {
        var positionChanged = Vector3.DistanceSquared(player.Position, _lastPosition) > FFXIVTimings.MovementThresholdSquared;
        _lastPosition = player.Position;

        if (positionChanged)
            _lastMovementTime = FrameTimestamp;

        // A grace period after stopping prevents stutter-casting.
        var timeSinceMovement = (FrameTimestamp - _lastMovementTime).TotalSeconds;
        var isMoving = positionChanged || timeSinceMovement < Configuration.MovementTolerance;

        // A running vNav path counts as moving across its micro-pauses, or a hard cast starts in a pause and
        // is interrupted when vNav resumes.
        if (RotationServices.VNav?.IsPathRunning == true)
            isMoving = true;

        // BMR dodges by input injection, which IsPathRunning does not see.
        if (RotationServices.MovementArbiter?.IsExternalMovementActive == true)
            isMoving = true;

        return (isMoving, positionChanged);
    }

    /// <summary>
    /// True holds an offered boss pull while the job does something standing still that cannot be done once the
    /// fight is on. Asked every frame the pull is on offer.
    /// </summary>
    protected virtual bool HoldsBossPull(IPlayerCharacter player) => false;

    protected virtual void UpdateCombatState(bool inCombat)
    {
        if (inCombat)
            ActionTracker.StartCombat();
        else
            ActionTracker.EndCombat();
    }

    private static bool IsClearOfDangerAfterRaise(IPlayerCharacter player, bool isMoving)
        => ReviveGraceTracker.IsClearOfDanger(
            isMoving,
            RotationServices.MovementArbiter?.IsExternalMovementActive == true,
            MechanicCastGate.IsSpotSafeFor(player.Position, ClearOfDangerLookaheadSeconds));

    /// <summary>
    /// Seconds the spot must stay safe before the rotation takes over after a raise: long enough to catch a
    /// telegraph already down, short enough that an ordinary fight does not read as always unsafe.
    /// </summary>
    private const float ClearOfDangerLookaheadSeconds = 1.5f;

    private DateTime? _reviveHoldSinceUtc;

    /// <summary>Logs once when the revive hold starts and once when it ends.</summary>
    private void LogReviveHold(bool holding)
    {
        if (holding == (_reviveHoldSinceUtc != null))
            return;

        if (holding)
        {
            _reviveHoldSinceUtc = FrameTimestamp;
            RotationServices.DebugLog?.Log(DebugLogCategory.General, DebugLogSeverity.Info,
                "Revive hold: back up — holding attacks");
            return;
        }

        var held = (FrameTimestamp - _reviveHoldSinceUtc!.Value).TotalSeconds;
        _reviveHoldSinceUtc = null;
        RotationServices.DebugLog?.Log(DebugLogCategory.General, DebugLogSeverity.Info,
            $"Revive hold: over after {held:F1}s — ended by {ReviveGrace.EndedBy}");
    }

    /// <summary>
    /// Raised and still holding Transcendent. This is not an action lock: acting is what ends the immunity.
    /// </summary>
    protected static bool HasPostReviveInvulnerability(IPlayerCharacter player)
    {
        foreach (var status in player.StatusList)
        {
            if (FFXIVConstants.PostReviveInvulnerabilityStatusIds.Contains(status.StatusId))
                return true;
        }

        return false;
    }

    protected virtual void TrackGcdState(IPlayerCharacter player)
    {
        var canAct = true;
        foreach (var status in player.StatusList)
        {
            if (FFXIVConstants.IncapacitationStatusIds.Contains(status.StatusId))
            {
                canAct = false;
                break;
            }
        }

        ActionTracker.TrackGcdState(
            gcdReady: ActionService.CanExecuteGcd,
            ActionService.GcdRemaining,
            player.IsCasting,
            ActionService.AnimationLockRemaining > 0,
            ActionService.GcdRemaining > 0,
            playerAlive: canAct,
            playerPosition: player.Position,
            inMechanicWindow: false);
    }

    protected virtual void UpdateModuleDebugStates(TContext context)
    {
        if (!Configuration.IsDebugWindowOpen)
            return;

        foreach (var module in Modules)
        {
            module.UpdateDebugState(context);
        }
    }

    /// <summary>
    /// Call at the top of ExecuteModules, after the safety pauses. True when a tincture or pre-pull action
    /// fired: the frame's oGCD slot is spent, so skip the rest of the dispatch.
    /// </summary>
    protected bool TryDispatchTincture(IRotationContext context, bool inCombat)
    {
        var jobId = context.Player.ClassJob.RowId;

        if (PrePullModule is not null
            && ActionService.CanExecuteOgcd
            && PrePullModule.TryDispatch(jobId, context))
        {
            return true;
        }

        if (inCombat
            && ActionService.CanExecuteOgcd
            && TinctureDispatcher is not null
            && TinctureDispatcher.TryDispatch(jobId, inCombat: true, prePullPhase: false))
        {
            return true;
        }

        return false;
    }

    protected virtual void ExecuteModules(TContext context, bool isMoving, bool inCombat)
    {
        // Pyretic-style debuff: any action kills the player.
        if (Configuration.Targeting.PauseAllOnStandStillPunisher
            && PlayerSafetyHelper.IsStandStillPunisherActive(context.Player))
        {
            return;
        }

        if (Configuration.Targeting.PauseOnPlayerChannel
            && PlayerSafetyHelper.IsPlayerIntentChannelActive(context.Player))
        {
            return;
        }

        if (inCombat && ActionService.CanExecuteOgcd)
        {
            foreach (var module in Modules)
            {
                if (module.TryExecute(context, isMoving))
                    break;
            }
        }

        if (ActionService.CanExecuteGcd)
        {
            foreach (var module in Modules)
            {
                if (module.TryExecute(context, isMoving))
                    break;
            }
        }
    }

    #endregion

    #region Error Handling

    /// <summary>A memory access error disables the rotation.</summary>
    protected virtual void HandleCriticalError(string errorType, Exception ex)
    {
        Configuration.Enabled = false;
        Configuration.ExternalCombatOverride = false;
        Log.Error(ex, "{0} DISABLED due to {1} - memory access error", Name, errorType);
        _errorKeySeh ??= string.Concat(Name, ".Execute.", errorType);
        ErrorMetrics?.RecordError(_errorKeySeh, ex.Message);
    }

    protected virtual void HandleNullReferenceError(Exception ex)
    {
        _errorKeyNullRef ??= string.Concat(Name, ".Execute.NullRef");
        ErrorMetrics?.RecordError(_errorKeyNullRef, ex.Message);
        _suppressedErrorCount++;
    }

    protected virtual void HandleThrottledError(Exception ex)
    {
        _suppressedErrorCount++;
        _errorKeyGeneral ??= string.Concat(Name, ".Execute");
        ErrorMetrics?.RecordError(_errorKeyGeneral, ex.Message);

        var now = DateTime.UtcNow;
        if ((now - _lastErrorTime).TotalSeconds >= FFXIVTimings.ErrorThrottleSeconds)
        {
            _lastErrorTime = now;
            Log.Error(ex, "{0}.Execute error (suppressed {1} errors in last {2}s)",
                Name, _suppressedErrorCount, FFXIVTimings.ErrorThrottleSeconds);
            _suppressedErrorCount = 0;
        }
    }

    #endregion

    #region Auto-Attack Detection

    private static bool IsGameConditionInCombat()
    {
        try
        {
            return RotationServices.Condition?[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat] ?? false;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsMounted()
    {
        try
        {
            return RotationServices.Condition?[Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted] ?? false;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Reads UIState.WeaponState.AutoAttackState.</summary>
    private static unsafe bool IsAutoAttacking()
    {
        try
        {
            var uiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
            if (uiState == null) return false;
            return uiState->WeaponState.AutoAttackState.IsAutoAttacking;
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region IDisposable

    /// <summary>Overrides call <c>base.Dispose(disposing)</c> last.</summary>
    protected virtual void Dispose(bool disposing) { }

    public void Dispose()
    {
        // The ActionService is shared: do not leave it holding a disposed TargetingService.
        ActionService.FaceTargetOnStuck = null;
        ActionService.HardTargetIdProvider = null;
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    #endregion
}

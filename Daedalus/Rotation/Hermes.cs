using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.HermesCore.Context;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.HermesCore.Helpers;
using Daedalus.Rotation.HermesCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Positional;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Services.Prediction;
using Daedalus.Services.Party;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

/// <summary>Ninja rotation.</summary>
[Rotation("Hermes", JobRegistry.Ninja, JobRegistry.Rogue, Role = RotationRole.MeleeDps)]
public sealed class Hermes : BaseMeleeDpsRotation<IHermesContext, IHermesModule>
{
    public override string Name => "Hermes";

    public override uint[] SupportedJobIds => [JobRegistry.Ninja, JobRegistry.Rogue];

    public override DebugState DebugState => _debugState;

    protected override List<IHermesModule> Modules => _modules;

    public HermesDebugState HermesDebug => _hermesDebugState;

    private readonly HermesDebugState _hermesDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly HermesStatusHelper _statusHelper;
    private readonly MeleeDpsPartyHelper _partyHelper;
    private readonly MudraHelper _mudraHelper;
    private readonly HermesNinjutsuExecutor _ninjutsuExecutor;

    // Sorted by priority, lower runs first.
    private readonly List<IHermesModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private int _ninki;
    private int _kazematoi;

    private readonly RotationScheduler _scheduler;

    private readonly NinjaPositionalAnticipationProvider _positionalAnticipationProvider;

    // Downtime probe: session accumulators reset on combat entry.
    private bool _wasInCombatLastFrame;
    private DateTime _lastDowntimeProbeTime;
    private float _sessionMudraReservationSeconds;
    private float _sessionTrueIdleSeconds;

    public Hermes(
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
        IPositionalService positionalService,
        NinjaPositionalAnticipationProvider ninjaPositionalAnticipationProvider,
        IJobGauges jobGauges,
        IPositionalMovementService? positionalMovementService = null,
        ITimelineService? timelineService = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITrainingService? trainingService = null,
        IBurstWindowService? burstWindowService = null,
        IErrorMetricsService? errorMetrics = null,
        Daedalus.Services.Consumables.ITinctureDispatcher? tinctureDispatcher = null,
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null)
        : base(
            log,
            actionTracker,
            combatEventService,
            damageIntakeService,
            damageTrendService,
            configuration,
            objectTable,
            partyList,
            targetingService,
            hpPredictionService,
            actionService,
            playerStatsService,
            debuffDetectionService,
            positionalService,
            burstWindowService,
            errorMetrics,
            positionalMovementService: positionalMovementService,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService)
    {
        _positionalAnticipationProvider = ninjaPositionalAnticipationProvider;
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new HermesStatusHelper();
        _partyHelper = new MeleeDpsPartyHelper(objectTable, partyList);
        _mudraHelper = new MudraHelper();
        _ninjutsuExecutor = new HermesNinjutsuExecutor();

        _modules = new List<IHermesModule>
        {
            new NinjutsuModule(_ninjutsuExecutor),
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService, _ninjutsuExecutor),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _ninki = SafeGameAccess.GetNinNinki(ErrorMetrics);
        _kazematoi = SafeGameAccess.GetNinKazematoi(ErrorMetrics);
    }

    protected override uint GetMeleeRangeActionId() => NINActions.SpinningEdge.ActionId;

    protected override IPositionalAnticipationProvider? GetPositionalAnticipationProvider()
        => _positionalAnticipationProvider;

    /// <summary>Shukuchi back to the safety-checked stand point after a dodge leaves the ring.</summary>
    protected override Daedalus.Models.Action.ActionDefinition? GetReturnGapCloser()
        => Configuration.Ninja.EnableShukuchiReturn
           && ActionService.IsActionLearned(NINActions.Shukuchi.ActionId)
            ? NINActions.Shukuchi
            : null;

    protected override bool IsPositionalMovementEnabled()
        => Configuration.Ninja.EnablePositionalMovement || Configuration.Ninja.EnforcePositionals;

    // Armor Crush (flank) and Aeolian Edge (rear) swaps come back to back with no filler GCD to travel in.
    protected override bool IsPositionalArcRolloutEnabled => true;

    // Aeolian Edge is rear, Armor Crush is flank; after Gust Slash the pick depends on Kazematoi.
    protected override PositionalType? GetNextRequiredPositional()
    {
        if (LastComboAction == NINActions.GustSlash.ActionId)
            return HermesKazematoiRules.GetFinisherPositional(_kazematoi);
        return null;
    }

    protected override PositionalAnticipationContext CreatePositionalAnticipationContext(IPlayerCharacter player)
        => base.CreatePositionalAnticipationContext(player) with { Kazematoi = _kazematoi };

    private void SyncMovementDebugState()
    {
        _hermesDebugState.PositionalMovementPhase = PositionalMovementService?.State.Phase.ToString() ?? "—";
        _hermesDebugState.PositionalMovementSkipReason = PositionalMovementService?.State.SkipReason ?? "";
    }

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboTimer <= 0)
            return 0;

        return comboAction switch
        {
            2240 => 1, // Spinning Edge
            2242 => 2, // Gust Slash

            2254 => 1, // Death Blossom
            16488 => 2, // Hakke Mujinsatsu

            _ => 0
        };
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: false);
    }

    protected override void UpdateCombatState(bool inCombat)
    {
        if (inCombat && !_wasInCombatLastFrame)
        {
            _sessionMudraReservationSeconds = 0f;
            _sessionTrueIdleSeconds = 0f;
            _lastDowntimeProbeTime = default;
        }

        _wasInCombatLastFrame = inCombat;
        base.UpdateCombatState(inCombat);
    }

    // Mudra reservation windows keep the GCD open while the game slot catches up; they count as active time.
    protected override void TrackGcdState(IPlayerCharacter player)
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

        var rawGcdReady = ActionService.CanExecuteGcd;
        var mudraReservation = IsMudraReservationWindow(player, out var reservationReason);
        mudraReservation = rawGcdReady && mudraReservation;
        var gcdReady = rawGcdReady && !mudraReservation;

        var now = DateTime.UtcNow;
        var deltaTime = _lastDowntimeProbeTime != default
            ? Math.Min((float)(now - _lastDowntimeProbeTime).TotalSeconds, 0.1f)
            : 0f;
        _lastDowntimeProbeTime = now;

        if (canAct && deltaTime > 0f && rawGcdReady)
        {
            if (mudraReservation)
                _sessionMudraReservationSeconds += deltaTime;
            else
                _sessionTrueIdleSeconds += deltaTime;
        }

        _hermesDebugState.IsGcdReadyRaw = rawGcdReady;
        _hermesDebugState.IsMudraReservationWindow = mudraReservation;
        _hermesDebugState.IsTrueIdleDowntime = rawGcdReady && !mudraReservation;
        _hermesDebugState.DowntimeReservationReason = reservationReason;
        _hermesDebugState.SessionMudraReservationSeconds = _sessionMudraReservationSeconds;
        _hermesDebugState.SessionTrueIdleSeconds = _sessionTrueIdleSeconds;

        ActionTracker.TrackGcdState(
            gcdReady: gcdReady,
            ActionService.GcdRemaining,
            player.IsCasting,
            ActionService.AnimationLockRemaining > 0,
            ActionService.GcdRemaining > 0,
            playerAlive: canAct,
            playerPosition: player.Position,
            inMechanicWindow: false);
    }

    private bool IsMudraReservationWindow(IPlayerCharacter player, out string reason)
    {
        if (_mudraHelper.IsSequenceActive)
        {
            reason = "helper sequence";
            return true;
        }

        if (_statusHelper.IsMudraActive(player))
        {
            reason = "game mudra (496)";
            return true;
        }

        reason = "";
        return false;
    }

    protected override IHermesContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new HermesContext(
            player: player,
            inCombat: inCombat,
            isMoving: isMoving,
            canExecuteGcd: ActionService.CanExecuteGcd,
            canExecuteOgcd: ActionService.CanExecuteOgcd,
            actionService: ActionService,
            actionTracker: ActionTracker,
            combatEventService: CombatEventService,
            damageIntakeService: DamageIntakeService,
            damageTrendService: DamageTrendService,
            frameCache: FrameCache,
            configuration: Configuration,
            debuffDetectionService: DebuffDetectionService,
            hpPredictionService: HpPredictionService,
            mpForecastService: MpForecastService,
            playerStatsService: PlayerStatsService,
            targetingService: TargetingService,
            objectTable: ObjectTable,
            partyList: PartyList,
            positionalService: PositionalService,
            statusHelper: _statusHelper,
            partyHelper: _partyHelper,
            mudraHelper: _mudraHelper,
            debugState: _hermesDebugState,
            ninki: _ninki,
            kazematoi: _kazematoi,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            isAtRear: IsAtRear,
            isAtFlank: IsAtFlank,
            targetHasPositionalImmunity: TargetHasPositionalImmunity,
            timelineService: _timelineService,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    protected override void SyncDebugState(IHermesContext context)
    {
        _debugState.PlannedAction = string.IsNullOrEmpty(_hermesDebugState.PlannedAction)
            ? "None" : _hermesDebugState.PlannedAction;
        _debugState.DpsState = string.IsNullOrEmpty(_hermesDebugState.DamageState)
            ? (context.InCombat ? "Idle" : "Out of combat") : _hermesDebugState.DamageState;

        if (!string.IsNullOrEmpty(_hermesDebugState.NinjutsuState))
            _debugState.PlanningState = _hermesDebugState.NinjutsuState;
        else if (!string.IsNullOrEmpty(_hermesDebugState.BuffState))
            _debugState.PlanningState = _hermesDebugState.BuffState;
        else if (!string.IsNullOrEmpty(_hermesDebugState.DamageState))
            _debugState.PlanningState = _hermesDebugState.DamageState;
        else
            _debugState.PlanningState = context.InCombat ? "Active" : "Idle";

        var aoeMin = context.Configuration.Ninja.AoEMinTargets;
        EnemyPackDebugHelper.SyncAoEDps(_debugState, _hermesDebugState, aoeMin, JobAoERadiusYalms.Melee);

        var target = TargetingService.FindEnemy(
            context.Configuration.Targeting.EnemyStrategy,
            25f,
            context.Player)
            ?? TargetingService.GetUserEnemyTarget() as IBattleNpc;
        _debugState.TargetInfo = target != null
            ? $"{target.Name} ({(float)target.CurrentHp / target.MaxHp:P0})"
            : "None";
        _hermesDebugState.CurrentTarget = _debugState.TargetInfo;

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;

        SyncMovementDebugState();
    }

    protected override void ExecuteModules(IHermesContext context, bool isMoving, bool inCombat)
    {
        if (Configuration.Targeting.PauseAllOnStandStillPunisher
            && PlayerSafetyHelper.IsStandStillPunisherActive(context.Player))
            return;
        if (Configuration.Targeting.PauseOnPlayerChannel
            && PlayerSafetyHelper.IsPlayerIntentChannelActive(context.Player))
            return;

        if (TryDispatchTincture(context, inCombat)) return;

        _scheduler.Reset();
        foreach (var module in _modules)
            module.CollectCandidates(context, _scheduler, isMoving);

        if (inCombat && ActionService.CanExecuteOgcd)
            _scheduler.DispatchOgcd(context);

        if (ActionService.CanExecuteGcd)
        {
            var gcd = _scheduler.DispatchGcd(context);
            if (StuckReasonHelper.Describe(gcd.Dispatched, gcd.GateFailReasons) is { } stuck)
                context.Debug.DamageState = stuck;
        }

        SyncDebugState(context);
    }

    #endregion
}

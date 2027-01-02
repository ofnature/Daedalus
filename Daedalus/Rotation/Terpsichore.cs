using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.TerpsichoreCore.Context;
using Daedalus.Rotation.TerpsichoreCore.Helpers;
using Daedalus.Rotation.TerpsichoreCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

[Rotation("Terpsichore", JobRegistry.Dancer, Role = RotationRole.RangedDps)]
public sealed class Terpsichore : BaseRangedDpsRotation<ITerpsichoreContext, ITerpsichoreModule>
{
    public override string Name => "Terpsichore";

    public override uint[] SupportedJobIds => [JobRegistry.Dancer];

    public override DebugState DebugState => _debugState;

    protected override List<ITerpsichoreModule> Modules => _modules;

    public TerpsichoreDebugState TerpsichoreDebug => _terpsichoreDebugState;

    private readonly TerpsichoreDebugState _terpsichoreDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly TerpsichoreStatusHelper _statusHelper;
    private readonly TerpsichorePartyHelper _partyHelper;

    private readonly List<ITerpsichoreModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private int _esprit;
    private int _feathers;
    private bool _isDancing;
    private int _stepIndex;
    private byte _currentStep;
    private byte[] _danceSteps = new byte[4];

    private readonly RotationScheduler _scheduler;

    public Terpsichore(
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
        IJobGauges jobGauges,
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
            burstWindowService,
            errorMetrics,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService)
    {
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new TerpsichoreStatusHelper();
        _partyHelper = new TerpsichorePartyHelper(objectTable, partyList);

        _modules = new List<ITerpsichoreModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _esprit = SafeGameAccess.GetDncEsprit(ErrorMetrics);
        _feathers = SafeGameAccess.GetDncFeathers(ErrorMetrics);
        _isDancing = SafeGameAccess.IsDncDancing(ErrorMetrics);
        _stepIndex = SafeGameAccess.GetDncStepIndex(ErrorMetrics);
        _currentStep = SafeGameAccess.GetDncCurrentStep(ErrorMetrics);
        _danceSteps = SafeGameAccess.GetDncDanceSteps(ErrorMetrics);
    }

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboTimer <= 0)
            return 0;

        if (comboAction == DNCActions.Cascade.ActionId)
            return 1;

        if (comboAction == DNCActions.Windmill.ActionId)
            return 1;

        return 0;
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: false);
    }

    protected override ITerpsichoreContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new TerpsichoreContext(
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
            statusHelper: _statusHelper,
            partyHelper: _partyHelper,
            debugState: _terpsichoreDebugState,
            esprit: _esprit,
            feathers: _feathers,
            isDancing: _isDancing,
            stepIndex: _stepIndex,
            currentStep: _currentStep,
            danceSteps: _danceSteps,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            timelineService: _timelineService,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    protected override void SyncDebugState(ITerpsichoreContext context)
    {
        _debugState.PlanningState = _terpsichoreDebugState.PlanningState;
        _debugState.PlannedAction = _terpsichoreDebugState.PlannedAction;
        _debugState.DpsState = _terpsichoreDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _terpsichoreDebugState, context.Configuration.Dancer.AoEMinTargets, JobAoERadiusYalms.Melee);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(ITerpsichoreContext context, bool isMoving, bool inCombat)
    {
        if (Configuration.Targeting.PauseAllOnStandStillPunisher
            && PlayerSafetyHelper.IsStandStillPunisherActive(context.Player))
            return;
        if (Configuration.Targeting.PauseOnPlayerChannel
            && PlayerSafetyHelper.IsPlayerIntentChannelActive(context.Player))
            return;

        RangedSharedHelper.TryCastPeloton(Configuration, ActionService, context.Player, inCombat, isMoving);

        if (TryDispatchTincture(context, inCombat)) return;

        _scheduler.Reset();
        foreach (var module in _modules)
            module.CollectCandidates(context, _scheduler, isMoving);

        // No inCombat gate on the oGCD pass: Closed Position and Standard Step go out before the pull.
        if (ActionService.CanExecuteOgcd)
            _scheduler.DispatchOgcd(context);

        if (ActionService.CanExecuteGcd)
        {
            var gcd = _scheduler.DispatchGcd(context);
            if (StuckReasonHelper.Describe(gcd.Dispatched, gcd.GateFailReasons) is { } stuck)
                context.Debug.DamageState = stuck;
        }
    }

    #endregion
}

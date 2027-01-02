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
using Daedalus.Rotation.HecateCore.Context;
using Daedalus.Rotation.HecateCore.Helpers;
using Daedalus.Rotation.HecateCore.Modules;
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

/// <summary>
/// Black Mage rotation.
/// </summary>
[Rotation("Hecate", JobRegistry.BlackMage, JobRegistry.Thaumaturge, Role = RotationRole.Caster)]
public sealed class Hecate : BaseCasterDpsRotation<IHecateContext, IHecateModule>
{
    public override string Name => "Hecate";

    public override uint[] SupportedJobIds => [JobRegistry.BlackMage, JobRegistry.Thaumaturge];

    public override DebugState DebugState => _debugState;

    protected override List<IHecateModule> Modules => _modules;

    public HecateDebugState HecateDebug => _hecateDebugState;

    private readonly HecateDebugState _hecateDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly HecateStatusHelper _statusHelper;
    private readonly CasterPartyHelper _partyHelper;

    // Sorted by priority, lower runs first.
    private readonly List<IHecateModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly ITrainingService? _trainingService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    // Gauge values, read each frame.
    private int _elementStacks;
    private float _elementTimer;
    private int _umbralHearts;
    private int _polyglotStacks;
    private int _astralSoulStacks;
    private bool _hasParadox;

    private readonly RotationScheduler _scheduler;

    public Hecate(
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
        ITrainingService? trainingService = null,
        IBurstWindowService? burstWindowService = null,
        IErrorMetricsService? errorMetrics = null,
        IPartyCoordinationService? partyCoordinationService = null,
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
        _trainingService = trainingService;
        _partyCoordinationService = partyCoordinationService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new HecateStatusHelper();
        _partyHelper = new CasterPartyHelper(objectTable, partyList);

        _modules = new List<IHecateModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _elementStacks = SafeGameAccess.GetBlmElementStacks(ErrorMetrics);
        _elementTimer = SafeGameAccess.GetBlmElementTimer(ErrorMetrics);
        _umbralHearts = SafeGameAccess.GetBlmUmbralHearts(ErrorMetrics);
        _polyglotStacks = SafeGameAccess.GetBlmPolyglotStacks(ErrorMetrics);
        _astralSoulStacks = SafeGameAccess.GetBlmAstralSoulStacks(ErrorMetrics);
        _hasParadox = SafeGameAccess.GetBlmHasParadox(ErrorMetrics);
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: false);
    }

    protected override IHecateContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new HecateContext(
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
            debugState: _hecateDebugState,
            elementStacks: _elementStacks,
            elementTimer: _elementTimer,
            umbralHearts: _umbralHearts,
            polyglotStacks: _polyglotStacks,
            astralSoulStacks: _astralSoulStacks,
            hasParadox: _hasParadox,
            timelineService: _timelineService,
            trainingService: _trainingService,
            partyCoordinationService: _partyCoordinationService,
            log: Log);
    }

    protected override void SyncDebugState(IHecateContext context)
    {
        _debugState.PlanningState = _hecateDebugState.PlanningState;
        _debugState.PlannedAction = _hecateDebugState.PlannedAction;
        _debugState.DpsState = _hecateDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _hecateDebugState, context.Configuration.BlackMage.AoEMinTargets, JobAoERadiusYalms.Caster);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(IHecateContext context, bool isMoving, bool inCombat)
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
    }

    #endregion
}

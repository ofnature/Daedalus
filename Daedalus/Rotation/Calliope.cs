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
using Daedalus.Rotation.CalliopeCore.Context;
using Daedalus.Rotation.CalliopeCore.Helpers;
using Daedalus.Rotation.CalliopeCore.Modules;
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
/// Bard rotation.
/// </summary>
[Rotation("Calliope", JobRegistry.Bard, JobRegistry.Archer, Role = RotationRole.RangedDps)]
public sealed class Calliope : BaseRangedDpsRotation<ICalliopeContext, ICalliopeModule>
{
    public override string Name => "Calliope";

    public override uint[] SupportedJobIds => [JobRegistry.Bard, JobRegistry.Archer];

    public override DebugState DebugState => _debugState;

    protected override List<ICalliopeModule> Modules => _modules;

    public CalliopeDebugState CalliopeDebug => _calliopeDebugState;

    private readonly CalliopeDebugState _calliopeDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly CalliopeStatusHelper _statusHelper;
    private readonly RangedDpsPartyHelper _partyHelper;

    private readonly List<ICalliopeModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    // Read each frame.
    private int _soulVoice;
    private float _songTimer;
    private int _repertoire;
    private byte _currentSong;
    private int _codaCount;

    private readonly RotationScheduler _scheduler;

    public Calliope(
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

        _statusHelper = new CalliopeStatusHelper();
        _partyHelper = new RangedDpsPartyHelper(objectTable, partyList);

        _modules = new List<ICalliopeModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _soulVoice = SafeGameAccess.GetBrdSoulVoice(ErrorMetrics);
        _songTimer = SafeGameAccess.GetBrdSongTimer(ErrorMetrics);
        _repertoire = SafeGameAccess.GetBrdRepertoire(ErrorMetrics);
        _currentSong = SafeGameAccess.GetBrdCurrentSong(ErrorMetrics);
        _codaCount = SafeGameAccess.GetBrdCodaCount(ErrorMetrics);
    }

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        // Bard has no combo GCDs.
        return 0;
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: false);
    }

    protected override ICalliopeContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new CalliopeContext(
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
            debugState: _calliopeDebugState,
            soulVoice: _soulVoice,
            songTimer: _songTimer,
            repertoire: _repertoire,
            currentSong: _currentSong,
            codaCount: _codaCount,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            timelineService: _timelineService,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    protected override void SyncDebugState(ICalliopeContext context)
    {
        _debugState.PlanningState = _calliopeDebugState.PlanningState;
        _debugState.PlannedAction = _calliopeDebugState.PlannedAction;
        _debugState.DpsState = _calliopeDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _calliopeDebugState, context.Configuration.Bard.AoEMinTargets, JobAoERadiusYalms.PhysicalRanged);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(ICalliopeContext context, bool isMoving, bool inCombat)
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

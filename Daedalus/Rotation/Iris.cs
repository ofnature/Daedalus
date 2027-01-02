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
using Daedalus.Rotation.IrisCore.Context;
using Daedalus.Rotation.IrisCore.Helpers;
using Daedalus.Rotation.IrisCore.Modules;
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

/// <summary>Pictomancer rotation.</summary>
[Rotation("Iris", JobRegistry.Pictomancer, Role = RotationRole.Caster)]
public sealed class Iris : BaseCasterDpsRotation<IIrisContext, IIrisModule>
{
    public override string Name => "Iris";

    public override uint[] SupportedJobIds => [JobRegistry.Pictomancer];

    public override DebugState DebugState => _debugState;

    protected override List<IIrisModule> Modules => _modules;

    public IrisDebugState IrisDebug => _irisDebugState;

    private readonly IrisDebugState _irisDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly IrisStatusHelper _statusHelper;
    private readonly CasterPartyHelper _partyHelper;

    // Sorted by priority, lower runs first.
    private readonly List<IIrisModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private int _paletteGauge;
    private int _whitePaint;
    private byte _creatureMotif;
    private bool _hasWeaponCanvas;
    private bool _hasLandscapeCanvas;
    private bool _mogReady;
    private bool _madeenReady;

    private uint _comboAction;
    private float _comboTimer;

    private readonly RotationScheduler _scheduler;

    public Iris(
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
        IBurstWindowService? burstWindowService = null,
        IErrorMetricsService? errorMetrics = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITrainingService? trainingService = null,
        Daedalus.Services.Consumables.ITinctureDispatcher? tinctureDispatcher = null,
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null,
        ISmartAoEService? smartAoEService = null)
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
            smartAoEService: smartAoEService,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService)
    {
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new IrisStatusHelper();
        _partyHelper = new CasterPartyHelper(objectTable, partyList);

        _modules = new List<IIrisModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _paletteGauge = SafeGameAccess.GetPctPaletteGauge(ErrorMetrics);
        _whitePaint = SafeGameAccess.GetPctWhitePaint(ErrorMetrics);
        _creatureMotif = SafeGameAccess.GetPctCreatureMotif(ErrorMetrics);
        _hasWeaponCanvas = SafeGameAccess.GetPctHasWeaponCanvas(ErrorMetrics);
        _hasLandscapeCanvas = SafeGameAccess.GetPctHasLandscapeCanvas(ErrorMetrics);
        _mogReady = SafeGameAccess.GetPctMogReady(ErrorMetrics);
        _madeenReady = SafeGameAccess.GetPctMadeenReady(ErrorMetrics);

        _comboAction = SafeGameAccess.GetComboAction(ErrorMetrics);
        _comboTimer = SafeGameAccess.GetComboTimer(ErrorMetrics);
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        var hasLucid = BaseStatusHelper.HasLucidDreaming(player);
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: hasLucid);
    }

    protected override IIrisContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new IrisContext(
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
            debugState: _irisDebugState,
            paletteGauge: _paletteGauge,
            whitePaint: _whitePaint,
            creatureMotif: _creatureMotif,
            hasWeaponCanvas: _hasWeaponCanvas,
            hasLandscapeCanvas: _hasLandscapeCanvas,
            mogReady: _mogReady,
            madeenReady: _madeenReady,
            comboAction: _comboAction,
            comboTimer: _comboTimer,
            timelineService: _timelineService,
            log: Log,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            smartAoEService: SmartAoEService);
    }

    protected override void SyncDebugState(IIrisContext context)
    {
        _debugState.PlanningState = _irisDebugState.PlanningState;
        _debugState.PlannedAction = _irisDebugState.PlannedAction;
        _debugState.DpsState = _irisDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _irisDebugState, context.Configuration.Pictomancer.AoEMinTargets, JobAoERadiusYalms.Caster);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(IIrisContext context, bool isMoving, bool inCombat)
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

        // Motifs are painted out of combat on the GCD path; oGCDs wait for combat.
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

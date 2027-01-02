using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.PersephoneCore.Context;
using Daedalus.Rotation.PersephoneCore.Helpers;
using Daedalus.Rotation.PersephoneCore.Modules;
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

/// <summary>Summoner rotation.</summary>
[Rotation("Persephone", JobRegistry.Summoner, Role = RotationRole.Caster)]
public sealed class Persephone : BaseCasterDpsRotation<IPersephoneContext, IPersephoneModule>
{
    public override string Name => "Persephone";

    public override uint[] SupportedJobIds => [JobRegistry.Summoner];

    public override DebugState DebugState => _debugState;

    protected override List<IPersephoneModule> Modules => _modules;

    public PersephoneDebugState PersephoneDebug => _persephoneDebugState;

    private readonly PersephoneDebugState _persephoneDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly PersephoneStatusHelper _statusHelper;
    private readonly PersephonePartyHelper _partyHelper;

    private readonly List<IPersephoneModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private readonly IJobGauges _jobGauges;

    // Gauge values, read each frame.
    private int _aetherflowStacks;
    private int _attunement;
    private int _attunementStacks;
    private float _attunementTimer;
    private float _summonTimer;
    private bool _ifritReady;
    private bool _titanReady;
    private bool _garudaReady;

    private bool _isBahamutActive;
    private bool _isPhoenixActive;
    private bool _isSolarBahamutActive;

    private bool _hasUsedEnkindleThisPhase;
    private bool _hasUsedAstralFlowThisPhase;
    private float _lastDemiSummonTimer;

    private readonly RotationScheduler _scheduler;

    public Persephone(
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
        _jobGauges = jobGauges;
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new PersephoneStatusHelper();
        _partyHelper = new PersephonePartyHelper(objectTable, partyList);

        _modules = new List<IPersephoneModule>
        {
            new ResurrectionModule(),
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        var gauge = _jobGauges.Get<SMNGauge>();

        _aetherflowStacks = gauge.AetherflowStacks;
        _attunement = (int)gauge.AttunementType;
        _attunementStacks = gauge.AttunementCount;
        _attunementTimer = gauge.AttunementTimerRemaining / 1000f;
        _summonTimer = gauge.SummonTimerRemaining / 1000f;
        _ifritReady = gauge.IsIfritReady;
        _titanReady = gauge.IsTitanReady;
        _garudaReady = gauge.IsGarudaReady;

        if (_summonTimer > 0 && _lastDemiSummonTimer <= 0)
        {
            _hasUsedEnkindleThisPhase = false;
            _hasUsedAstralFlowThisPhase = false;
        }

        // Re-probed every frame: a probe on the summon frame can read a stale Astral Flow button.
        (_isBahamutActive, _isPhoenixActive, _isSolarBahamutActive) = UpdateDemiPhaseLatch(
            timerActive: _summonTimer > 0,
            actionService: ActionService,
            current: (_isBahamutActive, _isPhoenixActive, _isSolarBahamutActive));

        _lastDemiSummonTimer = _summonTimer;
    }

    /// <summary>
    /// While the summon timer runs, an Astral Flow probe that names a phase overwrites the flags and an empty
    /// one (the button reverts once Deathflare, Rekindle or Sunflare is spent) keeps them; timer down clears them.
    /// </summary>
    internal static (bool Bahamut, bool Phoenix, bool SolarBahamut) UpdateDemiPhaseLatch(
        bool timerActive,
        IActionService actionService,
        (bool Bahamut, bool Phoenix, bool SolarBahamut) current)
    {
        if (!timerActive)
            return (false, false, false);

        SMNActions.ResolveDemiPhase(actionService, out var bahamut, out var phoenix, out var solar);
        return bahamut || phoenix || solar ? (bahamut, phoenix, solar) : current;
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        var hasLucid = BaseStatusHelper.HasLucidDreaming(player);
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: hasLucid);
    }

    protected override IPersephoneContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new PersephoneContext(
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
            debugState: _persephoneDebugState,
            aetherflowStacks: _aetherflowStacks,
            attunement: _attunement,
            attunementStacks: _attunementStacks,
            attunementTimer: _attunementTimer,
            summonTimer: _summonTimer,
            ifritReady: _ifritReady,
            titanReady: _titanReady,
            garudaReady: _garudaReady,
            isBahamutActive: _isBahamutActive,
            isPhoenixActive: _isPhoenixActive,
            isSolarBahamutActive: _isSolarBahamutActive,
            hasUsedEnkindleThisPhase: _hasUsedEnkindleThisPhase,
            hasUsedAstralFlowThisPhase: _hasUsedAstralFlowThisPhase,
            timelineService: _timelineService,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    protected override void SyncDebugState(IPersephoneContext context)
    {
        _debugState.PlanningState = _persephoneDebugState.PlanningState;
        _debugState.PlannedAction = _persephoneDebugState.PlannedAction;
        _debugState.DpsState = _persephoneDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _persephoneDebugState, context.Configuration.Summoner.AoEMinTargets, JobAoERadiusYalms.Caster);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(IPersephoneContext context, bool isMoving, bool inCombat)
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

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
using Daedalus.Rotation.ZeusCore.Context;
using Daedalus.Rotation.ZeusCore.Helpers;
using Daedalus.Rotation.ZeusCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Party;
using Daedalus.Services.Positional;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

[Rotation("Zeus", JobRegistry.Dragoon, JobRegistry.Lancer, Role = RotationRole.MeleeDps)]
public sealed class Zeus : BaseMeleeDpsRotation<IZeusContext, IZeusModule>
{
    public override string Name => "Zeus";

    public override uint[] SupportedJobIds => [JobRegistry.Dragoon, JobRegistry.Lancer];

    public override DebugState DebugState => _debugState;

    protected override List<IZeusModule> Modules => _modules;

    public ZeusDebugState ZeusDebug => _zeusDebugState;

    private readonly ZeusDebugState _zeusDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly ZeusStatusHelper _statusHelper;
    private readonly MeleeDpsPartyHelper _partyHelper;

    private readonly List<IZeusModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private int _firstmindsFocus;
    private int _eyeCount;
    private bool _isLifeOfDragonActive;
    private float _lifeOfDragonRemaining;

    private readonly DelegatePositionalAnticipationProvider _positionalAnticipationProvider;

    private readonly RotationScheduler _scheduler;

    public Zeus(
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
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _positionalAnticipationProvider = new DelegatePositionalAnticipationProvider(() =>
        {
            var player = ObjectTable.LocalPlayer;
            return player == null ? null : ResolveNextRequiredPositional(player);
        });
        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new ZeusStatusHelper();
        _partyHelper = new MeleeDpsPartyHelper(objectTable, partyList);

        _modules = new List<IZeusModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _firstmindsFocus = SafeGameAccess.GetDrgFirstmindsFocus(ErrorMetrics);
        _eyeCount = SafeGameAccess.GetDrgEyeCount(ErrorMetrics);
        _isLifeOfDragonActive = SafeGameAccess.IsDrgLifeOfDragonActive(ErrorMetrics);
        _lifeOfDragonRemaining = SafeGameAccess.GetDrgLifeOfDragonTimer(ErrorMetrics);
    }

    /// <summary>
    /// Chaotic Spring and Wheeling Thrust are rear, Fang and Claw is flank. They are combo steps, so the next
    /// positional follows from the last combo action (base and upgrade ids).
    /// </summary>
    protected override PositionalType? GetNextRequiredPositional()
    {
        var player = ObjectTable.LocalPlayer;
        if (player == null) return null;

        return ComputeNextPositional(LastComboAction);
    }

    internal static PositionalType? ComputeNextPositional(uint lastComboAction) => lastComboAction switch
    {
        87 or 36955 => PositionalType.Rear,   // Disembowel / Spiral Blow → Chaotic Spring (rear)
        88 or 25772 => PositionalType.Rear,   // Chaos Thrust / Chaotic Spring → Wheeling Thrust (rear)
        84 or 25771 => PositionalType.Flank,  // Full Thrust / Heavens' Thrust → Fang and Claw (flank)
        _ => null,
    };

    protected override IPositionalAnticipationProvider? GetPositionalAnticipationProvider()
        => _positionalAnticipationProvider;

    protected override bool IsPositionalMovementEnabled()
        => Configuration.Dragoon.EnablePositionalMovement || Configuration.Dragoon.EnforcePositionals;

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboTimer <= 0 || comboAction == 0)
            return 0;

        return comboAction switch
        {
            // The game reports the executed id, so every step lists base and upgrade ids; a missing one resets the combo.
            75 or 16479 => 1,     // True Thrust / Raiden Thrust
            78 or 36954 => 2,     // Vorpal Thrust / Lance Barrage
            87 or 36955 => 2,     // Disembowel / Spiral Blow
            84 or 25771 => 3,  // Full Thrust / Heavens' Thrust
            88 or 25772 => 3,  // Chaos Thrust / Chaotic Spring

            86 or 25770 => 1,     // Doom Spike / Draconian Fury
            7397 => 2,   // Sonic Thrust
            16477 => 3,  // Coerthan Torment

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

    protected override IZeusContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new ZeusContext(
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
            debugState: _zeusDebugState,
            firstmindsFocus: _firstmindsFocus,
            eyeCount: _eyeCount,
            isLifeOfDragonActive: _isLifeOfDragonActive,
            lifeOfDragonRemaining: _lifeOfDragonRemaining,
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

    protected override void SyncDebugState(IZeusContext context)
    {
        _debugState.PlanningState = _zeusDebugState.PlanningState;
        _debugState.PlannedAction = _zeusDebugState.PlannedAction;
        _debugState.DpsState = _zeusDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _zeusDebugState, context.Configuration.Dragoon.AoEMinTargets, JobAoERadiusYalms.Melee);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(IZeusContext context, bool isMoving, bool inCombat)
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

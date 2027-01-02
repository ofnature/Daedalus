using System;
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
using Daedalus.Rotation.NikeCore.Context;
using Daedalus.Rotation.NikeCore.Helpers;
using Daedalus.Rotation.NikeCore.Modules;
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

/// <summary>
/// Samurai rotation.
/// </summary>
[Rotation("Nike", JobRegistry.Samurai, Role = RotationRole.MeleeDps)]
public sealed class Nike : BaseMeleeDpsRotation<INikeContext, INikeModule>
{
    public override string Name => "Nike";

    public override uint[] SupportedJobIds => [JobRegistry.Samurai];

    public override DebugState DebugState => _debugState;

    protected override List<INikeModule> Modules => _modules;

    public NikeDebugState NikeDebug => _nikeDebugState;

    private readonly NikeDebugState _nikeDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly NikeStatusHelper _statusHelper;
    private readonly MeleeDpsPartyHelper _partyHelper;

    // Sorted by priority, lower runs first.
    private readonly List<INikeModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    // Gauge values, read each frame.
    private int _kenki;
    private SAMActions.SenType _sen;
    private int _meditation;

    private readonly RotationScheduler _scheduler;

    private readonly SamuraiPositionalAnticipationProvider _positionalAnticipationProvider;

    public Nike(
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
        SamuraiPositionalAnticipationProvider samuraiPositionalAnticipationProvider,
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
        _positionalAnticipationProvider = samuraiPositionalAnticipationProvider;
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new NikeStatusHelper();
        _partyHelper = new MeleeDpsPartyHelper(objectTable, partyList);

        // Buff=20, Damage=30. A future DefensiveModule should take 15.
        _modules = new List<INikeModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _kenki = SafeGameAccess.GetSamKenki(ErrorMetrics);
        _sen = (SAMActions.SenType)SafeGameAccess.GetSamSen(ErrorMetrics);
        _meditation = SafeGameAccess.GetSamMeditation(ErrorMetrics);
    }

    /// <summary>
    /// SAM positionals: Gekko = rear (after Jinpu), Kasha = flank (after Shifu).
    /// </summary>
    protected override PositionalType? GetNextRequiredPositional()
    {
        return LastComboAction switch
        {
            7478 => PositionalType.Rear,   // Jinpu, next is Gekko
            7479 => PositionalType.Flank,  // Shifu, next is Kasha
            _ => null,
        };
    }

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    protected override IPositionalAnticipationProvider? GetPositionalAnticipationProvider()
        => _positionalAnticipationProvider;

    protected override bool IsPositionalMovementEnabled()
        => Configuration.Samurai.EnablePositionalMovement;

    // Still gated by the global Nav Control "boundary camping" switch, off by default.
    protected override bool IsPositionalArcRolloutEnabled => true;

    protected override PositionalAnticipationContext CreatePositionalAnticipationContext(IPlayerCharacter player)
    {
        var hasGetsu = (_sen & SAMActions.SenType.Getsu) != 0;
        var hasKa = (_sen & SAMActions.SenType.Ka) != 0;
        var hasSetsu = (_sen & SAMActions.SenType.Setsu) != 0;

        return new PositionalAnticipationContext(
            LastComboAction,
            player.Level,
            HasStatusEffect(player, 1250), // True North
            TargetHasPositionalImmunity,
            IsAtRear,
            IsAtFlank,
            HasMeikyoShisui: _statusHelper.HasMeikyoShisui(player),
            HasGetsuSen: hasGetsu,
            HasKaSen: hasKa,
            HasSetsuSen: hasSetsu,
            SuppressMeikyoAnticipation: !Configuration.Samurai.EnableMeikyoShisui,
            HasFugetsu: _statusHelper.HasFugetsu(player),
            FugetsuRemainingSeconds: _statusHelper.GetFugetsuRemaining(player),
            HasFuka: _statusHelper.HasFuka(player),
            FukaRemainingSeconds: _statusHelper.GetFukaRemaining(player));
    }

    private static bool HasStatusEffect(Dalamud.Game.ClientState.Objects.Types.IBattleChara player, uint statusId)
    {
        foreach (var s in player.StatusList)
            if (s.StatusId == statusId) return true;
        return false;
    }

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboTimer <= 0)
            return 0;

        return comboAction switch
        {
            7477 => 1, // Hakaze
            36963 => 1, // Gyofu

            7478 => 2, // Jinpu
            7479 => 2, // Shifu

            7483 => 1, // Fuga
            25780 => 1, // Fuko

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

    protected override INikeContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new NikeContext(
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
            debugState: _nikeDebugState,
            kenki: _kenki,
            sen: _sen,
            meditation: _meditation,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            isAtRear: IsAtRear,
            isAtFlank: IsAtFlank,
            targetHasPositionalImmunity: TargetHasPositionalImmunity,
            lastIaijutsu: SAMActions.IaijutsuType.None,
            timelineService: _timelineService,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    protected override void SyncDebugState(INikeContext context)
    {
        _debugState.PlanningState = _nikeDebugState.PlanningState;
        _debugState.PlannedAction = _nikeDebugState.PlannedAction;
        _debugState.DpsState = _nikeDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _nikeDebugState, context.Configuration.Samurai.AoEMinTargets, JobAoERadiusYalms.Melee);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(INikeContext context, bool isMoving, bool inCombat)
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

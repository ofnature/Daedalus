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
using Daedalus.Rotation.EchidnaCore.Context;
using Daedalus.Rotation.EchidnaCore.Helpers;
using Daedalus.Rotation.EchidnaCore.Modules;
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

/// <summary>Viper rotation.</summary>
[Rotation("Echidna", JobRegistry.Viper, Role = RotationRole.MeleeDps)]
public sealed class Echidna : BaseMeleeDpsRotation<IEchidnaContext, IEchidnaModule>
{
    public override string Name => "Echidna";

    public override uint[] SupportedJobIds => [JobRegistry.Viper];

    public override DebugState DebugState => _debugState;

    protected override List<IEchidnaModule> Modules => _modules;

    public EchidnaDebugState EchidnaDebug => _echidnaDebugState;

    private readonly EchidnaDebugState _echidnaDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly EchidnaStatusHelper _statusHelper;
    private readonly MeleeDpsPartyHelper _partyHelper;

    private readonly List<IEchidnaModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private int _serpentOffering;
    private int _anguineTribute;
    private int _rattlingCoils;
    private VPRActions.DreadCombo _dreadCombo;
    private VPRActions.SerpentCombo _serpentCombo;

    private readonly DelegatePositionalAnticipationProvider _positionalAnticipationProvider;

    private readonly RotationScheduler _scheduler;

    public Echidna(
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

        _statusHelper = new EchidnaStatusHelper();
        _partyHelper = new MeleeDpsPartyHelper(objectTable, partyList);

        _modules = new List<IEchidnaModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override void ReadGaugeValues()
    {
        _serpentOffering = SafeGameAccess.GetVprSerpentOffering(ErrorMetrics);
        _anguineTribute = SafeGameAccess.GetVprAnguineTribute(ErrorMetrics);
        _rattlingCoils = SafeGameAccess.GetVprRattlingCoilStacks(ErrorMetrics);
        _dreadCombo = (VPRActions.DreadCombo)SafeGameAccess.GetVprDreadCombo(ErrorMetrics);
        _serpentCombo = (VPRActions.SerpentCombo)SafeGameAccess.GetVprSerpentCombo(ErrorMetrics);
    }

    /// <summary>
    /// Hunter's Coil is flank and Swiftskin's Coil rear; Flanksting/Flanksbane are flank, Hindsting/Hindsbane rear.
    /// The twinblade chain outranks the dual-wield step, as in TryPushTwinbladeCombo.
    /// </summary>
    protected override PositionalType? GetNextRequiredPositional()
    {
        var player = ObjectTable.LocalPlayer;
        if (player == null) return null;

        var hasRearVenom = false;
        var hasFlankVenom = false;
        foreach (var s in player.StatusList)
        {
            if (s.StatusId is VPRActions.StatusIds.HindstungVenom or VPRActions.StatusIds.HindsbaneVenom)
                hasRearVenom = true;
            else if (s.StatusId is VPRActions.StatusIds.FlankstungVenom or VPRActions.StatusIds.FlanksbaneVenom)
                hasFlankVenom = true;
        }

        return ComputeNextPositional(_dreadCombo, LastComboAction, hasRearVenom, hasFlankVenom);
    }

    internal static PositionalType? ComputeNextPositional(
        VPRActions.DreadCombo dreadCombo,
        uint lastComboAction,
        bool hasRearVenom,
        bool hasFlankVenom)
    {
        switch (dreadCombo)
        {
            case VPRActions.DreadCombo.DreadwindyReady:
            case VPRActions.DreadCombo.HunterCoilReady:
                return PositionalType.Flank; // Hunter's Coil next
            case VPRActions.DreadCombo.SwiftskinCoilReady:
                return PositionalType.Rear;  // Swiftskin's Coil next
        }

        // Finisher step after Hunter's Sting (34608) or Swiftskin's Sting (34609): the venom decides.
        if (lastComboAction is not (34608 or 34609)) return null;
        if (hasRearVenom) return PositionalType.Rear;
        if (hasFlankVenom) return PositionalType.Flank;
        return PositionalType.Flank; // no venom: Flanksting
    }

    protected override IPositionalAnticipationProvider? GetPositionalAnticipationProvider()
        => _positionalAnticipationProvider;

    protected override bool IsPositionalMovementEnabled()
        => Configuration.Viper.EnablePositionalMovement || Configuration.Viper.EnforcePositionals;

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboTimer <= 0)
            return 0;

        return comboAction switch
        {
            34606 => 1, // Steel Fangs
            34607 => 1, // Reaving Fangs

            34608 => 2, // Hunter's Sting
            34609 => 2, // Swiftskin's Sting

            34614 => 1, // Steel Maw
            34615 => 1, // Reaving Maw

            34616 => 2, // Hunter's Bite
            34617 => 2, // Swiftskin's Bite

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

    protected override IEchidnaContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new EchidnaContext(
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
            debugState: _echidnaDebugState,
            serpentOffering: _serpentOffering,
            anguineTribute: _anguineTribute,
            rattlingCoils: _rattlingCoils,
            dreadCombo: _dreadCombo,
            serpentCombo: _serpentCombo,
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

    protected override void SyncDebugState(IEchidnaContext context)
    {
        _debugState.PlanningState = _echidnaDebugState.PlanningState;
        _debugState.PlannedAction = _echidnaDebugState.PlannedAction;
        _debugState.DpsState = _echidnaDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _echidnaDebugState, context.Configuration.Viper.AoEMinTargets, JobAoERadiusYalms.Melee);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(IEchidnaContext context, bool isMoving, bool inCombat)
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

using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.JobGauge.Types;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.HephaestusCore.Context;
using Daedalus.Rotation.HephaestusCore.Helpers;
using Daedalus.Rotation.HephaestusCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Party;
using Daedalus.Services.Tank;
using Daedalus.Services.Targeting;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

/// <summary>Gunbreaker rotation.</summary>
[Rotation("Hephaestus", JobRegistry.Gunbreaker, Role = RotationRole.Tank)]
public sealed class Hephaestus : BaseTankRotation<IHephaestusContext, IHephaestusModule>
{
    /// <inheritdoc />
    public override string Name => "Hephaestus";

    /// <inheritdoc />
    public override uint[] SupportedJobIds => [JobRegistry.Gunbreaker];

    /// <inheritdoc />
    public override DebugState DebugState => _debugState;

    /// <inheritdoc />
    protected override List<IHephaestusModule> Modules => _modules;

    public HephaestusDebugState HephaestusDebug => _hephaestusDebugState;

    private readonly HephaestusDebugState _hephaestusDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly HephaestusStatusHelper _statusHelper;
    private readonly HephaestusPartyHelper _partyHelper;

    // Sorted by priority, lower runs first.
    private readonly List<IHephaestusModule> _modules;

    private readonly ITrainingService? _trainingService;

    private readonly IBurstWindowService? _burstWindowService;

    private readonly IJobGauges _jobGauges;

    private int _gnashingFangStep;

    // 0 = none, 1 = Noble Blood next, 2 = Lion Heart next.
    private int _reignComboStep;

    private readonly RotationScheduler _scheduler;

    public Hephaestus(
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
        IEnmityService enmityService,
        ITankCooldownService tankCooldownService,
        IJobGauges jobGauges,
        ITimelineService? timelineService = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITrainingService? trainingService = null,
        IErrorMetricsService? errorMetrics = null,
        IBurstWindowService? burstWindowService = null,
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
            enmityService,
            tankCooldownService,
            timelineService,
            partyCoordinationService,
            errorMetrics,
            tinctureDispatcher,
            pullIntentService)
    {
        _trainingService = trainingService;
        _burstWindowService = burstWindowService;
        _jobGauges = jobGauges;

        _scheduler = new RotationScheduler(
            actionService,
            jobGauges,
            configuration,
            timelineService,
            errorMetrics);

        _statusHelper = new HephaestusStatusHelper();
        _partyHelper = new HephaestusPartyHelper(objectTable, partyList);

        _modules = new List<IHephaestusModule>
        {
            new EnmityModule(),
            new MitigationModule(),
            new BuffModule(_burstWindowService),
            new DamageModule(),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    /// <inheritdoc />
    protected override int ReadGaugeValue()
    {
        // Cartridges, 0-3.
        return SafeGameAccess.GetGnbCartridges(ErrorMetrics);
    }

    /// <inheritdoc />
    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboAction == 0 || comboTimer <= 0)
            return 0;

        if (comboAction == GNBActions.KeenEdge.ActionId)
            return 1;

        if (comboAction == GNBActions.BrutalShell.ActionId)
            return 2;

        if (comboAction == GNBActions.DemonSlice.ActionId)
            return 1;

        return 0;
    }

    /// <inheritdoc />
    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: false);
    }

    /// <inheritdoc />
    protected override IHephaestusContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        UpdateGnashingFangStep();

        UpdateReignComboStep();

        return new HephaestusContext(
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
            enmityService: EnmityService,
            tankCooldownService: TankCooldownService,
            statusHelper: _statusHelper,
            partyHelper: _partyHelper,
            debugState: _hephaestusDebugState,
            cartridges: GaugeValue,
            gnashingFangStep: _gnashingFangStep,
            reignComboStep: _reignComboStep,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            timelineService: TimelineService,
            partyCoordinationService: PartyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    // AmmoComboStep: 0 = none, 1 = Savage Claw next, 2 = Wicked Talon next,
    // 3 = Noble Blood next, 4 = Lion Heart next.
    internal static (int gnashingFang, int reign) ComputeStepsFromAmmoCombo(byte ammoComboStep)
    {
        int gnashingFang = ammoComboStep switch { 1 => 1, 2 => 2, _ => 0 };
        int reign = ammoComboStep switch { 3 => 1, 4 => 2, _ => 0 };
        return (gnashingFang, reign);
    }

    // Updates both chains from the gauge. Action replacement on Reign of Beasts does not
    // advance, so the gauge is the only reliable source for Noble Blood and Lion Heart.
    private void UpdateGnashingFangStep()
    {
        byte step;
        try
        {
            step = _jobGauges.Get<GNBGauge>().AmmoComboStep;
        }
        catch
        {
            ErrorMetrics?.RecordError("Hephaestus", "Failed to read GNB AmmoComboStep");
            _gnashingFangStep = 0;
            _reignComboStep = 0;
            return;
        }

        (_gnashingFangStep, _reignComboStep) = ComputeStepsFromAmmoCombo(step);
    }

    private void UpdateReignComboStep() { }

    /// <inheritdoc />
    protected override void ExecuteModules(IHephaestusContext context, bool isMoving, bool inCombat)
    {
        context.Debug.PauseReason = "";

        // Same safety pauses as BaseRotation's loop.
        if (Configuration.Targeting.PauseAllOnStandStillPunisher
            && PlayerSafetyHelper.IsStandStillPunisherActive(context.Player))
        {
            context.Debug.PauseReason = "Stand-still punisher (Pyretic) — all actions paused";
            return;
        }
        if (Configuration.Targeting.PauseOnPlayerChannel
            && PlayerSafetyHelper.IsPlayerIntentChannelActive(context.Player))
        {
            context.Debug.PauseReason = "Player channel/stance active — all actions paused";
            return;
        }

        if (!inCombat)
            context.Debug.PauseReason = "Not in combat (rotation idle)";

        if (TryDispatchTincture(context, inCombat)) return;

        _scheduler.Reset();
        foreach (var module in _modules)
        {
            module.CollectCandidates(context, _scheduler, isMoving);
        }

        // Out of combat the only oGCD candidate is tank stance. CanExecuteOgcd reports no weave slot
        // while the GCD is idle, so out-of-combat dispatch skips that check.
        if (!inCombat || ActionService.CanExecuteOgcd)
        {
            _scheduler.DispatchOgcd(context);
        }
        if (ActionService.CanExecuteGcd)
        {
            var gcd = _scheduler.DispatchGcd(context);
            if (StuckReasonHelper.Describe(gcd.Dispatched, gcd.GateFailReasons) is { } stuck)
                context.Debug.DamageState = stuck;
        }

        UpdateModuleDebugStates(context);
    }

    /// <inheritdoc />
    protected override void SyncDebugState(IHephaestusContext context)
    {
        _debugState.PlanningState = _hephaestusDebugState.DamageState;
        _debugState.PlannedAction = _hephaestusDebugState.PlannedAction;
        _debugState.DpsState = _hephaestusDebugState.DamageState;
        _debugState.DefensiveState = _hephaestusDebugState.MitigationState;
        EnemyPackDebugHelper.SyncAoEDps(_debugState, _hephaestusDebugState, context.Configuration.Tank.GetEffectiveAoEMinTargets(JobRegistry.Gunbreaker), JobAoERadiusYalms.Tank);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(context.CurrentTarget, context.TargetingService);
    }

    #endregion
}

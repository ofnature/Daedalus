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
using Daedalus.Rotation.ThemisCore.Context;
using Daedalus.Rotation.ThemisCore.Helpers;
using Daedalus.Rotation.ThemisCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Combat;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Party;
using Daedalus.Services.Tank;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

[Rotation("Themis", JobRegistry.Paladin, JobRegistry.Gladiator, Role = RotationRole.Tank)]
public sealed class Themis : BaseTankRotation<IThemisContext, IThemisModule>
{
    public override string Name => "Themis";

    public override uint[] SupportedJobIds => [JobRegistry.Paladin, JobRegistry.Gladiator];

    public override DebugState DebugState => _debugState;

    protected override List<IThemisModule> Modules => _modules;

    public ThemisDebugState ThemisDebug => _themisDebugState;

    private readonly ThemisDebugState _themisDebugState = new();
    private readonly DebugState _debugState = new();
    private readonly ThemisStatusHelper _statusHelper;
    private readonly ThemisPartyHelper _partyHelper;
    private readonly ITrainingService? _trainingService;
    private readonly IBurstWindowService? _burstWindowService;
    private readonly ITimeToKillService? _timeToKillService;
    private readonly List<IThemisModule> _modules;

    private readonly RotationScheduler _scheduler;

    public Themis(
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
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null,
        ITimeToKillService? timeToKillService = null,
        Daedalus.Services.Positional.Navigation.IPositionalMovementService? positionalMovementService = null)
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
            pullIntentService,
            positionalMovementService)
    {
        _trainingService = trainingService;
        _burstWindowService = burstWindowService;
        _timeToKillService = timeToKillService;

        _scheduler = new RotationScheduler(
            actionService,
            jobGauges,
            configuration,
            timelineService,
            errorMetrics);

        _statusHelper = new ThemisStatusHelper();
        _partyHelper = new ThemisPartyHelper(objectTable, partyList);

        _modules = new List<IThemisModule>
        {
            new EnmityModule(),
            new MitigationModule(),
            new BuffModule(_burstWindowService),
            new DamageModule(),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    protected override Daedalus.Models.Action.ActionDefinition? RangedGcdAction => PLDActions.ShieldLob;

    protected override int ReadGaugeValue()
    {
        return SafeGameAccess.GetPldOathGauge(ErrorMetrics);
    }

    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboAction == 0 || comboTimer <= 0)
            return 0;

        if (comboAction == PLDActions.FastBlade.ActionId)
            return 2;

        if (comboAction == PLDActions.RiotBlade.ActionId)
            return 3;

        if (comboAction == PLDActions.TotalEclipse.ActionId)
            return 2;

        return 0;
    }

    /// <summary>Mid-combo the Total Eclipse button replacement decides; otherwise the learned status does.</summary>
    internal static bool IsProminenceAvailable(IActionService actionService, byte level)
    {
        if (actionService.GetAdjustedActionId(PLDActions.TotalEclipse.ActionId) == PLDActions.Prominence.ActionId)
            return true;

        return ActionAvailability.MeetsLevelAndLearned(level, actionService, PLDActions.Prominence);
    }

    /// <summary>
    /// Total Eclipse cast, Prominence pending. Prominence is a separate action, not a button replacement,
    /// so this reads combo state; the WasLastGcd check stops Prominence being picked again once it fires.
    /// </summary>
    internal static bool IsInAoECombo(IActionService actionService, uint lastComboAction, float comboTimeRemaining)
    {
        if (comboTimeRemaining <= 0 || lastComboAction != PLDActions.TotalEclipse.ActionId)
            return false;

        return !actionService.WasLastGcd(PLDActions.Prominence.ActionId);
    }

    internal static bool IsInSingleTargetCombo(uint lastComboAction, float comboTimeRemaining) =>
        comboTimeRemaining > 0 &&
        (lastComboAction == PLDActions.FastBlade.ActionId ||
         lastComboAction == PLDActions.RiotBlade.ActionId);

    /// <summary>Atonement chain or Divine Might is up, which Royal Authority or Total Eclipse would overwrite.</summary>
    internal static bool HasUnspentFillerProcs(IThemisContext context) =>
        context.AtonementStep > 0 || context.HasDivineMight;

    /// <summary>Requiescat becomes Imperator at Lv96.</summary>
    internal static uint ResolveMagicPhaseActionId(IActionService actionService) =>
        actionService.GetAdjustedActionId(PLDActions.Requiescat.ActionId);

    internal static bool IsMagicPhaseActionReady(IThemisContext context)
    {
        if (!context.Configuration.Tank.EnableRequiescat) return false;
        if (context.Player.Level < PLDActions.Requiescat.MinLevel) return false;
        return context.ActionService.IsActionReady(ResolveMagicPhaseActionId(context.ActionService));
    }

    /// <summary>Sepulchre &gt; Supplication &gt; Atonement; Divine Might Holy Spirit uses 4, between the last two.</summary>
    internal static int AtonementChainPriority(int atonementStep) => atonementStep switch
    {
        3 => 2,
        2 => 3,
        1 => 5,
        _ => 6,
    };

    /// <summary>From the button replacement and Atonement Ready: 1 = Atonement, 2 = Supplication, 3 = Sepulchre, 0 = none.</summary>
    internal static int ComputeAtonementStep(
        IActionService actionService,
        ThemisStatusHelper statusHelper,
        IPlayerCharacter player,
        byte level)
    {
        if (level < PLDActions.Atonement.MinLevel)
            return 0;

        var adjusted = actionService.GetAdjustedActionId(PLDActions.Atonement.ActionId);

        if (level >= PLDActions.Sepulchre.MinLevel && adjusted == PLDActions.Sepulchre.ActionId)
            return 3;

        if (level >= PLDActions.Supplication.MinLevel && adjusted == PLDActions.Supplication.ActionId)
            return 2;

        if (statusHelper.HasAtonementReady(player))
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

    protected override IThemisContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new ThemisContext(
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
            debugState: _themisDebugState,
            oathGauge: GaugeValue,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            timelineService: TimelineService,
            partyCoordinationService: PartyCoordinationService,
            trainingService: _trainingService,
            timeToKillService: _timeToKillService,
            log: Log);
    }

    protected override void ExecuteModules(IThemisContext context, bool isMoving, bool inCombat)
    {
        // Read by the Why Stuck panel.
        context.Debug.PauseReason = "";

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
        {
            context.Debug.PauseReason = "Not in combat (rotation idle)";
            // No return: modules gate on InCombat themselves.
        }

        if (TryDispatchTincture(context, inCombat)) return;

        _scheduler.Reset();
        foreach (var module in _modules)
        {
            module.CollectCandidates(context, _scheduler, isMoving);
        }

        // Out of combat the only oGCD candidate is the tank stance, and CanExecuteOgcd reports no weave
        // slots while the GCD is idle, so it is skipped there.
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
    }

    protected override void SyncDebugState(IThemisContext context)
    {
        _debugState.PlanningState = $"GCD:{_themisDebugState.GcdState} Rem:{_themisDebugState.GcdRemaining:F2}s Combat:{_themisDebugState.InCombat} CanGCD:{_themisDebugState.CanExecuteGcd} Tgt:{_themisDebugState.CurrentTarget}";
        _debugState.PlannedAction = _themisDebugState.PlannedAction;
        _debugState.DpsState = _themisDebugState.DamageState;
        _debugState.DefensiveState = _themisDebugState.MitigationState;
        EnemyPackDebugHelper.SyncAoEDps(_debugState, _themisDebugState, context.Configuration.Tank.GetEffectiveAoEMinTargets(JobRegistry.Paladin), JobAoERadiusYalms.Tank);
        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(context.CurrentTarget, context.TargetingService);
    }

    #endregion
}

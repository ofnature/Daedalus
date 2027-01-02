using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.AthenaCore.Context;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.AthenaCore.Helpers;
using Daedalus.Rotation.AthenaCore.Modules;
using Daedalus.Rotation.Base;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Scholar;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

/// <summary>Scholar rotation.</summary>
[Rotation("Athena", JobRegistry.Scholar, JobRegistry.Arcanist, Role = RotationRole.Healer)]
public sealed class Athena : BaseHealerRotation<IAthenaContext, IAthenaModule>
{
    public override string Name => "Athena";

    public override uint[] SupportedJobIds => [JobRegistry.Scholar, JobRegistry.Arcanist];

    public override DebugState DebugState => _debugState;

    protected override List<IAthenaModule> Modules => _modules;

    protected override HealerPartyHelper HealerParty => _partyHelper;

    public AthenaDebugState AthenaDebug => _debugState;

    private readonly AetherflowTrackingService _aetherflowService;
    private readonly FairyGaugeService _fairyGaugeService;
    private readonly FairyStateManager _fairyStateManager;

    private readonly AthenaDebugState _debugState = new();

    private readonly AthenaStatusHelper _statusHelper;
    private readonly AthenaPartyHelper _partyHelper;

    private readonly ITimelineService? _timelineService;

    private readonly ITrainingService? _trainingService;

    private readonly List<IAthenaModule> _modules;

    private readonly RotationScheduler _scheduler;

    public Athena(
        IPluginLog log,
        IActionTracker actionTracker,
        CombatEventService combatEventService,
        IDamageIntakeService damageIntakeService,
        IDamageTrendService damageTrendService,
        Configuration configuration,
        IObjectTable objectTable,
        IPartyList partyList,
        TargetingService targetingService,
        HpPredictionService hpPredictionService,
        ActionService actionService,
        PlayerStatsService playerStatsService,
        DebuffDetectionService debuffDetectionService,
        ICooldownPlanner cooldownPlanner,
        HealingSpellSelector healingSpellSelector,
        ShieldTrackingService shieldTrackingService,
        IJobGauges jobGauges,
        ITimelineService? timelineService = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITrainingService? trainingService = null,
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
            healingSpellSelector,
            cooldownPlanner,
            shieldTrackingService,
            partyCoordinationService,
            errorMetrics,
            tinctureDispatcher,
            pullIntentService)
    {
        _timelineService = timelineService;

        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);
        _scheduler.TargetingService = targetingService; // enables the corpse hard-target swap for raises

        _aetherflowService = new AetherflowTrackingService();
        _fairyGaugeService = new FairyGaugeService();
        _fairyStateManager = new FairyStateManager(objectTable);

        _statusHelper = new AthenaStatusHelper();
        _partyHelper = new AthenaPartyHelper(objectTable, partyList, hpPredictionService, configuration, _statusHelper);

        _modules = new List<IAthenaModule>
        {
            new FairyModule(),
            new ResurrectionModule(),
            new HealingModule(),
            new DefensiveModule(),
            new BuffModule(),
            new DamageModule(),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));

        PartyCoordinationService?.DeclareHealerRole(JobRegistry.Scholar, Configuration.PartyCoordination.PreferredHealerRole);

        Log.Info("Athena (Scholar) rotation initialized");
    }

    protected override void BroadcastHealerGaugeState(IPlayerCharacter player)
    {
        var aetherflow = _aetherflowService.CurrentStacks;
        var fairyGauge = _fairyGaugeService.CurrentGauge;
        PartyCoordinationService?.BroadcastGaugeState(JobRegistry.Scholar, aetherflow, fairyGauge, 0);
    }

    #region Abstract Implementation

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            AthenaStatusHelper.HasLucidDreaming(player));
    }

    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        base.UpdateJobSpecificServices(player, inCombat);

        _debugState.AetherflowStacks = _aetherflowService.CurrentStacks;
        _debugState.FairyGauge = _fairyGaugeService.CurrentGauge;
        _debugState.FairyState = _fairyStateManager.CurrentState.ToString();
        _debugState.PlayerHpPercent = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;

        // The shared snapshot fields are named for White Mage; Scholar reuses them.
        _debugState.AoEStatus = _debugState.AoEHealState;
        _debugState.LilyCount = _debugState.AetherflowStacks;
        _debugState.BloodLilyCount = _debugState.FairyGauge / 33;
        _debugState.LilyStrategy = _debugState.AetherflowState;
    }

    protected override IAthenaContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new AthenaContext(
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
            objectTable: ObjectTable,
            partyList: PartyList,
            playerStatsService: PlayerStatsService,
            targetingService: TargetingService,
            aetherflowService: _aetherflowService,
            fairyGaugeService: _fairyGaugeService,
            fairyStateManager: _fairyStateManager,
            statusHelper: _statusHelper,
            partyHelper: _partyHelper,
            cooldownPlanner: CooldownPlanner,
            healingSpellSelector: HealingSpellSelector,
            coHealerDetectionService: CoHealerDetectionService,
            bossMechanicDetector: BossMechanicDetector,
            shieldTrackingService: ShieldTrackingService,
            partyCoordinationService: PartyCoordinationService,
            timelineService: _timelineService,
            trainingService: _trainingService,
            debugState: _debugState,
            log: Log);
    }

    /// <summary>
    /// Push priority bands: Fairy 0-7, Resurrection 1-2, Healing 5-80, Defensive 75-130, Buff 200-250,
    /// Damage 285-330.
    /// </summary>
    protected override void ExecuteModules(IAthenaContext context, bool isMoving, bool inCombat)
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
                context.Debug.DpsState = stuck;
        }
    }

    #endregion

}

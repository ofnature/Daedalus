using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.AsclepiusCore.Helpers;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.AsclepiusCore.Modules;
using Daedalus.Rotation.Base;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Sage;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

/// <summary>Sage rotation.</summary>
[Rotation("Asclepius", JobRegistry.Sage, Role = RotationRole.Healer)]
public sealed class Asclepius : BaseHealerRotation<IAsclepiusContext, IAsclepiusModule>
{
    /// <inheritdoc />
    public override string Name => "Asclepius";

    /// <inheritdoc />
    public override uint[] SupportedJobIds => [JobRegistry.Sage];

    /// <inheritdoc />
    public override DebugState DebugState => _debugState;

    /// <inheritdoc />
    protected override List<IAsclepiusModule> Modules => _modules;

    /// <inheritdoc />
    protected override HealerPartyHelper HealerParty => _partyHelper;

    public AsclepiusDebugState AsclepiusDebug => _debugState;

    private readonly IAddersgallTrackingService _addersgallService;
    private readonly IAdderstingTrackingService _adderstingService;
    private readonly IKardiaManager _kardiaManager;
    private readonly IEukrasiaStateService _eukrasiaService;

    private readonly AsclepiusDebugState _debugState = new();

    private readonly AsclepiusStatusHelper _statusHelper;
    private readonly AsclepiusPartyHelper _partyHelper;

    private readonly ITimelineService? _timelineService;

    private readonly ITrainingService? _trainingService;

    // Ranks allies for the no-tank Kardia fallback; may be null.
    private readonly Daedalus.Services.Analytics.IDpsMeterService? _dpsMeterService;

    private readonly List<IAsclepiusModule> _modules;

    private readonly RotationScheduler _scheduler;

    public Asclepius(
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
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null,
        Daedalus.Services.Analytics.IDpsMeterService? dpsMeterService = null)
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

        _dpsMeterService = dpsMeterService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);
        _scheduler.TargetingService = targetingService; // enables the corpse hard-target swap for raises

        _addersgallService = new AddersgallTrackingService(jobGauges);
        _adderstingService = new AdderstingTrackingService(jobGauges);
        _kardiaManager = new KardiaManager(partyList, objectTable);
        _eukrasiaService = new EukrasiaStateService();

        _statusHelper = new AsclepiusStatusHelper();
        _partyHelper = new AsclepiusPartyHelper(objectTable, partyList, hpPredictionService, configuration, _statusHelper);

        _modules = new List<IAsclepiusModule>
        {
            new KardiaModule(),
            new ResurrectionModule(),
            new HealingModule(),
            new DefensiveModule(),
            new DamageModule(),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));

        PartyCoordinationService?.DeclareHealerRole(JobRegistry.Sage, Configuration.PartyCoordination.PreferredHealerRole);

        Log.Info("Asclepius (Sage) rotation initialized");
    }

    /// <inheritdoc />
    public override void OnTerritoryChanged(ushort territoryType)
    {
        // Clear latched Kardia state so Kardion is placed again in the new zone.
        _kardiaManager.ResetSession();
    }

    /// <inheritdoc />
    protected override void BroadcastHealerGaugeState(IPlayerCharacter player)
    {
        var addersgall = _addersgallService.CurrentStacks;
        var addersting = _adderstingService.CurrentStacks;
        PartyCoordinationService?.BroadcastGaugeState(JobRegistry.Sage, addersgall, addersting, 0);
    }

    #region Abstract Implementation

    /// <inheritdoc />
    protected override unsafe void ExecuteInternal(IPlayerCharacter player)
    {
        ActionService.KardiaRecastGuard = targetId =>
        {
            if (!_kardiaManager.ShouldBlockKardiaUse(player, targetId))
                return false;

            _debugState.KardiaBlockedThisFrame = true;
            return true;
        };

        try
        {
            base.ExecuteInternal(player);
        }
        finally
        {
            ActionService.KardiaRecastGuard = null;
        }
    }

    /// <inheritdoc />
    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            AsclepiusStatusHelper.HasLucidDreaming(player));
    }

    /// <inheritdoc />
    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        base.UpdateJobSpecificServices(player, inCombat);

        _kardiaManager.UpdateKardiaTarget(player);

        var tank = _partyHelper.FindTankInParty(player);
        var kardiaTargetId = _kardiaManager.CurrentKardiaTarget;
        if (kardiaTargetId == 0)
        {
            kardiaTargetId = AsclepiusStatusHelper.FindKardionTargetId(
                player,
                ObjectTable,
                PartyList,
                _partyHelper.GetAllPartyMembers(player),
                tank);
        }

        if (kardiaTargetId == 0
            && tank != null
            && AsclepiusStatusHelper.InferKardionOnTank(player, tank, ObjectTable, PartyList))
        {
            kardiaTargetId = tank.GameObjectId;
        }

        if (kardiaTargetId != 0)
            _kardiaManager.SyncDetectedBearer(kardiaTargetId);

        _debugState.KardiaBlockedThisFrame = false;
        _debugState.KardiaExecutedThisFrame = false;
        _debugState.AddersgallStacks = _addersgallService.CurrentStacks;
        _debugState.AddersgallTimer = _addersgallService.TimerRemaining;
        _debugState.AdderstingStacks = _adderstingService.CurrentStacks;
        _debugState.EukrasiaActive = _eukrasiaService.IsEukrasiaActive(player);
        _debugState.ZoeActive = _eukrasiaService.IsZoeActive(player);
        _debugState.KardiaTargetGameObjectId = kardiaTargetId;
        _debugState.KardiaTargetName = ResolveDebugTargetName(player, kardiaTargetId);
        _debugState.TankGameObjectId = tank?.GameObjectId ?? 0;
        _debugState.TankTargetName = tank?.Name?.TextValue ?? "None";
        _debugState.TankHasKardion = tank != null
            && AsclepiusStatusHelper.TankHasKardion(player, tank, ObjectTable, PartyList, kardiaTargetId);
        if (_debugState.TankHasKardion && tank != null)
            _kardiaManager.ConfirmTankKardion(tank);
        _debugState.KardiaTarget = kardiaTargetId != 0
            ? $"{_debugState.KardiaTargetName} ({kardiaTargetId})"
            : "None";
        _debugState.KardiaState = _debugState.TankHasKardion
            ? "Kardion on tank"
            : kardiaTargetId != 0 ? "Kardion active" : "No Kardion";
        _debugState.SoteriaStacks = _kardiaManager.GetSoteriaStacks(player);
        _debugState.PlayerHpPercent = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;

        // The shared DebugState resource fields, for the debug snapshot.
        _debugState.LilyCount = _debugState.AddersgallStacks;
        _debugState.BloodLilyCount = _debugState.AdderstingStacks;
        _debugState.LilyStrategy = _debugState.AddersgallStrategy;
    }

    /// <inheritdoc />
    protected override IAsclepiusContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new AsclepiusContext(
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
            healingSpellSelector: HealingSpellSelector,
            hpPredictionService: HpPredictionService,
            mpForecastService: MpForecastService,
            objectTable: ObjectTable,
            partyList: PartyList,
            playerStatsService: PlayerStatsService,
            targetingService: TargetingService,
            addersgallService: _addersgallService,
            adderstingService: _adderstingService,
            kardiaManager: _kardiaManager,
            eukrasiaService: _eukrasiaService,
            statusHelper: _statusHelper,
            partyHelper: _partyHelper,
            cooldownPlanner: CooldownPlanner,
            coHealerDetectionService: CoHealerDetectionService,
            bossMechanicDetector: BossMechanicDetector,
            shieldTrackingService: ShieldTrackingService,
            partyCoordinationService: PartyCoordinationService,
            timelineService: _timelineService,
            trainingService: _trainingService,
            debugState: _debugState,
            log: Log,
            dpsMeter: _dpsMeterService);
    }

    /// <summary>
    /// All modules push candidates and the scheduler dispatches the best of each queue. Push priorities: Kardia (0-2),
    /// Resurrection (1-2), Healing (5-80), Defensive (75-130), Damage (285-330).
    /// </summary>
    protected override void ExecuteModules(IAsclepiusContext context, bool isMoving, bool inCombat)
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

    private string ResolveDebugTargetName(IPlayerCharacter player, ulong gameObjectId)
    {
        if (gameObjectId == 0)
            return "None";

        foreach (var member in _partyHelper.GetAllPartyMembers(player))
        {
            if (member.GameObjectId == gameObjectId)
                return member.Name?.TextValue ?? $"ID:{gameObjectId}";
        }

        var obj = ObjectTable.SearchById(gameObjectId);
        return obj?.Name.TextValue ?? $"ID:{gameObjectId}";
    }

}

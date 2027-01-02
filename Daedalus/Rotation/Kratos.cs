using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.KratosCore.Context;
using Daedalus.Rotation.KratosCore.Helpers;
using Daedalus.Rotation.KratosCore.Modules;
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

/// <summary>Monk rotation.</summary>
[Rotation("Kratos", JobRegistry.Monk, JobRegistry.Pugilist, Role = RotationRole.MeleeDps)]
public sealed class Kratos : BaseMeleeDpsRotation<IKratosContext, IKratosModule>
{
    /// <inheritdoc />
    public override string Name => "Kratos";

    /// <inheritdoc />
    public override uint[] SupportedJobIds => [JobRegistry.Monk, JobRegistry.Pugilist];

    /// <inheritdoc />
    public override DebugState DebugState => _debugState;

    /// <inheritdoc />
    protected override List<IKratosModule> Modules => _modules;

    public KratosDebugState KratosDebug => _kratosDebugState;

    private readonly KratosDebugState _kratosDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly KratosStatusHelper _statusHelper;
    private readonly MeleeDpsPartyHelper _partyHelper;

    // Sorted by priority, lower runs first.
    private readonly List<IKratosModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    // Gauge values, read each frame.
    private int _chakra;
    private byte[] _beastChakra = new byte[3];
    private bool _hasLunarNadi;
    private bool _hasSolarNadi;

    private readonly DelegatePositionalAnticipationProvider _positionalAnticipationProvider;

    private readonly RotationScheduler _scheduler;

    public Kratos(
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

        _statusHelper = new KratosStatusHelper();
        _partyHelper = new MeleeDpsPartyHelper(objectTable, partyList);

        _modules = new List<IKratosModule>
        {
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    /// <inheritdoc />
    protected override void ReadGaugeValues()
    {
        _chakra = SafeGameAccess.GetMnkChakra(ErrorMetrics);
        _beastChakra = SafeGameAccess.GetMnkBeastChakra(ErrorMetrics);
        _hasLunarNadi = SafeGameAccess.HasMnkLunarNadi(ErrorMetrics);
        _hasSolarNadi = SafeGameAccess.HasMnkSolarNadi(ErrorMetrics);
    }

    /// <inheritdoc />
    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        // Monk uses forms (status effects), not combo state.
        return 0;
    }

    /// <summary>
    /// Positional for the GCD after the current one, so movement starts during the current animation lock.
    /// Only coeurl GCDs have positionals: Pouncing Coeurl and Snap Punch flank, Demolish rear.
    /// Under Raptor form this mirrors DamageModule's coeurl choice; every other form leads to no positional.
    /// </summary>
    protected override PositionalType? GetNextRequiredPositional()
    {
        var player = ObjectTable.LocalPlayer;
        if (player == null) return null;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == MNKActions.StatusIds.RaptorForm)
            {
                // Must match DamageModule's coeurl choice.
                if (_statusHelper.HasCoeurlsFury(player))
                    return PositionalType.Flank; // Pouncing Coeurl / Snap Punch

                var target = TargetingService.FindEnemyForAction(
                    Configuration.Targeting.EnemyStrategy,
                    MNKActions.Demolish.ActionId,
                    player);
                if (target != null)
                {
                    var demolishNeedsRefresh = !_statusHelper.HasDemolish(target, player.EntityId)
                        || _statusHelper.GetDemolishRemaining(target, player.EntityId) < 3f;
                    return demolishNeedsRefresh ? PositionalType.Rear : PositionalType.Flank;
                }
                return PositionalType.Rear; // no Demolish visible → it will be (re)applied
            }

            if (status.StatusId == MNKActions.StatusIds.OpoOpoForm
                || status.StatusId == MNKActions.StatusIds.CoeurlForm
                || status.StatusId == MNKActions.StatusIds.FormlessFist)
            {
                return null; // next GCD (raptor / opo-opo) has no positional
            }
        }

        return null; // no form → opo-opo first → no positional
    }

    /// <inheritdoc />
    protected override IPositionalAnticipationProvider? GetPositionalAnticipationProvider()
        => _positionalAnticipationProvider;

    /// <inheritdoc />
    protected override bool IsPositionalMovementEnabled()
        => Configuration.Monk.EnablePositionalMovement || Configuration.Monk.EnforcePositionals;

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: false);
    }

    /// <inheritdoc />
    protected override IKratosContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new KratosContext(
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
            debugState: _kratosDebugState,
            chakra: _chakra,
            beastChakra: _beastChakra,
            hasLunarNadi: _hasLunarNadi,
            hasSolarNadi: _hasSolarNadi,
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

    /// <inheritdoc />
    protected override void SyncDebugState(IKratosContext context)
    {
        _debugState.PlannedAction = string.IsNullOrEmpty(_kratosDebugState.PlannedAction)
            ? "None" : _kratosDebugState.PlannedAction;
        _debugState.DpsState = string.IsNullOrEmpty(_kratosDebugState.DamageState)
            ? (context.InCombat ? "Idle" : "Out of combat") : _kratosDebugState.DamageState;

        _kratosDebugState.RequiredPositional = Positionals.RequiredPositional;
        var movement = PositionalMovementService?.State;
        _kratosDebugState.PositionalMovementPhase = movement?.Phase.ToString() ?? "";
        _kratosDebugState.PositionalMovementSkipReason = movement?.SkipReason ?? "";

        if (!string.IsNullOrEmpty(_kratosDebugState.DamageState)
            && _kratosDebugState.DamageState.StartsWith("Moving to", StringComparison.OrdinalIgnoreCase))
        {
            if (movement?.Phase == PositionalMovementPhase.Skipped
                && !string.IsNullOrEmpty(movement?.SkipReason))
            {
                _debugState.PlanningState =
                    $"{_kratosDebugState.DamageState} — vNav skipped: {movement?.SkipReason}";
            }
            else
            {
                _debugState.PlanningState = _kratosDebugState.DamageState;
            }
        }
        else if (ShouldPreferDamagePlanningState(_kratosDebugState.DamageState))
            _debugState.PlanningState = _kratosDebugState.DamageState;
        else if (!string.IsNullOrEmpty(_kratosDebugState.BuffState)
                 && !IsGenericBuffPlanningState(_kratosDebugState.BuffState))
            _debugState.PlanningState = _kratosDebugState.BuffState;
        else if (!string.IsNullOrEmpty(_kratosDebugState.DamageState))
            _debugState.PlanningState = _kratosDebugState.DamageState;
        else
            _debugState.PlanningState = context.InCombat ? "Active" : "Idle";

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _kratosDebugState, context.Configuration.Monk.AoEMinTargets, JobAoERadiusYalms.Melee);

        var target = TargetingService.FindEnemyForAction(
            context.Configuration.Targeting.EnemyStrategy,
            MNKActions.Bootshine.ActionId,
            context.Player)
            ?? TargetingService.FindNearbyEnemy(25f, context.Player) as IBattleChara;
        _debugState.TargetInfo = target != null
            ? $"{target.Name} ({(float)target.CurrentHp / target.MaxHp:P0})"
            : "None";

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
    }

    /// <inheritdoc />
    protected override void ExecuteModules(IKratosContext context, bool isMoving, bool inCombat)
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

        SyncDebugState(context);
    }

    private static bool ShouldPreferDamagePlanningState(string damageState)
    {
        if (string.IsNullOrEmpty(damageState))
            return false;

        return damageState is not ("Not in combat" or "No target" or "Out of melee range"
            or "Paused (forced movement)" or "Idle");
    }

    private static bool IsGenericBuffPlanningState(string buffState)
        => buffState is "Monitoring" or "Not in combat";

    #endregion
}

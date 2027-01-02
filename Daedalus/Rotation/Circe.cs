using System.Collections.Generic;
using Dalamud.Game.ClientState.JobGauge;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.CirceCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.CirceCore.Helpers;
using Daedalus.Rotation.CirceCore.Modules;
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

/// <summary>Red Mage rotation.</summary>
[Rotation("Circe", JobRegistry.RedMage, Role = RotationRole.Caster)]
public sealed class Circe : BaseCasterDpsRotation<ICirceContext, ICirceModule>
{
    /// <inheritdoc />
    public override string Name => "Circe";

    /// <inheritdoc />
    public override uint[] SupportedJobIds => [JobRegistry.RedMage];

    /// <inheritdoc />
    public override DebugState DebugState => _debugState;

    /// <inheritdoc />
    protected override List<ICirceModule> Modules => _modules;

    public CirceDebugState CirceDebug => _circeDebugState;

    private readonly CirceDebugState _circeDebugState = new();

    private readonly DebugState _debugState = new();

    private readonly CirceStatusHelper _statusHelper;
    private readonly CasterPartyHelper _partyHelper;

    // Sorted by priority, lower runs first.
    private readonly List<ICirceModule> _modules;

    private readonly ITimelineService? _timelineService;

    private readonly IPartyCoordinationService? _partyCoordinationService;

    private readonly ITrainingService? _trainingService;

    private int _blackMana;
    private int _whiteMana;
    private int _manaStacks;

    // 0=none, 1=Zwerchhau next, 2=Redoublement next, 3=finisher next, 4=Scorch next, 5=Resolution next.
    private int _meleeComboStep;

    // 0=none, 1=Deux next, 2=Trois next.
    private int _moulinetStep;

    private bool _wasInCombat;
    private bool _suppressMeleeComboStep;

    private readonly RotationScheduler _scheduler;

    public Circe(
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
        _timelineService = timelineService;
        _partyCoordinationService = partyCoordinationService;
        _trainingService = trainingService;

        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _statusHelper = new CirceStatusHelper();
        _partyHelper = new CasterPartyHelper(objectTable, partyList);

        _modules = new List<ICirceModule>
        {
            new ResurrectionModule(),
            new BuffModule(BurstWindowService),
            new DamageModule(BurstWindowService, SmartAoEService),
        };

        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    /// <inheritdoc />
    protected override void ReadGaugeValues()
    {
        _blackMana = SafeGameAccess.GetRdmBlackMana(ErrorMetrics);
        _whiteMana = SafeGameAccess.GetRdmWhiteMana(ErrorMetrics);
        _manaStacks = SafeGameAccess.GetRdmManaStacks(ErrorMetrics);

        UpdateMeleeComboStep();
        UpdateMoulinetStep();
    }

    /// <summary>Maps the adjusted Moulinet action id to the Moulinet step: 1 if Deux is next, 2 if Trois is next, else 0.</summary>
    internal static int ComputeMoulinetStep(uint adjustedMoulinetId)
    {
        if (adjustedMoulinetId == RDMActions.EnchantedMoulinetDeux.ActionId)
            return 1;
        if (adjustedMoulinetId == RDMActions.EnchantedMoulinetTrois.ActionId)
            return 2;
        return 0;
    }

    /// <summary>Reads the Moulinet step from action replacement. Deux and Trois exist only at Lv.96+.</summary>
    private unsafe void UpdateMoulinetStep()
    {
        _moulinetStep = 0;

        var actionManager = SafeGameAccess.GetActionManager(ErrorMetrics);
        if (actionManager == null)
            return;

        // Probe the base button 7513: only it morphs to Deux/Trois. The Enchanted id 7530 always returns itself.
        var adjustedId = actionManager->GetAdjustedActionId(RDMActions.MoulinetHotbarBaseId);
        _moulinetStep = ComputeMoulinetStep(adjustedId);
    }

    /// <summary>Maps Mana Stacks and the game combo field to the melee chain step (see _meleeComboStep).</summary>
    // Both inputs need a live combo timer, so stale gauge or combo ids from downtime do not start the chain.
    // Moulinet hits grant Mana Stacks and keep the combo timer, so a Moulinet combo maps to 3 only at 3 stacks,
    // else 0; otherwise the stacks fallback would put a Zwerchhau in the middle of a Moulinet chain.
    internal static int ComputeMeleeComboStep(int manaStacks, uint comboAction, float comboTimer)
    {
        if (comboTimer > 0)
        {
            if (comboAction == RDMActions.Verflare.ActionId || comboAction == RDMActions.Verholy.ActionId)
                return 4;
            if (comboAction == RDMActions.Scorch.ActionId)
                return 5;
            if (IsMoulinetComboAction(comboAction))
                return manaStacks >= 3 ? 3 : 0;
            if (IsRedoublementComboAction(comboAction))
                return 3;
            if (IsZwerchhauComboAction(comboAction))
                return 2;
            if (IsRiposteComboAction(comboAction))
                return 1;
        }

        if (comboTimer > 0)
        {
            if (manaStacks >= 3)
                return 3;
            if (manaStacks >= 2)
                return 2;
            if (manaStacks >= 1)
                return 1;
        }

        return 0;
    }

    private static bool IsRiposteComboAction(uint actionId) =>
        actionId == RDMActions.Riposte.ActionId || actionId == RDMActions.EnchantedRiposte.ActionId;

    private static bool IsZwerchhauComboAction(uint actionId) =>
        actionId == RDMActions.Zwerchhau.ActionId || actionId == RDMActions.EnchantedZwerchhau.ActionId;

    private static bool IsRedoublementComboAction(uint actionId) =>
        actionId == RDMActions.Redoublement.ActionId || actionId == RDMActions.EnchantedRedoublement.ActionId;

    private static bool IsMoulinetComboAction(uint actionId) =>
        actionId == RDMActions.EnchantedMoulinet.ActionId
        || actionId == RDMActions.EnchantedMoulinetDeux.ActionId
        || actionId == RDMActions.EnchantedMoulinetTrois.ActionId;

    private void UpdateMeleeComboStep()
    {
        if (_suppressMeleeComboStep)
        {
            var minCombatSeconds = Configuration.RedMage.MeleeComboMinCombatSeconds;
            if (CombatEventService.GetCombatDurationSeconds() < minCombatSeconds)
            {
                _meleeComboStep = 0;
                return;
            }

            _suppressMeleeComboStep = false;
        }

        var comboAction = SafeGameAccess.GetComboAction(ErrorMetrics);
        var comboTimer = SafeGameAccess.GetComboTimer(ErrorMetrics);

        _meleeComboStep = ComputeMeleeComboStep(_manaStacks, comboAction, comboTimer);
    }

    /// <inheritdoc />
    protected override void UpdateCombatState(bool inCombat)
    {
        if (inCombat && !_wasInCombat)
        {
            _meleeComboStep = 0;
            _moulinetStep = 0;
            _suppressMeleeComboStep = true;
        }
        else if (!inCombat && _wasInCombat)
        {
            _meleeComboStep = 0;
            _moulinetStep = 0;
            _suppressMeleeComboStep = false;
        }

        _wasInCombat = inCombat;
        base.UpdateCombatState(inCombat);
    }

    protected override void UpdateMpForecast(IPlayerCharacter player)
    {
        var hasLucid = BaseStatusHelper.HasLucidDreaming(player);
        MpForecastService.Update(
            (int)player.CurrentMp,
            (int)player.MaxMp,
            hasLucidDreaming: hasLucid);
    }

    /// <inheritdoc />
    protected override ICirceContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
    {
        return new CirceContext(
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
            debugState: _circeDebugState,
            blackMana: _blackMana,
            whiteMana: _whiteMana,
            manaStacks: _manaStacks,
            meleeComboStep: _meleeComboStep,
            moulinetStep: _moulinetStep,
            timelineService: _timelineService,
            partyCoordinationService: _partyCoordinationService,
            trainingService: _trainingService,
            log: Log);
    }

    /// <inheritdoc />
    protected override void SyncDebugState(ICirceContext context)
    {
        _debugState.PlanningState = _circeDebugState.PlanningState;
        _debugState.PlannedAction = _circeDebugState.PlannedAction;
        _debugState.DpsState = _circeDebugState.DamageState;

        EnemyPackDebugHelper.SyncAoEDps(_debugState, _circeDebugState, context.Configuration.RedMage.AoEMinTargets, JobAoERadiusYalms.Caster);

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    /// <inheritdoc />
    protected override void ExecuteModules(ICirceContext context, bool isMoving, bool inCombat)
    {
        if (Configuration.Targeting.PauseAllOnStandStillPunisher
            && PlayerSafetyHelper.IsStandStillPunisherActive(context.Player))
            return;
        if (Configuration.Targeting.PauseOnPlayerChannel
            && PlayerSafetyHelper.IsPlayerIntentChannelActive(context.Player))
            return;

        if (TryDispatchTincture(context, inCombat))
            return;

        _scheduler.Reset();
        foreach (var module in _modules)
            module.CollectCandidates(context, _scheduler, isMoving);

        // No inCombat gate on the oGCD pass: Swiftcast for Verraise must dispatch out of combat too.
        if (ActionService.CanExecuteOgcd)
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

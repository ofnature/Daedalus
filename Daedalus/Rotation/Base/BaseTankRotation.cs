using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Tank;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Tank;
using Daedalus.Services.Targeting;
using Daedalus.Timeline;

namespace Daedalus.Rotation.Base;

public abstract class BaseTankRotation<TContext, TModule> : BaseRotation<TContext, TModule>, ITankRotation
    where TContext : ITankRotationContext
    where TModule : IRotationModule<TContext>
{
    #region ITankRotation Implementation

    public bool IsMainTank { get; protected set; }

    public int GaugeValue { get; protected set; }

    #endregion

    #region Tank-Specific Services

    protected readonly IEnmityService EnmityService;
    protected readonly ITankCooldownService TankCooldownService;
    protected readonly ITimelineService? TimelineService;
    protected readonly IPartyCoordinationService? PartyCoordinationService;
    protected readonly Daedalus.Services.Positional.Navigation.IPositionalMovementService? PositionalMovementService;

    #endregion

    #region Combo Tracking

    /// <summary>1-3, or 0 for no combo.</summary>
    protected int ComboStep { get; set; }

    protected uint LastComboAction { get; set; }

    protected float ComboTimeRemaining { get; set; }

    #endregion

    #region Debug State

    protected readonly DebugState CommonDebugState = new();

    private readonly System.Collections.Generic.List<uint> _damageTrendIds = new(1);

    #endregion

    #region Constructor

    protected BaseTankRotation(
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
        ITimelineService? timelineService = null,
        IPartyCoordinationService? partyCoordinationService = null,
        IErrorMetricsService? errorMetrics = null,
        Daedalus.Services.Consumables.ITinctureDispatcher? tinctureDispatcher = null,
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null,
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
            errorMetrics,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService)
    {
        EnmityService = enmityService;
        TankCooldownService = tankCooldownService;
        TimelineService = timelineService;
        PartyCoordinationService = partyCoordinationService;
        PositionalMovementService = positionalMovementService;
    }

    #endregion

    #region Tank-Specific Methods

    protected abstract int ReadGaugeValue();

    protected abstract int DetermineComboStep(uint comboAction, float comboTimer);

    protected virtual void UpdateComboState()
    {
        LastComboAction = SafeGameAccess.GetComboAction(ErrorMetrics);
        ComboTimeRemaining = SafeGameAccess.GetComboTimer(ErrorMetrics);
        ComboStep = DetermineComboStep(LastComboAction, ComboTimeRemaining);
    }

    protected virtual void UpdateGaugeValue()
    {
        GaugeValue = ReadGaugeValue();
    }

    /// <summary>Copies job-specific debug fields into the common debug state the UI reads.</summary>
    protected abstract void SyncDebugState(TContext context);

    #endregion

    #region Override Base Methods

    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        UpdateGaugeValue();

        UpdateComboState();

        UpdatePreRangedWalkIn(player, inCombat);

        if (inCombat)
        {
            _damageTrendIds.Clear();
            _damageTrendIds.Add(player.EntityId);
            DamageTrendService.Update(1f / 60f, _damageTrendIds);
        }
    }

    /// <summary>
    /// The job's ranged GCD (all four unlock at 15). Null disables the pre-ranged walk-in.
    /// </summary>
    protected virtual Daedalus.Models.Action.ActionDefinition? RangedGcdAction => null;

    /// <summary>
    /// Until the ranged GCD is available (GLD/MRD below 15), walk into melee on the engage target, or a parked
    /// ranged mob is never tagged. Uses the one-directional max-melee walk-in.
    /// </summary>
    private void UpdatePreRangedWalkIn(IPlayerCharacter player, bool inCombat)
    {
        if (PositionalMovementService == null || !inCombat)
            return;
        if (!Daedalus.Rotation.Roleplay.RoleplayActionPolicy.JobMovementAllowed(true, RotationServices.RoleplayActive))
            return;
        if (RangedGcdAction is not { } rangedGcd)
            return;
        if (ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, rangedGcd))
            return;
        if (!Configuration.EnableAutoMovement || !Configuration.Tank.WalkToTargetWithoutRangedTool)
            return;

        // Raw hard target first: the attackability probe fails at range. Then the strategy, so a gathered add
        // we are not targeting still pulls us over.
        var target = TargetingService.GetRawEnemyHardTarget() as Dalamud.Game.ClientState.Objects.Types.IBattleChara
            ?? TargetingService.FindEnemy(Configuration.Targeting.EnemyStrategy, 25f, player)
                as Dalamud.Game.ClientState.Objects.Types.IBattleChara;
        if (target == null)
            return;

        var snapshot = new Daedalus.Services.Positional.Navigation.PositionalMovementTarget(
            target.Position,
            target.HitboxRadius,
            target.Rotation,
            HasPositionalImmunity: true);

        var request = new Daedalus.Services.Positional.Navigation.PositionalMovementUpdateRequest(
            AnticipationProvider: null,
            AnticipationContext: default,
            PlayerPosition: player.Position,
            PlayerHitboxRadius: player.HitboxRadius,
            Target: snapshot,
            ActionService: ActionService,
            InCombat: inCombat,
            EnableMovement: false,
            MaintainMaxMelee: true,
            MaxMeleeTarget: snapshot,
            MaxMeleeTargetFollowsPlayer: true,
            VNavFlex: Configuration.Nav.VNavFlex);

        PositionalMovementService.Update(in request);
    }

    protected override void UpdateModuleDebugStates(TContext context)
    {
        base.UpdateModuleDebugStates(context);

        if (Configuration.IsDebugWindowOpen)
        {
            SyncDebugState(context);
        }
    }

    #endregion
}

using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Positional;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Base;

public abstract class BaseMeleeDpsRotation<TContext, TModule> : BaseRotation<TContext, TModule>, IHasPositionals
    where TContext : IMeleeDpsRotationContext
    where TModule : IRotationModule<TContext>
{
    #region Melee DPS-Specific Services

    protected readonly IPositionalService PositionalService;

    protected readonly ISmartAoEService? SmartAoEService;

    protected readonly IPositionalMovementService? PositionalMovementService;

    #endregion

    #region Combo Tracking

    /// <summary>1-3, or 0 for no combo.</summary>
    protected int ComboStep { get; set; }

    protected uint LastComboAction { get; set; }

    protected float ComboTimeRemaining { get; set; }

    #endregion

    #region Positional State

    protected bool IsAtRear { get; set; }

    /// <inheritdoc cref="IHasPositionals.AnticipatedPositional"/>
    public PositionalType? AnticipatedPositional { get; private set; }

    protected bool IsAtFlank { get; set; }

    protected bool TargetHasPositionalImmunity { get; set; }

    public PositionalSnapshot Positionals { get; private set; }

    protected IBattleChara? PositionalTarget { get; private set; }

    #endregion

    #region Debug State

    protected readonly DebugState CommonDebugState = new();

    private readonly System.Collections.Generic.List<uint> _damageTrendIds = new(1);

    #endregion

    #region Constructor

    protected BaseMeleeDpsRotation(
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
        IBurstWindowService? burstWindowService = null,
        IErrorMetricsService? errorMetrics = null,
        ISmartAoEService? smartAoEService = null,
        IPositionalMovementService? positionalMovementService = null,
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
            errorMetrics,
            burstWindowService: burstWindowService,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService)
    {
        PositionalService = positionalService;
        SmartAoEService = smartAoEService;
        PositionalMovementService = positionalMovementService;
    }

    #endregion

    #region Abstract Methods

    /// <summary>
    /// Action whose game range check decides melee range. Heavy Swing (WAR, id 31) stands for any 3y melee action.
    /// </summary>
    protected virtual uint GetMeleeRangeActionId() => WARActions.HeavySwing.ActionId;

    protected abstract void ReadGaugeValues();

    protected abstract int DetermineComboStep(uint comboAction, float comboTimer);

    /// <summary>Copies job-specific debug fields into the common debug state the UI reads.</summary>
    protected abstract void SyncDebugState(TContext context);

    #endregion

    #region Combo State Management

    protected virtual void UpdateComboState()
    {
        LastComboAction = SafeGameAccess.GetComboAction(ErrorMetrics);
        ComboTimeRemaining = SafeGameAccess.GetComboTimer(ErrorMetrics);
        ComboStep = DetermineComboStep(LastComboAction, ComboTimeRemaining);
    }

    #endregion

    #region Positional State Management

    protected virtual void UpdatePositionalState(IPlayerCharacter player)
    {
        var target = TargetingService.FindEnemyForAction(
            Configuration.Targeting.EnemyStrategy,
            GetMeleeRangeActionId(),
            player);

        if (target == null)
        {
            PositionalTarget = null;
            IsAtRear = false;
            IsAtFlank = false;
            TargetHasPositionalImmunity = false;
            Positionals = new PositionalSnapshot { HasTarget = false };
            return;
        }

        PositionalTarget = target;

        var positional = PositionalService.GetPositional(player, target);
        IsAtRear = positional == PositionalType.Rear;
        IsAtFlank = positional == PositionalType.Flank;
        TargetHasPositionalImmunity = PositionalService.HasPositionalImmunity(target);
        // True North (status 1250) suppresses positional requirements
        var hasTrueNorth = HasStatusEffect(player, 1250);

        Positionals = new PositionalSnapshot
        {
            IsAtRear = IsAtRear,
            IsAtFlank = IsAtFlank,
            TargetHasImmunity = TargetHasPositionalImmunity,
            HasTarget = true,
            RequiredPositional = (TargetHasPositionalImmunity || hasTrueNorth) ? null : ResolveNextRequiredPositional(player),
            // While camping, BMR gets DesiredPositional=Any and Daedalus owns the angle. No single-enemy
            // check here, so BMR ownership does not flap from pack to pack.
            BoundaryCampingActive = IsBoundaryCampingEnabled
                && IsAutoMovementAllowed() && PositionalBoundaryBiasRadians > 0f,
        };
    }

    /// <summary>Positional enforcement, overlay and vNav reposition apply only with one enemy in melee.</summary>
    protected bool ShouldApplyPositionalRequirements(IPlayerCharacter player)
        => PositionalRequirementHelper.ShouldApply(
            TargetingService.CountEngagedEnemies(PositionalRequirementHelper.EngagedScanYalms, player));

    protected PositionalType? ResolveNextRequiredPositional(IPlayerCharacter player)
    {
        if (!ShouldApplyPositionalRequirements(player))
            return null;

        return GetNextRequiredPositional();
    }

    /// <summary>The positional the next GCD needs; DrawCanvas highlights it.</summary>
    protected virtual PositionalType? GetNextRequiredPositional() => null;

    protected virtual IPositionalAnticipationProvider? GetPositionalAnticipationProvider() => null;

    protected virtual bool IsPositionalMovementEnabled() => false;

    /// <summary>
    /// Ground-targeted teleport for the max-melee return over a large gap (NIN Shukuchi). Null means walk back.
    /// </summary>
    protected virtual Daedalus.Models.Action.ActionDefinition? GetReturnGapCloser() => null;

    /// <summary>
    /// When above 0, stand points sit this far either side of the flank/rear boundary instead of the arc
    /// centre, so a flank-to-rear swap is a short hop.
    /// </summary>
    protected virtual float PositionalBoundaryBiasRadians
        => Configuration.Nav.PositionalBoundaryBiasDegrees * System.MathF.PI / 180f;

    /// <summary>
    /// Per-job gate for the positional arc queue. The per-job EnablePositionalMovement toggles are saved
    /// true everywhere, so only this keeps arcs off for jobs not yet validated.
    /// </summary>
    protected virtual bool IsPositionalArcRolloutEnabled => false;

    /// <summary>Gates both the vNav hop arcs and the BMR DesiredPositional=Any handoff.</summary>
    protected bool IsBoundaryCampingEnabled
        => Configuration.Nav.EnableBoundaryCamping
            && IsPositionalArcRolloutEnabled
            && IsPositionalMovementEnabled();

    /// <summary>
    /// The player's live job, or the rotation's declared job while the player is unavailable (zoning), so a
    /// limited job is never read as 0.
    /// </summary>
    protected uint PlayerJobId =>
        ObjectTable.LocalPlayer?.ClassJob.RowId
        ?? (SupportedJobIds.Length > 0 ? SupportedJobIds[0] : 0u);

    /// <summary>
    /// vNav auto movement needs the master toggle and allies present; solo play never auto-moves.
    /// Trust NPCs are not in the party list, only in the object table.
    /// </summary>
    protected bool IsAutoMovementAllowed() =>
        Daedalus.Rotation.Roleplay.RoleplayActionPolicy.JobMovementAllowed(
            Configuration.EnableAutoMovement
            && LimitedJobContentPolicy.AllowsAutoMovement(PlayerJobId)
            && HasPartyOrTrustAllies(),
            RotationServices.RoleplayActive);

    /// <summary>Real party members or Trust and duty-support NPC allies.</summary>
    protected bool HasPartyOrTrustAllies()
    {
        if (PartyList.Length > 0)
            return true;

        foreach (var obj in ObjectTable)
        {
            if (BasePartyHelper.IsValidTrustNpc(obj, out _))
                return true;
        }

        return false;
    }

    protected virtual PositionalAnticipationContext CreatePositionalAnticipationContext(IPlayerCharacter player)
    {
        return new PositionalAnticipationContext(
            LastComboAction,
            player.Level,
            HasStatusEffect(player, 1250),
            TargetHasPositionalImmunity,
            IsAtRear,
            IsAtFlank);
    }

    private static bool HasStatusEffect(Dalamud.Game.ClientState.Objects.Types.IBattleChara player, uint statusId)
    {
        foreach (var s in player.StatusList)
            if (s.StatusId == statusId) return true;
        return false;
    }

    protected virtual void UpdatePositionalMovement(IPlayerCharacter player, bool inCombat)
    {
        if (PositionalMovementService == null)
            return;

        // The raw hard target skips the attackability probe, which fails at range; the 25y search lets vNav
        // path to a target outside melee.
        var resolvedTarget = PositionalTarget
            ?? TargetingService.GetRawEnemyHardTarget() as IBattleChara
            ?? TargetingService.FindEnemy(
                Configuration.Targeting.EnemyStrategy, 25f, player) as IBattleChara;

        PositionalMovementTarget? movementTarget = resolvedTarget is { } t
            ? new PositionalMovementTarget(
                t.Position,
                t.HitboxRadius,
                t.Rotation,
                PositionalService.HasPositionalImmunity(t))
            : null;

        var provider = GetPositionalAnticipationProvider();
        var anticipationContext = CreatePositionalAnticipationContext(player);

        // Published on RSR's next-GCD IPC event, which positional-following plugins read the flank or rear
        // from; 0 clears it. Independent of our own vNav gates.
        var anticipated = inCombat ? provider?.GetAnticipatedPositional(anticipationContext) : null;
        RotationServices.RsrCompat?.PublishNextGcd(anticipated?.UpcomingFinisherActionId ?? 0);

        var engagedEnemies = TargetingService.CountEngagedEnemies(
            PositionalRequirementHelper.EngagedScanYalms, player);
        var singleTargetOk = PositionalRequirementHelper.ShouldApply(engagedEnemies);
        AnticipatedPositional = singleTargetOk && movementTarget != null ? anticipated?.Required : null;

        // With Minerva as the engine it does the positional moving itself, so the vNav arc hop stands down.
        var minervaOwnsPositioning = Configuration.BossHandling == Daedalus.Config.BossHandling.Minerva;

        var request = new PositionalMovementUpdateRequest(
            AnticipationProvider: provider,
            AnticipationContext: anticipationContext,
            PlayerPosition: player.Position,
            PlayerHitboxRadius: player.HitboxRadius,
            Target: movementTarget,
            ActionService: ActionService,
            InCombat: inCombat,
            EnableMovement: IsBoundaryCampingEnabled
                && IsAutoMovementAllowed() && singleTargetOk && !minervaOwnsPositioning,
            AllowMovementDuringActionLock: true,
            MaintainMaxMelee: IsMaxMeleeMaintenanceAllowed(),
            MaxMeleeTarget: ResolveMaxMeleeTarget(player, out var maxMeleeFollowsPlayer),
            MaxMeleeTargetFollowsPlayer: maxMeleeFollowsPlayer,
            VNavFlex: Configuration.Nav.VNavFlex,
            PositionalBoundaryBiasRadians: PositionalBoundaryBiasRadians,
            ReturnGapCloser: GetReturnGapCloser());

        PositionalMovementService.Update(in request);

        // Read by the Nav Control window.
        PositionalAnchorDiagnostics.JobName = Name;
        PositionalAnchorDiagnostics.UpdatedUtc = System.DateTime.UtcNow;
        PositionalAnchorDiagnostics.CampingSwitchOn = Configuration.Nav.EnableBoundaryCamping;
        PositionalAnchorDiagnostics.RolloutEnabled = IsPositionalArcRolloutEnabled;
        PositionalAnchorDiagnostics.JobToggleOn = IsPositionalMovementEnabled();
        PositionalAnchorDiagnostics.AutoMovementOn = Configuration.EnableAutoMovement;
        PositionalAnchorDiagnostics.HasParty = HasPartyOrTrustAllies();
        PositionalAnchorDiagnostics.SingleTargetOk = singleTargetOk;
        PositionalAnchorDiagnostics.EngagedEnemies = engagedEnemies;
        PositionalAnchorDiagnostics.HasTarget = movementTarget.HasValue;
        PositionalAnchorDiagnostics.BiasDegrees = Configuration.Nav.PositionalBoundaryBiasDegrees;
        PositionalAnchorDiagnostics.Anticipation =
            provider?.GetAnticipatedPositional(anticipationContext) is { } a
                ? $"{a.Required} (next GCD)"
                : "none";
        var state = PositionalMovementService.State;
        PositionalAnchorDiagnostics.ServiceState = state.SkipReason is { Length: > 0 } reason
            ? $"{state.Phase} — {reason}"
            : state.Phase.ToString();
    }

    /// <summary>
    /// Keep the character at the outer melee edge. Pure range-keeping, so unlike positional movement it runs solo too.
    /// </summary>
    protected bool IsMaxMeleeMaintenanceAllowed()
    {
        if (!Daedalus.Rotation.Roleplay.RoleplayActionPolicy.JobMovementAllowed(true, RotationServices.RoleplayActive))
            return false;

        // Limited jobs opt out, except on a Crucible board where Beastmaster's own setting decides.
        return MeleeRangeKeeping.Allowed(
            autoMovement: Configuration.EnableAutoMovement,
            maintainMaxMelee: Configuration.MaintainMaxMelee,
            limitedJob: !LimitedJobContentPolicy.AllowsAutoMovement(PlayerJobId),
            soloPositionLock: Configuration.Nav.SoloPositionLock,
            solo: PartyList.Length == 0,
            onCrucibleBoard: Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard,
            crucibleKeepInMelee: Configuration.Beastmaster.CrucibleKeepInMelee);
    }

    /// <summary>
    /// The player's current hard target for max-melee range-keeping, never a strategy-picked enemy.
    /// <paramref name="followsPlayer"/> is set when that mob targets the player, which suppresses the back-off.
    /// </summary>
    protected PositionalMovementTarget? ResolveMaxMeleeTarget(IPlayerCharacter player, out bool followsPlayer)
    {
        followsPlayer = false;

        if (!IsMaxMeleeMaintenanceAllowed())
            return null;

        // Fall back to the raw hard target: the attackability probe fails while the mob is out of range,
        // which is when we need to walk in.
        if ((TargetingService.GetUserEnemyTarget() ?? TargetingService.GetRawEnemyHardTarget())
            is not IBattleChara current)
            return null;

        followsPlayer = current.TargetObjectId == player.GameObjectId;

        return new PositionalMovementTarget(
            current.Position,
            current.HitboxRadius,
            current.Rotation,
            PositionalService.HasPositionalImmunity(current));
    }

    #endregion

    #region Override Base Methods

    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        ReadGaugeValues();

        UpdateComboState();

        UpdatePositionalState(player);

        UpdatePositionalMovement(player, inCombat);

        BurstWindowService?.Update(player, TargetingService.GetUserEnemyTarget(), inCombat);

        if (inCombat)
        {
            _damageTrendIds.Clear();
            _damageTrendIds.Add(player.EntityId);
            DamageTrendService.Update(1f / 60f, _damageTrendIds);
        }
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

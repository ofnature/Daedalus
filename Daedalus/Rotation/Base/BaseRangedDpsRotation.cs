using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Rotation.Common;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Base;

public abstract class BaseRangedDpsRotation<TContext, TModule> : BaseRotation<TContext, TModule>
    where TContext : IRangedDpsRotationContext
    where TModule : IRotationModule<TContext>
{
    #region Combo Tracking

    /// <summary>1-3, or 0 for no combo.</summary>
    protected int ComboStep { get; set; }

    protected uint LastComboAction { get; set; }

    protected float ComboTimeRemaining { get; set; }

    #endregion

    #region Ranged DPS-Specific Services

    protected readonly ISmartAoEService? SmartAoEService;

    #endregion

    #region Debug State

    protected readonly DebugState CommonDebugState = new();

    private readonly System.Collections.Generic.List<uint> _damageTrendIds = new(1);

    #endregion

    #region Constructor

    protected BaseRangedDpsRotation(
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
        IBurstWindowService? burstWindowService = null,
        IErrorMetricsService? errorMetrics = null,
        ISmartAoEService? smartAoEService = null,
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
        SmartAoEService = smartAoEService;
    }

    #endregion

    #region Abstract Methods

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

    #region Override Base Methods

    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        ReadGaugeValues();

        UpdateComboState();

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

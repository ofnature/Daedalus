using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cache;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation.Common;

public abstract class BaseHealerContext : IHealerRotationContext
{
    #region Player State

    public IPlayerCharacter Player { get; }
    public bool InCombat { get; }
    public bool IsMoving { get; }
    public bool CanExecuteGcd { get; }
    public bool CanExecuteOgcd { get; }

    #endregion

    #region Core Services

    public IActionService ActionService { get; }
    public IActionTracker ActionTracker { get; }
    public ICombatEventService CombatEventService { get; }
    public IDamageIntakeService DamageIntakeService { get; }
    public IDamageTrendService DamageTrendService { get; }
    public IFrameScopedCache FrameCache { get; }
    public Configuration Configuration { get; }
    public IDebuffDetectionService DebuffDetectionService { get; }
    public IHpPredictionService HpPredictionService { get; }
    public IMpForecastService MpForecastService { get; }
    public IPlayerStatsService PlayerStatsService { get; }
    public ITargetingService TargetingService { get; }
    public ITimelineService? TimelineService { get; }

    #endregion

    #region Healer Services

    public IHealingSpellSelector HealingSpellSelector { get; }
    public IPartyAnalyzer? PartyAnalyzer { get; }
    public ICooldownPlanner CooldownPlanner { get; }

    #endregion

    #region Smart Healing Services

    public ICoHealerDetectionService? CoHealerDetectionService { get; }
    public IBossMechanicDetector? BossMechanicDetector { get; }
    public IShieldTrackingService? ShieldTrackingService { get; }

    #endregion

    #region Dalamud Services

    public IObjectTable ObjectTable { get; }
    public IPartyList PartyList { get; }
    public IPluginLog? Log { get; }

    #endregion

    #region Coordination

    public IPartyCoordinationService? PartyCoordinationService { get; }
    public HealingCoordinationState HealingCoordination { get; }
    public ITrainingService? TrainingService { get; }

    #endregion

    #region Role Coordination

    private bool? _isPrimaryHealer;

    /// <summary>True with no coordination service.</summary>
    public bool IsPrimaryHealer => _isPrimaryHealer ??= PartyCoordinationService?.IsPrimaryHealer ?? true;

    /// <summary>Secondary healers get a lower threshold so they defer healing to the primary.</summary>
    public float GetRoleAdjustedThreshold(float primaryThreshold)
    {
        if (!IsPrimaryHealer && Configuration.PartyCoordination.EnableHealerRoleCoordination)
            return Math.Min(primaryThreshold, Configuration.PartyCoordination.SecondaryHealAssistThreshold);
        return primaryThreshold;
    }

    #endregion

    #region Cached Status Checks

    private bool? _hasSwiftcast;
    private (float avgHpPercent, float lowestHpPercent, int injuredCount)? _partyHealthMetrics;

    public bool HasSwiftcast => _hasSwiftcast ??= CheckHasSwiftcast();
    public (float avgHpPercent, float lowestHpPercent, int injuredCount) PartyHealthMetrics
        => _partyHealthMetrics ??= CalculatePartyHealthMetrics();

    protected abstract bool CheckHasSwiftcast();

    protected abstract (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealthMetrics();

    #endregion

    protected BaseHealerContext(
        IPlayerCharacter player,
        bool inCombat,
        bool isMoving,
        bool canExecuteGcd,
        bool canExecuteOgcd,
        IActionService actionService,
        IActionTracker actionTracker,
        ICombatEventService combatEventService,
        IDamageIntakeService damageIntakeService,
        IDamageTrendService damageTrendService,
        IFrameScopedCache frameCache,
        Configuration configuration,
        IDebuffDetectionService debuffDetectionService,
        IHpPredictionService hpPredictionService,
        IMpForecastService mpForecastService,
        IObjectTable objectTable,
        IPartyList partyList,
        IPlayerStatsService playerStatsService,
        ITargetingService targetingService,
        IHealingSpellSelector healingSpellSelector,
        ICooldownPlanner cooldownPlanner,
        ICoHealerDetectionService? coHealerDetectionService = null,
        IBossMechanicDetector? bossMechanicDetector = null,
        IShieldTrackingService? shieldTrackingService = null,
        IPartyAnalyzer? partyAnalyzer = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITimelineService? timelineService = null,
        ITrainingService? trainingService = null,
        IPluginLog? log = null)
    {
        Player = player;
        InCombat = inCombat;
        IsMoving = isMoving;
        CanExecuteGcd = canExecuteGcd;
        CanExecuteOgcd = canExecuteOgcd;
        ActionService = actionService;
        ActionTracker = actionTracker;
        CombatEventService = combatEventService;
        DamageIntakeService = damageIntakeService;
        DamageTrendService = damageTrendService;
        FrameCache = frameCache;
        Configuration = configuration;
        DebuffDetectionService = debuffDetectionService;
        HpPredictionService = hpPredictionService;
        MpForecastService = mpForecastService;
        ObjectTable = objectTable;
        PartyList = partyList;
        PlayerStatsService = playerStatsService;
        TargetingService = targetingService;
        HealingSpellSelector = healingSpellSelector;
        CooldownPlanner = cooldownPlanner;
        CoHealerDetectionService = coHealerDetectionService;
        BossMechanicDetector = bossMechanicDetector;
        ShieldTrackingService = shieldTrackingService;
        PartyAnalyzer = partyAnalyzer;
        PartyCoordinationService = partyCoordinationService;
        TimelineService = timelineService;
        TrainingService = trainingService;
        Log = log;
        HealingCoordination = new HealingCoordinationState();
    }

    #region Logging Helpers

    public void LogHealDecision(string targetName, float hpPercent, string spellName, int predictedHeal, string reason)
    {
        if (Log is null || !Configuration.Debug.EnableVerboseLogging)
            return;

        Log.Debug("[{0} Heal] {1} at {2:P0} → {3} (est. {4} HP) - {5}",
            GetJobName(), targetName, hpPercent, spellName, predictedHeal, reason);
    }

    public void LogOgcdDecision(string targetName, float hpPercent, string spellName, string reason)
    {
        if (Log is null || !Configuration.Debug.EnableVerboseLogging)
            return;

        Log.Debug("[{0} oGCD] {1} at {2:P0} → {3} - {4}",
            GetJobName(), targetName, hpPercent, spellName, reason);
    }

    public void LogDefensiveDecision(string targetName, float hpPercent, string spellName, float damageRate, string reason)
    {
        if (Log is null || !Configuration.Debug.EnableVerboseLogging)
            return;

        Log.Debug("[{0} Defensive] {1} at {2:P0} (dmg rate: {3:F0} DPS) → {4} - {5}",
            GetJobName(), targetName, hpPercent, damageRate, spellName, reason);
    }

    protected abstract string GetJobName();

    #endregion
}

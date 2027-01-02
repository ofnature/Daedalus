using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Rotation.AthenaCore.Helpers;
using Daedalus.Rotation.Common;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Cache;
using Daedalus.Services.Targeting;
using Daedalus.Services.Scholar;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation.AthenaCore.Context;

public sealed class AthenaContext : BaseHealerContext, IAthenaContext
{
    public IAetherflowTrackingService AetherflowService { get; }
    public IFairyGaugeService FairyGaugeService { get; }
    public IFairyStateManager FairyStateManager { get; }

    public AthenaStatusHelper StatusHelper { get; }
    public AthenaPartyHelper PartyHelper { get; }

    public AthenaDebugState Debug { get; }

    // Read once per frame: a context lives for one frame.
    private int? _aetherflowStacks;
    private int? _fairyGauge;
    private bool? _hasRecitation;
    private bool? _hasEmergencyTactics;
    private bool? _hasDissipation;
    private bool? _hasSeraphism;
    private bool? _hasImpactImminent;

    public int AetherflowStacks => _aetherflowStacks ??= AetherflowService.CurrentStacks;
    public int FairyGauge => _fairyGauge ??= FairyGaugeService.CurrentGauge;
    public bool HasRecitation => _hasRecitation ??= StatusHelper.HasRecitation(Player);
    public bool HasEmergencyTactics => _hasEmergencyTactics ??= StatusHelper.HasEmergencyTactics(Player);
    public bool HasDissipation => _hasDissipation ??= StatusHelper.HasDissipation(Player);
    public bool HasSeraphism => _hasSeraphism ??= StatusHelper.HasSeraphism(Player);
    public bool HasImpactImminent => _hasImpactImminent ??= StatusHelper.HasImpactImminent(Player);

    protected override bool CheckHasSwiftcast() => AthenaStatusHelper.HasSwiftcast(Player);
    protected override (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealthMetrics()
        => PartyHelper.CalculatePartyHealthMetrics(Player);
    protected override string GetJobName() => "Athena";

    public AthenaContext(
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
        IAetherflowTrackingService aetherflowService,
        IFairyGaugeService fairyGaugeService,
        IFairyStateManager fairyStateManager,
        AthenaStatusHelper statusHelper,
        AthenaPartyHelper partyHelper,
        ICooldownPlanner cooldownPlanner,
        IHealingSpellSelector healingSpellSelector,
        ICoHealerDetectionService? coHealerDetectionService = null,
        IPartyAnalyzer? partyAnalyzer = null,
        IBossMechanicDetector? bossMechanicDetector = null,
        IShieldTrackingService? shieldTrackingService = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITimelineService? timelineService = null,
        ITrainingService? trainingService = null,
        AthenaDebugState? debugState = null,
        IPluginLog? log = null)
        : base(player, inCombat, isMoving, canExecuteGcd, canExecuteOgcd,
               actionService, actionTracker, combatEventService, damageIntakeService, damageTrendService,
               frameCache, configuration, debuffDetectionService, hpPredictionService, mpForecastService,
               objectTable, partyList, playerStatsService, targetingService,
               healingSpellSelector, cooldownPlanner,
               coHealerDetectionService, bossMechanicDetector, shieldTrackingService,
               partyAnalyzer,
               partyCoordinationService, timelineService, trainingService, log)
    {
        AetherflowService = aetherflowService;
        FairyGaugeService = fairyGaugeService;
        FairyStateManager = fairyStateManager;
        StatusHelper = statusHelper;
        PartyHelper = partyHelper;
        Debug = debugState ?? new AthenaDebugState();
    }

    public void LogAetherflowDecision(string spellName, int stacksRemaining, string reason)
    {
        if (Log is null || !Configuration.Debug.EnableVerboseLogging)
            return;

        Log.Debug("[Athena Aetherflow] {0} (stacks: {1}) - {2}",
            spellName, stacksRemaining, reason);
    }

    public void LogFairyDecision(string abilityName, FairyState fairyState, string reason)
    {
        if (Log is null || !Configuration.Debug.EnableVerboseLogging)
            return;

        Log.Debug("[Athena Fairy] {0} (state: {1}) - {2}",
            abilityName, fairyState, reason);
    }

    public void LogShieldDecision(string targetName, string spellName, int shieldAmount, string reason)
    {
        if (Log is null || !Configuration.Debug.EnableVerboseLogging)
            return;

        Log.Debug("[Athena Shield] {0} → {1} (shield: {2}) - {3}",
            targetName, spellName, shieldAmount, reason);
    }
}

public sealed class AthenaDebugState : DebugState
{
    public int AetherflowStacks { get; set; }
    public string AetherflowState { get; set; } = "Idle";
    public string EnergyDrainState { get; set; } = "Idle";

    public int FairyGauge { get; set; }
    public string FairyState { get; set; } = "None";
    public string FeyUnionState { get; set; } = "Idle";
    public string SeraphState { get; set; } = "Idle";

    public string ShieldState { get; set; } = "Idle";
    public string DeploymentState { get; set; } = "Idle";
    public string EmergencyTacticsState { get; set; } = "Idle";

    public string LustrateState { get; set; } = "Idle";
    public string IndomitabilityState { get; set; } = "Idle";
    public string ExcogitationState { get; set; } = "Idle";
    public string SacredSoilState { get; set; } = "Idle";

    public string ChainStratagemState { get; set; } = "Idle";

    public string RecitationState { get; set; } = "Idle";
    public string DissipationState { get; set; } = "Idle";
    public string ExpedientState { get; set; } = "Idle";
}

using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.TerpsichoreCore.Helpers;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cache;
using Daedalus.Services.Debuff;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation.TerpsichoreCore.Context;

public sealed class TerpsichoreContext : ITerpsichoreContext
{
    #region IRotationContext Implementation

    public IPlayerCharacter Player { get; }
    public bool InCombat { get; }
    public bool IsMoving { get; }
    public bool CanExecuteGcd { get; }
    public bool CanExecuteOgcd { get; }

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

    public IObjectTable ObjectTable { get; }
    public IPartyList PartyList { get; }
    public IPluginLog? Log { get; }

    public (float avgHpPercent, float lowestHpPercent, int injuredCount) PartyHealthMetrics { get; }
    public bool HasSwiftcast => false; // Ranged physical DPS don't use Swiftcast

    #endregion

    #region IRangedDpsRotationContext Implementation

    public int ComboStep { get; }
    public uint LastComboAction { get; }
    public float ComboTimeRemaining { get; }

    #endregion

    #region ITerpsichoreContext Implementation

    public int Esprit { get; }
    public int Feathers { get; }
    public bool IsDancing { get; }
    public int StepIndex { get; }
    public byte CurrentStep { get; }
    public byte[] DanceSteps { get; }

    public bool HasSilkenSymmetry { get; }
    public bool HasSilkenFlow { get; }
    public bool HasThreefoldFanDance { get; }
    public bool HasFourfoldFanDance { get; }

    public bool HasFlourishingFinish { get; }
    public bool HasFlourishingStarfall { get; }
    public bool HasDevilment { get; }
    public float DevilmentRemaining { get; }
    public bool HasStandardFinish { get; }
    public bool HasTechnicalFinish { get; }

    public bool HasLastDanceReady { get; }
    public bool HasFinishingMoveReady { get; }
    public bool HasDanceOfTheDawnReady { get; }

    public bool HasDancePartner { get; }
    public uint DancePartnerId { get; }

    public TerpsichoreStatusHelper StatusHelper { get; }
    public TerpsichorePartyHelper PartyHelper { get; }
    public TerpsichoreDebugState Debug { get; }

    public IPartyCoordinationService? PartyCoordinationService { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    public TerpsichoreContext(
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
        IPlayerStatsService playerStatsService,
        ITargetingService targetingService,
        IObjectTable objectTable,
        IPartyList partyList,
        TerpsichoreStatusHelper statusHelper,
        TerpsichorePartyHelper partyHelper,
        TerpsichoreDebugState debugState,
        int esprit,
        int feathers,
        bool isDancing,
        int stepIndex,
        byte currentStep,
        byte[] danceSteps,
        int comboStep,
        uint lastComboAction,
        float comboTimeRemaining,
        ITimelineService? timelineService = null,
        IPartyCoordinationService? partyCoordinationService = null,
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
        PlayerStatsService = playerStatsService;
        TargetingService = targetingService;
        TimelineService = timelineService;
        PartyCoordinationService = partyCoordinationService;
        TrainingService = trainingService;
        ObjectTable = objectTable;
        PartyList = partyList;
        Log = log;

        StatusHelper = statusHelper;
        PartyHelper = partyHelper;
        Debug = debugState;

        ComboStep = comboStep;
        LastComboAction = lastComboAction;
        ComboTimeRemaining = comboTimeRemaining;

        Esprit = esprit;
        Feathers = feathers;
        IsDancing = isDancing;
        StepIndex = stepIndex;
        CurrentStep = currentStep;
        DanceSteps = danceSteps;

        HasSilkenSymmetry = statusHelper.HasSilkenSymmetry(player);
        HasSilkenFlow = statusHelper.HasSilkenFlow(player);
        HasThreefoldFanDance = statusHelper.HasThreefoldFanDance(player);
        HasFourfoldFanDance = statusHelper.HasFourfoldFanDance(player);

        HasFlourishingFinish = statusHelper.HasFlourishingFinish(player);
        HasFlourishingStarfall = statusHelper.HasFlourishingStarfall(player);
        HasDevilment = statusHelper.HasDevilment(player);
        DevilmentRemaining = statusHelper.GetDevilmentRemaining(player);
        HasStandardFinish = statusHelper.HasStandardFinish(player);
        HasTechnicalFinish = statusHelper.HasTechnicalFinish(player);

        HasLastDanceReady = statusHelper.HasLastDanceReady(player);
        HasFinishingMoveReady = statusHelper.HasFinishingMoveReady(player);
        HasDanceOfTheDawnReady = statusHelper.HasDanceOfTheDawnReady(player);

        HasDancePartner = statusHelper.HasClosedPosition(player);
        DancePartnerId = partyHelper.GetDancePartnerId(player, statusHelper);

        PartyHealthMetrics = CalculatePartyHealth(player);

        _currentTarget = targetingService.FindEnemy(
            configuration.Targeting.EnemyStrategy,
            FFXIVConstants.RangedTargetingRange,
            player);

        UpdateDebugState();
    }

    private (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealth(IPlayerCharacter player)
    {
        var totalHp = 0f;
        var lowestHp = 1f;
        var injuredCount = 0;
        var memberCount = 0;

        foreach (var member in PartyHelper.GetAllPartyMembers(player))
        {
            var hp = PartyHelper.GetHpPercent(member);
            totalHp += hp;
            memberCount++;

            if (hp < lowestHp)
                lowestHp = hp;

            if (hp < 0.95f)
                injuredCount++;
        }

        var avgHp = memberCount > 0 ? totalHp / memberCount : 1f;
        return (avgHp, lowestHp, injuredCount);
    }

    private void UpdateDebugState()
    {
        Debug.Esprit = Esprit;
        Debug.Feathers = Feathers;
        Debug.IsDancing = IsDancing;
        Debug.StepIndex = StepIndex;

        Debug.CurrentStep = CurrentStep switch
        {
            1 => "Emboite (Red)",
            2 => "Entrechat (Blue)",
            3 => "Jete (Green)",
            4 => "Pirouette (Yellow)",
            _ => "None"
        };

        Debug.HasSilkenSymmetry = HasSilkenSymmetry;
        Debug.HasSilkenFlow = HasSilkenFlow;
        Debug.HasThreefoldFanDance = HasThreefoldFanDance;
        Debug.HasFourfoldFanDance = HasFourfoldFanDance;

        Debug.HasFlourishingFinish = HasFlourishingFinish;
        Debug.HasFlourishingStarfall = HasFlourishingStarfall;
        Debug.HasDevilment = HasDevilment;
        Debug.DevilmentRemaining = DevilmentRemaining;
        Debug.HasStandardFinish = HasStandardFinish;
        Debug.HasTechnicalFinish = HasTechnicalFinish;

        Debug.HasLastDanceReady = HasLastDanceReady;
        Debug.HasFinishingMoveReady = HasFinishingMoveReady;
        Debug.HasDanceOfTheDawnReady = HasDanceOfTheDawnReady;

        Debug.HasDancePartner = HasDancePartner;
        Debug.DancePartner = PartyHelper.GetDancePartnerName(Player, StatusHelper) ?? "None";

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";
    }
}

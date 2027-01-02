using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.EchidnaCore.Helpers;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cache;
using Daedalus.Services.Debuff;
using Daedalus.Services.Party;
using Daedalus.Services.Positional;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation.EchidnaCore.Context;

public sealed class EchidnaContext : IEchidnaContext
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
    public bool HasSwiftcast => false;

    #endregion

    #region IMeleeDpsRotationContext Implementation

    public int ComboStep { get; }
    public uint LastComboAction { get; }
    public float ComboTimeRemaining { get; }
    public bool IsAtRear { get; }
    public bool IsAtFlank { get; }
    public bool TargetHasPositionalImmunity { get; }
    public bool HasTrueNorth { get; }

    #endregion

    #region IEchidnaContext Implementation

    public int SerpentOffering { get; }
    public int AnguineTribute { get; }
    public int RattlingCoils { get; }
    public bool IsReawakened { get; }
    public VPRActions.DreadCombo DreadCombo { get; }
    public VPRActions.SerpentCombo SerpentCombo { get; }

    public bool HasHuntersInstinct { get; }
    public float HuntersInstinctRemaining { get; }
    public bool HasSwiftscaled { get; }
    public float SwiftscaledRemaining { get; }
    public bool HasHonedSteel { get; }
    public bool HasHonedReavers { get; }
    public bool HasReadyToReawaken { get; }

    public bool HasFlankstungVenom { get; }
    public bool HasHindstungVenom { get; }
    public bool HasFlanksbaneVenom { get; }
    public bool HasHindsbaneVenom { get; }
    public bool HasGrimskinsVenom { get; }
    public bool HasGrimhuntersVenom { get; }

    public bool HasPoisedForTwinfang { get; }
    public bool HasPoisedForTwinblood { get; }

    public bool HasNoxiousGnash { get; }
    public float NoxiousGnashRemaining { get; }

    public EchidnaStatusHelper StatusHelper { get; }
    public MeleeDpsPartyHelper PartyHelper { get; }
    public EchidnaDebugState Debug { get; }

    public IPartyCoordinationService? PartyCoordinationService { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    public EchidnaContext(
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
        IPositionalService positionalService,
        EchidnaStatusHelper statusHelper,
        MeleeDpsPartyHelper partyHelper,
        EchidnaDebugState debugState,
        int serpentOffering,
        int anguineTribute,
        int rattlingCoils,
        VPRActions.DreadCombo dreadCombo,
        VPRActions.SerpentCombo serpentCombo,
        int comboStep,
        uint lastComboAction,
        float comboTimeRemaining,
        bool isAtRear,
        bool isAtFlank,
        bool targetHasPositionalImmunity,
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

        IsAtRear = isAtRear;
        IsAtFlank = isAtFlank;
        TargetHasPositionalImmunity = targetHasPositionalImmunity;
        HasTrueNorth = statusHelper.HasTrueNorth(player);

        SerpentOffering = serpentOffering;
        AnguineTribute = anguineTribute;
        RattlingCoils = rattlingCoils;
        DreadCombo = dreadCombo;
        SerpentCombo = serpentCombo;
        IsReawakened = anguineTribute > 0;

        HasHuntersInstinct = statusHelper.HasHuntersInstinct(player);
        HuntersInstinctRemaining = statusHelper.GetHuntersInstinctRemaining(player);
        HasSwiftscaled = statusHelper.HasSwiftscaled(player);
        SwiftscaledRemaining = statusHelper.GetSwiftscaledRemaining(player);
        HasHonedSteel = statusHelper.HasHonedSteel(player);
        HasHonedReavers = statusHelper.HasHonedReavers(player);
        HasReadyToReawaken = statusHelper.HasReadyToReawaken(player);

        HasFlankstungVenom = statusHelper.HasFlankstungVenom(player);
        HasHindstungVenom = statusHelper.HasHindstungVenom(player);
        HasFlanksbaneVenom = statusHelper.HasFlanksbaneVenom(player);
        HasHindsbaneVenom = statusHelper.HasHindsbaneVenom(player);
        HasGrimskinsVenom = statusHelper.HasGrimskinsVenom(player);
        HasGrimhuntersVenom = statusHelper.HasGrimhuntersVenom(player);

        HasPoisedForTwinfang = statusHelper.HasPoisedForTwinfang(player);
        HasPoisedForTwinblood = statusHelper.HasPoisedForTwinblood(player);

        PartyHealthMetrics = CalculatePartyHealth(player);

        _currentTarget = targetingService.FindEnemyForAction(
            configuration.Targeting.EnemyStrategy,
            VPRActions.SteelFangs.ActionId,
            player);

        if (_currentTarget != null)
        {
            HasNoxiousGnash = statusHelper.HasNoxiousGnash(_currentTarget, player.EntityId);
            NoxiousGnashRemaining = statusHelper.GetNoxiousGnashRemaining(_currentTarget, player.EntityId);
        }
        else
        {
            HasNoxiousGnash = false;
            NoxiousGnashRemaining = 0f;
        }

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
        Debug.SerpentOffering = SerpentOffering;
        Debug.AnguineTribute = AnguineTribute;
        Debug.RattlingCoils = RattlingCoils;
        Debug.DreadCombo = DreadCombo;
        Debug.SerpentCombo = SerpentCombo;

        Debug.IsReawakened = IsReawakened;
        Debug.HasHuntersInstinct = HasHuntersInstinct;
        Debug.HasSwiftscaled = HasSwiftscaled;
        Debug.HuntersInstinctRemaining = HuntersInstinctRemaining;
        Debug.SwiftscaledRemaining = SwiftscaledRemaining;

        Debug.HasHonedSteel = HasHonedSteel;
        Debug.HasHonedReavers = HasHonedReavers;
        Debug.HasReadyToReawaken = HasReadyToReawaken;

        Debug.HasFlankstungVenom = HasFlankstungVenom;
        Debug.HasHindstungVenom = HasHindstungVenom;
        Debug.HasFlanksbaneVenom = HasFlanksbaneVenom;
        Debug.HasHindsbaneVenom = HasHindsbaneVenom;

        Debug.HasPoisedForTwinfang = HasPoisedForTwinfang;
        Debug.HasPoisedForTwinblood = HasPoisedForTwinblood;

        Debug.HasNoxiousGnash = HasNoxiousGnash;
        Debug.NoxiousGnashRemaining = NoxiousGnashRemaining;

        Debug.IsAtRear = IsAtRear;
        Debug.IsAtFlank = IsAtFlank;
        Debug.HasTrueNorth = HasTrueNorth;
        Debug.TargetHasPositionalImmunity = TargetHasPositionalImmunity;

        Debug.ComboStep = ComboStep;

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";
    }
}

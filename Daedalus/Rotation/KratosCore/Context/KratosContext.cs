using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.KratosCore.Helpers;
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

namespace Daedalus.Rotation.KratosCore.Context;

public sealed class KratosContext : IKratosContext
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

    #region IKratosContext Implementation

    public MonkForm CurrentForm { get; }
    public bool HasFormlessFist { get; }
    public bool HasPerfectBalance { get; }
    public int PerfectBalanceStacks { get; }

    public int Chakra { get; }
    public byte BeastChakra1 { get; }
    public byte BeastChakra2 { get; }
    public byte BeastChakra3 { get; }
    public int BeastChakraCount { get; }
    public bool HasLunarNadi { get; }
    public bool HasSolarNadi { get; }
    public bool HasBothNadi { get; }

    public bool HasDisciplinedFist { get; }
    public float DisciplinedFistRemaining { get; }
    public bool HasLeadenFist { get; }
    public bool HasRiddleOfFire { get; }
    public float RiddleOfFireRemaining { get; }
    public bool HasBrotherhood { get; }
    public bool HasRiddleOfWind { get; }

    public bool HasRaptorsFury { get; }
    public bool HasCoeurlsFury { get; }
    public bool HasOpooposFury { get; }
    public bool HasFiresRumination { get; }
    public bool HasWindsRumination { get; }

    public bool HasDemolishOnTarget { get; }
    public float DemolishRemaining { get; }

    public KratosStatusHelper StatusHelper { get; }
    public MeleeDpsPartyHelper PartyHelper { get; }
    public KratosDebugState Debug { get; }

    public IPartyCoordinationService? PartyCoordinationService { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    public KratosContext(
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
        KratosStatusHelper statusHelper,
        MeleeDpsPartyHelper partyHelper,
        KratosDebugState debugState,
        int chakra,
        byte[] beastChakra,
        bool hasLunarNadi,
        bool hasSolarNadi,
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

        Chakra = chakra;
        BeastChakra1 = beastChakra[0];
        BeastChakra2 = beastChakra[1];
        BeastChakra3 = beastChakra[2];
        BeastChakraCount = CountBeastChakra(beastChakra);
        HasLunarNadi = hasLunarNadi;
        HasSolarNadi = hasSolarNadi;
        HasBothNadi = hasLunarNadi && hasSolarNadi;

        CurrentForm = statusHelper.GetCurrentForm(player);
        HasFormlessFist = statusHelper.HasFormlessFist(player);
        HasPerfectBalance = statusHelper.HasPerfectBalance(player);
        PerfectBalanceStacks = statusHelper.GetPerfectBalanceStacks(player);

        HasDisciplinedFist = statusHelper.HasDisciplinedFist(player);
        DisciplinedFistRemaining = statusHelper.GetDisciplinedFistRemaining(player);
        HasLeadenFist = statusHelper.HasLeadenFist(player);
        HasRiddleOfFire = statusHelper.HasRiddleOfFire(player);
        RiddleOfFireRemaining = statusHelper.GetRiddleOfFireRemaining(player);
        HasBrotherhood = statusHelper.HasBrotherhood(player);
        HasRiddleOfWind = statusHelper.HasRiddleOfWind(player);

        HasRaptorsFury = statusHelper.HasRaptorsFury(player);
        HasCoeurlsFury = statusHelper.HasCoeurlsFury(player);
        HasOpooposFury = statusHelper.HasOpooposFury(player);
        HasFiresRumination = statusHelper.HasFiresRumination(player);
        HasWindsRumination = statusHelper.HasWindsRumination(player);

        PartyHealthMetrics = CalculatePartyHealth(player);

        _currentTarget = targetingService.FindEnemyForAction(
            configuration.Targeting.EnemyStrategy,
            MNKActions.Bootshine.ActionId,
            player);

        if (_currentTarget != null)
        {
            HasDemolishOnTarget = statusHelper.HasDemolish(_currentTarget, player.EntityId);
            DemolishRemaining = statusHelper.GetDemolishRemaining(_currentTarget, player.EntityId);
        }
        else
        {
            HasDemolishOnTarget = false;
            DemolishRemaining = 0f;
        }

        UpdateDebugState();
    }

    private static int CountBeastChakra(byte[] beastChakra)
    {
        var count = 0;
        if (beastChakra[0] != 0) count++;
        if (beastChakra[1] != 0) count++;
        if (beastChakra[2] != 0) count++;
        return count;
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
        Debug.CurrentForm = CurrentForm;
        Debug.HasPerfectBalance = HasPerfectBalance;
        Debug.PerfectBalanceStacks = PerfectBalanceStacks;
        Debug.HasFormlessFist = HasFormlessFist;

        Debug.Chakra = Chakra;
        Debug.BeastChakraState = KratosDebugState.FormatBeastChakra(BeastChakra1, BeastChakra2, BeastChakra3);
        Debug.BeastChakraCount = BeastChakraCount;
        Debug.HasLunarNadi = HasLunarNadi;
        Debug.HasSolarNadi = HasSolarNadi;

        Debug.HasDisciplinedFist = HasDisciplinedFist;
        Debug.DisciplinedFistRemaining = DisciplinedFistRemaining;
        Debug.HasLeadenFist = HasLeadenFist;
        Debug.HasRiddleOfFire = HasRiddleOfFire;
        Debug.RiddleOfFireRemaining = RiddleOfFireRemaining;
        Debug.HasBrotherhood = HasBrotherhood;
        Debug.HasRiddleOfWind = HasRiddleOfWind;

        Debug.HasRaptorsFury = HasRaptorsFury;
        Debug.HasCoeurlsFury = HasCoeurlsFury;
        Debug.HasOpooposFury = HasOpooposFury;
        Debug.HasFiresRumination = HasFiresRumination;
        Debug.HasWindsRumination = HasWindsRumination;

        Debug.HasDemolishOnTarget = HasDemolishOnTarget;
        Debug.DemolishRemaining = DemolishRemaining;

        Debug.IsAtRear = IsAtRear;
        Debug.IsAtFlank = IsAtFlank;
        Debug.HasTrueNorth = HasTrueNorth;
        Debug.TargetHasPositionalImmunity = TargetHasPositionalImmunity;

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";
    }
}

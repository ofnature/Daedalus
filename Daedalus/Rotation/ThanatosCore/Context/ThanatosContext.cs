using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ThanatosCore.Helpers;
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

namespace Daedalus.Rotation.ThanatosCore.Context;

public sealed class ThanatosContext : IThanatosContext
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
    public bool HasSwiftcast => false; // Melee DPS don't use Swiftcast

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

    #region IThanatosContext Implementation

    public int Soul { get; }
    public int Shroud { get; }
    public int LemureShroud { get; }
    public int VoidShroud { get; }
    public bool IsEnshrouded { get; }
    public float EnshroudTimer { get; }

    public bool HasSoulReaver { get; }
    public int SoulReaverStacks { get; }
    public bool HasExecutioner { get; }
    public int ExecutionerStacks { get; }
    public bool HasEnhancedGibbet { get; }
    public bool HasEnhancedGallows { get; }
    public bool HasEnhancedVoidReaping { get; }
    public bool HasEnhancedCrossReaping { get; }

    public bool HasArcaneCircle { get; }
    public float ArcaneCircleRemaining { get; }
    public bool HasBloodsownCircle { get; }
    public int ImmortalSacrificeStacks { get; }
    public bool HasSoulsow { get; }

    public bool HasPerfectioParata { get; }
    public bool HasOblatio { get; }
    public bool HasIdealHost { get; }
    public bool HasEnhancedHarpe { get; }

    public bool HasDeathsDesign { get; }
    public float DeathsDesignRemaining { get; }

    public ThanatosStatusHelper StatusHelper { get; }
    public MeleeDpsPartyHelper PartyHelper { get; }
    public ThanatosDebugState Debug { get; }

    public IPartyCoordinationService? PartyCoordinationService { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    public ThanatosContext(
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
        ThanatosStatusHelper statusHelper,
        MeleeDpsPartyHelper partyHelper,
        ThanatosDebugState debugState,
        int soul,
        int shroud,
        int lemureShroud,
        int voidShroud,
        float enshroudTimer,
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

        Soul = soul;
        Shroud = shroud;
        LemureShroud = lemureShroud;
        VoidShroud = voidShroud;
        EnshroudTimer = enshroudTimer;
        IsEnshrouded = lemureShroud > 0 || enshroudTimer > 0;

        HasSoulReaver = statusHelper.HasSoulReaver(player);
        SoulReaverStacks = statusHelper.GetSoulReaverStacks(player);
        HasExecutioner = statusHelper.HasExecutioner(player);
        ExecutionerStacks = statusHelper.GetExecutionerStacks(player);
        HasEnhancedGibbet = statusHelper.HasEnhancedGibbet(player);
        HasEnhancedGallows = statusHelper.HasEnhancedGallows(player);
        HasEnhancedVoidReaping = statusHelper.HasEnhancedVoidReaping(player);
        HasEnhancedCrossReaping = statusHelper.HasEnhancedCrossReaping(player);

        HasArcaneCircle = statusHelper.HasArcaneCircle(player);
        ArcaneCircleRemaining = statusHelper.GetArcaneCircleRemaining(player);
        HasBloodsownCircle = statusHelper.HasBloodsownCircle(player);
        ImmortalSacrificeStacks = statusHelper.GetImmortalSacrificeStacks(player);
        HasSoulsow = statusHelper.HasSoulsow(player);

        HasPerfectioParata = statusHelper.HasPerfectioParata(player);
        HasOblatio = statusHelper.HasOblatio(player);
        HasIdealHost = statusHelper.HasIdealHost(player);
        HasEnhancedHarpe = statusHelper.HasEnhancedHarpe(player);

        PartyHealthMetrics = CalculatePartyHealth(player);

        _currentTarget = targetingService.FindEnemyForAction(
            configuration.Targeting.EnemyStrategy,
            RPRActions.Slice.ActionId,
            player);

        if (_currentTarget != null)
        {
            HasDeathsDesign = statusHelper.HasDeathsDesign(_currentTarget, player.EntityId);
            DeathsDesignRemaining = statusHelper.GetDeathsDesignRemaining(_currentTarget, player.EntityId);
        }
        else
        {
            HasDeathsDesign = false;
            DeathsDesignRemaining = 0f;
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
        Debug.Soul = Soul;
        Debug.Shroud = Shroud;
        Debug.LemureShroud = LemureShroud;
        Debug.VoidShroud = VoidShroud;
        Debug.EnshroudTimer = EnshroudTimer;

        Debug.IsEnshrouded = IsEnshrouded;
        Debug.HasSoulReaver = HasSoulReaver;
        Debug.SoulReaverStacks = SoulReaverStacks;
        Debug.HasExecutioner = HasExecutioner;
        Debug.ExecutionerStacks = ExecutionerStacks;

        Debug.HasEnhancedGibbet = HasEnhancedGibbet;
        Debug.HasEnhancedGallows = HasEnhancedGallows;
        Debug.HasEnhancedVoidReaping = HasEnhancedVoidReaping;
        Debug.HasEnhancedCrossReaping = HasEnhancedCrossReaping;

        Debug.HasPerfectioParata = HasPerfectioParata;
        Debug.HasOblatio = HasOblatio;
        Debug.HasSoulsow = HasSoulsow;

        Debug.HasArcaneCircle = HasArcaneCircle;
        Debug.ImmortalSacrificeStacks = ImmortalSacrificeStacks;
        Debug.HasBloodsownCircle = HasBloodsownCircle;

        Debug.HasDeathsDesign = HasDeathsDesign;
        Debug.DeathsDesignRemaining = DeathsDesignRemaining;

        Debug.IsAtRear = IsAtRear;
        Debug.IsAtFlank = IsAtFlank;
        Debug.HasTrueNorth = HasTrueNorth;
        Debug.TargetHasPositionalImmunity = TargetHasPositionalImmunity;

        Debug.ComboStep = ComboStep;

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";
    }
}

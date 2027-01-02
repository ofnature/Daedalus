using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cache;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Party;
using Daedalus.Services.Tank;
using Daedalus.Services.Targeting;
using Daedalus.Rotation.NyxCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation.NyxCore.Context;

public sealed class NyxContext : INyxContext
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

    #region ITankRotationContext Implementation

    public IEnmityService EnmityService { get; }
    public ITankCooldownService TankCooldownService { get; }
    public IPartyCoordinationService? PartyCoordinationService { get; }
    public bool IsMainTank { get; }
    public bool HasTankStance { get; }
    public int ComboStep { get; }
    public uint LastComboAction { get; }
    public float ComboTimeRemaining { get; }

    #endregion

    #region INyxContext Implementation

    public int BloodGauge { get; }
    public int CurrentMp { get; }
    public int MaxMp { get; }
    public bool HasEnoughMpForTbn => CurrentMp >= DRKActions.TbnMpCost;
    public bool HasEnoughMpForEdge => CurrentMp >= DRKActions.EdgeFloodMpCost;

    public bool HasGrit { get; }
    public bool HasDarkside { get; }
    public float DarksideRemaining { get; }
    public bool HasBloodWeapon { get; }
    public float BloodWeaponRemaining { get; }
    public bool HasDelirium { get; }
    public int DeliriumStacks { get; }
    public bool HasDarkArts { get; }
    public bool HasScornfulEdge { get; }

    public bool HasActiveMitigation { get; }
    public bool HasLivingDead { get; }
    public bool HasWalkingDead { get; }
    public bool HasShadowWall { get; }
    public bool HasDarkMind { get; }
    public bool HasTheBlackestNight { get; }
    public bool HasOblation { get; }

    public bool HasLivingShadow { get; }

    public bool HasSaltedEarth { get; }

    public NyxStatusHelper StatusHelper { get; }
    public NyxPartyHelper PartyHelper { get; }
    public NyxDebugState Debug { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    public IBattleChara? CurrentTarget { get; private set; }
    private readonly float _darksideTimer;

    public NyxContext(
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
        IEnmityService enmityService,
        ITankCooldownService tankCooldownService,
        NyxStatusHelper statusHelper,
        NyxPartyHelper partyHelper,
        NyxDebugState debugState,
        int bloodGauge,
        float darksideTimer,
        int comboStep,
        uint lastComboAction,
        float comboTimeRemaining,
        bool hasDarkArts = false,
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
        ObjectTable = objectTable;
        PartyList = partyList;
        Log = log;

        EnmityService = enmityService;
        TankCooldownService = tankCooldownService;
        PartyCoordinationService = partyCoordinationService;
        TrainingService = trainingService;
        StatusHelper = statusHelper;
        PartyHelper = partyHelper;
        Debug = debugState;

        BloodGauge = bloodGauge;
        _darksideTimer = darksideTimer;
        ComboStep = comboStep;
        LastComboAction = lastComboAction;
        ComboTimeRemaining = comboTimeRemaining;

        CurrentMp = (int)player.CurrentMp;
        MaxMp = (int)player.MaxMp;

        PartyHealthMetrics = CalculatePartyHealth(player);

        CurrentTarget = targetingService.FindEnemyForAction(
            configuration.Targeting.EnemyStrategy,
            DRKActions.HardSlash.ActionId,
            player);

        IsMainTank = TankRoleHelper.ResolveIsMainTank(
            configuration.Tank.IsMainTankOverride,
            CurrentTarget,
            player.EntityId,
            partyHelper.FindCoTank(player) != null,
            enmityService);

        HasGrit = statusHelper.HasGrit(player);
        HasTankStance = HasGrit;

        HasDarkside = darksideTimer > 0;
        DarksideRemaining = darksideTimer;

        HasBloodWeapon = statusHelper.HasBloodWeapon(player);
        BloodWeaponRemaining = statusHelper.GetBloodWeaponRemaining(player);
        HasDelirium = statusHelper.HasDelirium(player);
        DeliriumStacks = statusHelper.GetDeliriumStacks(player);
        HasDarkArts = hasDarkArts; // a job-gauge flag, not a status
        HasScornfulEdge = statusHelper.HasScornfulEdge(player);

        HasActiveMitigation = statusHelper.HasActiveMitigation(player);
        HasLivingDead = statusHelper.HasLivingDead(player);
        HasWalkingDead = statusHelper.HasWalkingDead(player);
        HasShadowWall = statusHelper.HasShadowWall(player);
        HasDarkMind = statusHelper.HasDarkMind(player);
        HasTheBlackestNight = statusHelper.HasTheBlackestNight(player);
        HasOblation = statusHelper.HasOblation(player);

        HasLivingShadow = statusHelper.HasLivingShadow(player);

        HasSaltedEarth = statusHelper.HasSaltedEarth(player);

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
        Debug.ComboStep = ComboStep;
        Debug.ComboTimeRemaining = ComboTimeRemaining;

        Debug.BloodGauge = BloodGauge;
        Debug.CurrentMp = CurrentMp;
        Debug.MaxMp = MaxMp;

        Debug.HasDarkside = HasDarkside;
        Debug.DarksideRemaining = DarksideRemaining;

        Debug.HasDarkArts = HasDarkArts;

        Debug.HasGrit = HasGrit;

        Debug.HasBloodWeapon = HasBloodWeapon;
        Debug.BloodWeaponRemaining = BloodWeaponRemaining;
        Debug.HasDelirium = HasDelirium;
        Debug.DeliriumStacks = DeliriumStacks;
        Debug.HasScornfulEdge = HasScornfulEdge;
        Debug.HasLivingShadow = HasLivingShadow;

        Debug.HasActiveMitigation = HasActiveMitigation;
        Debug.ActiveMitigations = StatusHelper.GetActiveMitigations(Player);
        Debug.HasLivingDead = HasLivingDead;
        Debug.HasWalkingDead = HasWalkingDead;
        Debug.HasTheBlackestNight = HasTheBlackestNight;
        Debug.HasShadowWall = HasShadowWall;
        Debug.HasDarkMind = HasDarkMind;
        Debug.HasOblation = HasOblation;

        Debug.HasSaltedEarth = HasSaltedEarth;

        Debug.IsMainTank = IsMainTank;
        Debug.CurrentTarget = CurrentTarget?.Name?.TextValue ?? "None";
    }
}

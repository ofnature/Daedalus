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
using Daedalus.Rotation.HephaestusCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Training;
using Daedalus.Timeline;

namespace Daedalus.Rotation.HephaestusCore.Context;

public sealed class HephaestusContext : IHephaestusContext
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

    #region IHephaestusContext Implementation

    public int Cartridges { get; }
    public bool HasMaxCartridges => Cartridges >= GNBActions.MaxCartridges;
    public bool CanUseGnashingFang => Cartridges >= GNBActions.GnashingFangCost;
    public bool CanUseDoubleDown => Cartridges >= GNBActions.DoubleDownCost;

    public bool IsReadyToRip { get; }
    public bool IsReadyToTear { get; }
    public bool IsReadyToGouge { get; }
    public bool IsReadyToBlast { get; }
    public bool IsReadyToBrand { get; }
    public bool IsReadyToReign { get; }
    public bool HasAnyContinuationReady => IsReadyToRip || IsReadyToTear || IsReadyToGouge || IsReadyToBlast || IsReadyToBrand;

    public int ReignComboStep { get; }
    public bool IsInReignCombo => ReignComboStep > 0;

    public int GnashingFangStep { get; }
    public bool IsInGnashingFangCombo => GnashingFangStep > 0 && GnashingFangStep < 3;

    public bool HasRoyalGuard { get; }
    public bool HasNoMercy { get; }
    public float NoMercyRemaining { get; }

    public bool HasActiveMitigation { get; }
    public bool HasSuperbolide { get; }
    public bool HasNebula { get; }
    public bool HasHeartOfCorundum { get; }
    public bool HasCamouflage { get; }
    public bool HasAurora { get; }

    public bool HasSonicBreakDot { get; }
    public bool HasBowShockDot { get; }

    public HephaestusStatusHelper StatusHelper { get; }
    public HephaestusPartyHelper PartyHelper { get; }
    public HephaestusDebugState Debug { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    public IBattleChara? CurrentTarget { get; private set; }

    public HephaestusContext(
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
        HephaestusStatusHelper statusHelper,
        HephaestusPartyHelper partyHelper,
        HephaestusDebugState debugState,
        int cartridges,
        int gnashingFangStep,
        int reignComboStep,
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

        Cartridges = cartridges;
        GnashingFangStep = gnashingFangStep;
        ReignComboStep = reignComboStep;
        ComboStep = comboStep;
        LastComboAction = lastComboAction;
        ComboTimeRemaining = comboTimeRemaining;

        PartyHealthMetrics = CalculatePartyHealth(player);

        CurrentTarget = targetingService.FindEnemyForAction(
            configuration.Targeting.EnemyStrategy,
            GNBActions.KeenEdge.ActionId,
            player);

        IsMainTank = TankRoleHelper.ResolveIsMainTank(
            configuration.Tank.IsMainTankOverride,
            CurrentTarget,
            player.EntityId,
            partyHelper.FindCoTank(player) != null,
            enmityService);

        HasRoyalGuard = statusHelper.HasRoyalGuard(player);
        HasTankStance = HasRoyalGuard;

        IsReadyToRip = statusHelper.HasReadyToRip(player);
        IsReadyToTear = statusHelper.HasReadyToTear(player);
        IsReadyToGouge = statusHelper.HasReadyToGouge(player);
        IsReadyToBlast = statusHelper.HasReadyToBlast(player);
        IsReadyToBrand = statusHelper.HasReadyToBrand(player);
        IsReadyToReign = statusHelper.HasReadyToReign(player);

        HasNoMercy = statusHelper.HasNoMercy(player);
        NoMercyRemaining = statusHelper.GetNoMercyRemaining(player);

        HasActiveMitigation = statusHelper.HasActiveMitigation(player);
        HasSuperbolide = statusHelper.HasSuperbolide(player);
        HasNebula = statusHelper.HasNebula(player);
        HasHeartOfCorundum = statusHelper.HasHeartOfCorundum(player);
        HasCamouflage = statusHelper.HasCamouflage(player);
        HasAurora = statusHelper.HasAurora(player);

        HasSonicBreakDot = CurrentTarget != null && statusHelper.HasSonicBreakDebuff(CurrentTarget);
        HasBowShockDot = CurrentTarget != null && statusHelper.HasBowShockDebuff(CurrentTarget);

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

        Debug.Cartridges = Cartridges;

        Debug.GnashingFangStep = GnashingFangStep;
        Debug.IsInGnashingFangCombo = IsInGnashingFangCombo;

        Debug.ReignComboStep = ReignComboStep;
        Debug.IsInReignCombo = IsInReignCombo;

        Debug.IsReadyToRip = IsReadyToRip;
        Debug.IsReadyToTear = IsReadyToTear;
        Debug.IsReadyToGouge = IsReadyToGouge;
        Debug.IsReadyToBlast = IsReadyToBlast;
        Debug.IsReadyToBrand = IsReadyToBrand;
        Debug.IsReadyToReign = IsReadyToReign;

        Debug.HasRoyalGuard = HasRoyalGuard;

        Debug.HasNoMercy = HasNoMercy;
        Debug.NoMercyRemaining = NoMercyRemaining;

        Debug.HasActiveMitigation = HasActiveMitigation;
        Debug.ActiveMitigations = StatusHelper.GetActiveMitigations(Player);
        Debug.HasSuperbolide = HasSuperbolide;
        Debug.HasNebula = HasNebula;
        Debug.HasHeartOfCorundum = HasHeartOfCorundum;
        Debug.HasCamouflage = HasCamouflage;
        Debug.HasAurora = HasAurora;

        Debug.HasSonicBreakDot = HasSonicBreakDot;
        Debug.HasBowShockDot = HasBowShockDot;

        Debug.IsMainTank = IsMainTank;
        Debug.CurrentTarget = CurrentTarget?.Name?.TextValue ?? "None";
    }
}

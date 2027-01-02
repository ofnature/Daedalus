using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.PersephoneCore.Helpers;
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

namespace Daedalus.Rotation.PersephoneCore.Context;

public sealed class PersephoneContext : IPersephoneContext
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

    #endregion

    #region ICasterDpsRotationContext Implementation

    public int CurrentMp { get; }
    public int MaxMp { get; }
    public float MpPercent { get; }

    public bool IsCasting { get; }
    public float CastRemaining { get; }
    public bool CanSlidecast { get; }

    public bool HasSwiftcast { get; }
    public bool HasTriplecast { get; }
    public int TriplecastStacks { get; }
    public bool HasInstantCast { get; }

    #endregion

    #region IPersephoneContext Implementation

    public bool IsBahamutActive { get; }
    public bool IsPhoenixActive { get; }
    public bool IsSolarBahamutActive { get; }
    public bool IsDemiSummonActive { get; }
    public float DemiSummonTimer { get; }
    public int DemiSummonGcdsRemaining { get; }

    public int CurrentAttunement { get; }
    public int AttunementStacks { get; }
    public float AttunementTimer { get; }
    public bool IsIfritAttuned { get; }
    public bool IsTitanAttuned { get; }
    public bool IsGarudaAttuned { get; }

    public bool CanSummonIfrit { get; }
    public bool CanSummonTitan { get; }
    public bool CanSummonGaruda { get; }
    public int PrimalsAvailable { get; }

    public int AetherflowStacks { get; }
    public bool HasAetherflow { get; }

    public bool HasFurtherRuin { get; }
    public float FurtherRuinRemaining { get; }
    public bool HasSearingLight { get; }
    public float SearingLightRemaining { get; }
    public bool HasIfritsFavor { get; }
    public bool HasCrimsonStrikeReady { get; }
    public bool HasTitansFavor { get; }
    public bool HasGarudasFavor { get; }
    public bool HasRubysGlimmer { get; }
    public bool MountainBusterReady { get; }
    public bool HasRadiantAegis { get; }

    public bool SearingLightReady { get; }
    public bool EnergyDrainReady { get; }
    public bool EnkindleReady { get; }
    public bool AstralFlowReady { get; }
    public int RadiantAegisCharges { get; }
    public bool SwiftcastReady { get; }
    public bool LucidDreamingReady { get; }

    public bool HasUsedEnkindleThisPhase { get; private set; }
    public bool HasUsedAstralFlowThisPhase { get; private set; }

    public void MarkEnkindleUsed() => HasUsedEnkindleThisPhase = true;

    public void MarkAstralFlowUsed() => HasUsedAstralFlowThisPhase = true;
    public bool HasPetSummoned { get; }

    public PersephoneStatusHelper StatusHelper { get; }
    public PersephonePartyHelper PartyHelper { get; }
    public PersephoneDebugState Debug { get; }

    public IPartyCoordinationService? PartyCoordinationService { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    // Seconds per GCD used to estimate GCDs left in a demi phase.
    private const float GcdTime = 2.5f;

    public PersephoneContext(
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
        PersephoneStatusHelper statusHelper,
        PersephonePartyHelper partyHelper,
        PersephoneDebugState debugState,
        int aetherflowStacks,
        int attunement,
        int attunementStacks,
        float attunementTimer,
        float summonTimer,
        bool ifritReady,
        bool titanReady,
        bool garudaReady,
        bool isBahamutActive,
        bool isPhoenixActive,
        bool isSolarBahamutActive,
        bool hasUsedEnkindleThisPhase,
        bool hasUsedAstralFlowThisPhase,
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

        CurrentMp = (int)player.CurrentMp;
        MaxMp = (int)player.MaxMp;
        MpPercent = MaxMp > 0 ? (float)CurrentMp / MaxMp : 0f;

        IsCasting = player.IsCasting;
        CastRemaining = player.TotalCastTime - player.CurrentCastTime;
        CanSlidecast = IsCasting && CastRemaining <= 0.5f;

        HasTriplecast = false;
        TriplecastStacks = 0;
        HasSwiftcast = BaseStatusHelper.HasSwiftcast(player);
        HasInstantCast = HasSwiftcast;

        DemiSummonTimer = summonTimer;
        IsBahamutActive = isBahamutActive && summonTimer > 0;
        IsPhoenixActive = isPhoenixActive && summonTimer > 0;
        IsSolarBahamutActive = isSolarBahamutActive && summonTimer > 0;
        IsDemiSummonActive = summonTimer > 0;
        DemiSummonGcdsRemaining = IsDemiSummonActive ? (int)(DemiSummonTimer / GcdTime) : 0;

        CurrentAttunement = attunement;
        AttunementStacks = attunementStacks;
        AttunementTimer = attunementTimer;
        IsIfritAttuned = attunement == 1 && attunementStacks > 0;
        IsTitanAttuned = attunement == 2 && attunementStacks > 0;
        IsGarudaAttuned = attunement == 3 && attunementStacks > 0;

        CanSummonIfrit = ifritReady;
        CanSummonTitan = titanReady;
        CanSummonGaruda = garudaReady;
        PrimalsAvailable = (ifritReady ? 1 : 0) + (titanReady ? 1 : 0) + (garudaReady ? 1 : 0);

        AetherflowStacks = aetherflowStacks;
        HasAetherflow = aetherflowStacks > 0;

        var level = player.Level;

        HasFurtherRuin = statusHelper.HasFurtherRuin(player);
        FurtherRuinRemaining = statusHelper.GetFurtherRuinRemaining(player);
        HasSearingLight = statusHelper.HasSearingLight(player);
        SearingLightRemaining = statusHelper.GetSearingLightRemaining(player);
        HasIfritsFavor = statusHelper.HasIfritsFavor(player);
        HasCrimsonStrikeReady = statusHelper.HasCrimsonStrikeReady(player);
        HasTitansFavor = statusHelper.HasTitansFavor(player);
        HasGarudasFavor = statusHelper.HasGarudasFavor(player);
        HasRubysGlimmer = statusHelper.HasRubysGlimmer(player);
        HasRadiantAegis = statusHelper.HasRadiantAegis(player);
        MountainBusterReady = level >= SMNActions.MountainBuster.MinLevel
            && SMNActions.IsMountainBusterReady(actionService);

        PartyHealthMetrics = CalculatePartyHealth(player);

        _currentTarget = targetingService.FindEnemy(
            configuration.Targeting.EnemyStrategy,
            FFXIVConstants.CasterTargetingRange,
            player);

        SearingLightReady = level >= SMNActions.SearingLight.MinLevel &&
                           actionService.IsActionReady(SMNActions.SearingLight.ActionId);
        EnergyDrainReady = level >= SMNActions.EnergyDrain.MinLevel &&
                          actionService.IsActionReady(SMNActions.EnergyDrain.ActionId);

        EnkindleReady = false;
        if (IsDemiSummonActive)
        {
            var enkindleAction = SMNActions.GetEnkindleAction(
                IsBahamutActive, IsPhoenixActive, IsSolarBahamutActive);
            if (enkindleAction != null && level >= enkindleAction.MinLevel)
                EnkindleReady = actionService.CanExecuteAction(enkindleAction);
        }

        AstralFlowReady = false;
        if (IsDemiSummonActive)
        {
            var astralFlowAction = SMNActions.GetAstralFlowAction(
                IsBahamutActive, IsPhoenixActive, IsSolarBahamutActive);
            if (astralFlowAction != null && level >= astralFlowAction.MinLevel)
                AstralFlowReady = actionService.CanExecuteAction(astralFlowAction);
        }

        RadiantAegisCharges = level >= SMNActions.RadiantAegis.MinLevel
            ? (int)actionService.GetCurrentCharges(SMNActions.RadiantAegis.ActionId)
            : 0;

        SwiftcastReady = level >= RoleActions.Swiftcast.MinLevel &&
                        actionService.IsActionReady(RoleActions.Swiftcast.ActionId);
        LucidDreamingReady = level >= RoleActions.LucidDreaming.MinLevel &&
                            actionService.IsActionReady(RoleActions.LucidDreaming.ActionId);

        HasUsedEnkindleThisPhase = hasUsedEnkindleThisPhase;
        HasUsedAstralFlowThisPhase = hasUsedAstralFlowThisPhase;

        // BattleNpc SubKind 2 is a pet.
        HasPetSummoned = objectTable
            .OfType<IBattleNpc>()
            .Any(npc => npc.OwnerId == player.EntityId && npc.SubKind == 2);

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
        Debug.IsBahamutActive = IsBahamutActive;
        Debug.IsPhoenixActive = IsPhoenixActive;
        Debug.IsSolarBahamutActive = IsSolarBahamutActive;
        Debug.DemiSummonTimer = DemiSummonTimer;
        Debug.DemiSummonGcdsRemaining = DemiSummonGcdsRemaining;

        Debug.CurrentAttunement = CurrentAttunement;
        Debug.AttunementStacks = AttunementStacks;
        Debug.AttunementTimer = AttunementTimer;
        Debug.CanSummonIfrit = CanSummonIfrit;
        Debug.CanSummonTitan = CanSummonTitan;
        Debug.CanSummonGaruda = CanSummonGaruda;
        Debug.PrimalsAvailable = PrimalsAvailable;

        Debug.CurrentMp = CurrentMp;
        Debug.MaxMp = MaxMp;
        Debug.AetherflowStacks = AetherflowStacks;

        Debug.HasFurtherRuin = HasFurtherRuin;
        Debug.FurtherRuinRemaining = FurtherRuinRemaining;
        Debug.HasSearingLight = HasSearingLight;
        Debug.SearingLightRemaining = SearingLightRemaining;
        Debug.HasIfritsFavor = HasIfritsFavor;
        Debug.HasTitansFavor = HasTitansFavor;
        Debug.HasGarudasFavor = HasGarudasFavor;
        Debug.HasSwiftcast = HasSwiftcast;

        Debug.SearingLightReady = SearingLightReady;
        Debug.EnergyDrainReady = EnergyDrainReady;
        Debug.EnkindleReady = EnkindleReady;
        Debug.AstralFlowReady = AstralFlowReady;
        Debug.RadiantAegisCharges = RadiantAegisCharges;

        Debug.HasUsedEnkindleThisPhase = HasUsedEnkindleThisPhase;
        Debug.HasUsedAstralFlowThisPhase = HasUsedAstralFlowThisPhase;

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";

        if (IsSolarBahamutActive)
            Debug.Phase = "Solar Bahamut";
        else if (IsBahamutActive)
            Debug.Phase = "Bahamut";
        else if (IsPhoenixActive)
            Debug.Phase = "Phoenix";
        else if (IsIfritAttuned)
            Debug.Phase = "Ifrit";
        else if (IsTitanAttuned)
            Debug.Phase = "Titan";
        else if (IsGarudaAttuned)
            Debug.Phase = "Garuda";
        else if (PrimalsAvailable > 0)
            Debug.Phase = "Summon Ready";
        else
            Debug.Phase = "Waiting";
    }
}

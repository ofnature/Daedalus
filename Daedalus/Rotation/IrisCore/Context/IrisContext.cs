using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.IrisCore.Helpers;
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
using static Daedalus.Data.PCTActions;

namespace Daedalus.Rotation.IrisCore.Context;

public sealed class IrisContext : IIrisContext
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
    public IPartyCoordinationService? PartyCoordinationService { get; }
    public ITrainingService? TrainingService { get; }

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

    #region IIrisContext Implementation

    public int PaletteGauge { get; }
    public bool CanUseSubtractivePalette { get; }

    public int WhitePaint { get; }
    public bool HasWhitePaint { get; }
    public bool HasBlackPaint { get; }

    public bool HasCreatureCanvas { get; }
    public CreatureMotifType CreatureMotifType { get; }
    public bool HasWeaponCanvas { get; }
    public bool HasLandscapeCanvas { get; }

    public int LivingMuseCharges { get; }
    public bool LivingMuseReady { get; }
    public bool StrikingMuseReady { get; }
    public bool StarryMuseReady { get; }

    public bool MogReady { get; }
    public bool MadeenReady { get; }

    public bool IsInHammerCombo { get; }
    public int HammerComboStep { get; }
    public int HammerTimeStacks { get; }

    public int BaseComboStep { get; }
    public bool IsInSubtractiveCombo { get; }

    public bool HasStarryMuse { get; }
    public float StarryMuseRemaining { get; }
    public bool HasHyperphantasia { get; }
    public int HyperphantasiaStacks { get; }
    public bool HasInspiration { get; }
    public bool HasSubtractiveSpectrum { get; }
    public bool HasStarstruck { get; }
    public bool HasRainbowBright { get; }
    public bool HasHammerTime { get; }
    public bool HasSubtractivePalette { get; }
    public float SubtractivePaletteRemaining { get; }
    public bool HasMonochromeTones { get; }

    public bool SubtractivePaletteReady { get; }
    public bool TemperaCoatReady { get; }
    public bool TemperaGrassaReady { get; }
    public bool SmudgeReady { get; }
    public bool SwiftcastReady { get; }
    public bool LucidDreamingReady { get; }

    public IrisStatusHelper StatusHelper { get; }
    public CasterPartyHelper PartyHelper { get; }
    public IrisDebugState Debug { get; }

    public bool ShouldUseAoe { get; }
    public int NearbyEnemyCount { get; }
    public bool IsInBurstWindow { get; }
    public bool CanPaintMotif { get; }
    public bool NeedsCreatureMotif { get; }
    public bool NeedsWeaponMotif { get; }
    public bool NeedsLandscapeMotif { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    public IrisContext(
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
        IrisStatusHelper statusHelper,
        CasterPartyHelper partyHelper,
        IrisDebugState debugState,
        int paletteGauge,
        int whitePaint,
        byte creatureMotif,
        bool hasWeaponCanvas,
        bool hasLandscapeCanvas,
        bool mogReady,
        bool madeenReady,
        uint comboAction,
        float comboTimer,
        ITimelineService? timelineService = null,
        IPluginLog? log = null,
        IPartyCoordinationService? partyCoordinationService = null,
        ITrainingService? trainingService = null,
        ISmartAoEService? smartAoEService = null)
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

        // Subtractive Spectrum makes Subtractive Palette free, so it needs no gauge.
        PaletteGauge = paletteGauge;
        CanUseSubtractivePalette = paletteGauge >= 50 || statusHelper.HasSubtractiveSpectrum(player);

        // There is no black paint gauge flag: black paint is paint stacks plus the Monochrome Tones status.
        WhitePaint = whitePaint;
        HasWhitePaint = whitePaint > 0;
        HasBlackPaint = whitePaint > 0 && statusHelper.HasMonochromeTones(player);

        CreatureMotifType = (CreatureMotifType)creatureMotif;
        HasCreatureCanvas = creatureMotif != 0;
        HasWeaponCanvas = hasWeaponCanvas;
        HasLandscapeCanvas = hasLandscapeCanvas;

        MogReady = mogReady;
        MadeenReady = madeenReady;

        HasSwiftcast = BaseStatusHelper.HasSwiftcast(player);
        HasStarryMuse = statusHelper.HasStarryMuse(player);
        StarryMuseRemaining = statusHelper.GetStarryMuseRemaining(player);
        HasHyperphantasia = statusHelper.HasHyperphantasia(player);
        HyperphantasiaStacks = statusHelper.GetHyperphantasiaStacks(player);
        HasInspiration = statusHelper.HasInspiration(player);
        HasSubtractiveSpectrum = statusHelper.HasSubtractiveSpectrum(player);
        HasStarstruck = statusHelper.HasStarstruck(player);
        HasRainbowBright = statusHelper.HasRainbowBright(player);
        HasHammerTime = statusHelper.HasHammerTime(player);
        HammerTimeStacks = statusHelper.GetHammerTimeStacks(player);
        HasSubtractivePalette = statusHelper.HasSubtractivePalette(player);
        SubtractivePaletteRemaining = statusHelper.GetSubtractivePaletteRemaining(player);
        HasMonochromeTones = statusHelper.HasMonochromeTones(player);

        HasInstantCast = HasSwiftcast || HasRainbowBright || HasHyperphantasia;

        // Resolve AoE mode before the combo step: the adjusted-id probes depend on it.
        _currentTarget = targetingService.FindEnemy(
            configuration.Targeting.EnemyStrategy,
            FFXIVConstants.CasterTargetingRange,
            player);
        var aoeRadius = PCTActions.Fire2InRed.Radius;
        var pack = targetingService.CountEnemyPack(aoeRadius, player);
        debugState.EngagedEnemies = pack.Engaged;
        debugState.AoeRangeEnemies = pack.AoeRange;
        NearbyEnemyCount = _currentTarget is IBattleNpc battleTarget
            ? targetingService.CountEnemiesInRangeOfTarget(aoeRadius, battleTarget, player)
            : targetingService.CountEnemiesInRange(aoeRadius, player);
        var aoeEnemyCount = IrisSmartAoEHelper.RefineEnemyCountForAoE(
            smartAoEService, player, configuration, NearbyEnemyCount);
        ShouldUseAoe = PCTActions.ShouldUseAoe(
            aoeEnemyCount,
            player.Level,
            configuration.Pictomancer.AoEMinTargets,
            configuration.Pictomancer.EnableAoERotation);

        // Only Subtractive Palette stacks morph the combo buttons; Spectrum alone does not.
        var useSubtractiveRoute = configuration.Pictomancer.EnableSubtractiveCombo
                                  && HasSubtractivePalette;

        DetermineComboState(
            actionService,
            comboAction,
            comboTimer,
            player.Level,
            ShouldUseAoe,
            useSubtractiveRoute,
            out var baseStep,
            out var isSubtractive,
            out var hammerStep,
            out var inHammer);
        BaseComboStep = baseStep;
        IsInSubtractiveCombo = isSubtractive || HasSubtractivePalette;
        HammerComboStep = IrisActionProbes.ResolveHammerComboStep(
            actionService, hammerStep, HasHammerTime, HammerTimeStacks);
        IsInHammerCombo = inHammer || HasHammerTime;

        IsInBurstWindow = HasStarryMuse;

        CanPaintMotif = !inCombat || !IsCasting;
        NeedsCreatureMotif = !HasCreatureCanvas && player.Level >= PCTActions.CreatureMotif.MinLevel;
        NeedsWeaponMotif = !HasWeaponCanvas && player.Level >= PCTActions.WeaponMotif.MinLevel;
        NeedsLandscapeMotif = !HasLandscapeCanvas && player.Level >= PCTActions.LandscapeMotif.MinLevel;

        PartyHealthMetrics = CalculatePartyHealth(player);

        var level = player.Level;
        // Muse recasts live on the base action (Living, Steel, Scenic Muse), not the morphed button.
        StarryMuseReady = level >= PCTActions.StarryMuse.MinLevel &&
                         HasLandscapeCanvas &&
                         actionService.IsActionReady(PCTActions.ScenicMuse.ActionId) &&
                         IrisActionProbes.IsStarryMuseReady(actionService);
        LivingMuseReady = level >= PCTActions.LivingMuse.MinLevel &&
                         HasCreatureCanvas &&
                         actionService.IsActionReady(PCTActions.LivingMuse.ActionId) &&
                         IrisActionProbes.IsLivingMuseReadyForCreature(actionService, CreatureMotifType);
        LivingMuseCharges = level >= PCTActions.LivingMuse.MinLevel
            ? (int)actionService.GetCurrentCharges(PCTActions.LivingMuse.ActionId)
            : 0;
        StrikingMuseReady = level >= PCTActions.StrikingMuse.MinLevel &&
                          HasWeaponCanvas &&
                          actionService.IsActionReady(PCTActions.SteelMuse.ActionId) &&
                          IrisActionProbes.IsStrikingMuseReady(actionService);
        SubtractivePaletteReady = level >= PCTActions.SubtractivePalette.MinLevel &&
                                 CanUseSubtractivePalette &&
                                 !HasSubtractivePalette &&
                                 actionService.IsActionReady(PCTActions.SubtractivePalette.ActionId);
        TemperaCoatReady = level >= PCTActions.TemperaCoat.MinLevel &&
                         actionService.IsActionReady(PCTActions.TemperaCoat.ActionId);
        TemperaGrassaReady = level >= PCTActions.TemperaGrassa.MinLevel &&
                           actionService.IsActionReady(PCTActions.TemperaGrassa.ActionId);
        SmudgeReady = level >= PCTActions.Smudge.MinLevel &&
                     actionService.IsActionReady(PCTActions.Smudge.ActionId);
        SwiftcastReady = level >= RoleActions.Swiftcast.MinLevel &&
                        actionService.IsActionReady(RoleActions.Swiftcast.ActionId);
        LucidDreamingReady = level >= RoleActions.LucidDreaming.MinLevel &&
                            actionService.IsActionReady(RoleActions.LucidDreaming.ActionId);

        UpdateDebugState();
    }

    private static void DetermineComboState(
        IActionService actionService,
        uint comboAction,
        float comboTimer,
        byte level,
        bool shouldUseAoe,
        bool useSubtractiveRoute,
        out int baseStep,
        out bool isSubtractive,
        out int hammerStep,
        out bool inHammer)
    {
        hammerStep = 0;
        inHammer = false;

        if (comboTimer > 0)
        {
            if (comboAction == PCTActions.HammerStamp.ActionId)
            {
                hammerStep = 1;
                inHammer = true;
            }
            else if (comboAction == PCTActions.HammerBrush.ActionId)
            {
                hammerStep = 2;
                inHammer = true;
            }
        }

        IrisActionProbes.ResolveBaseComboStep(
            actionService,
            shouldUseAoe,
            level,
            useSubtractiveRoute,
            out baseStep,
            out isSubtractive);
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
        Debug.PaletteGauge = PaletteGauge;
        Debug.CanUseSubtractive = CanUseSubtractivePalette;

        Debug.WhitePaint = WhitePaint;
        Debug.HasBlackPaint = HasBlackPaint;

        Debug.CreatureMotif = CreatureMotifType switch
        {
            CreatureMotifType.None => "None",
            CreatureMotifType.Pom => "Pom",
            CreatureMotifType.Wing => "Wing",
            CreatureMotifType.Claw => "Claw",
            CreatureMotifType.Maw => "Maw",
            _ => "Unknown"
        };
        Debug.HasCreatureCanvas = HasCreatureCanvas;
        Debug.HasWeaponCanvas = HasWeaponCanvas;
        Debug.HasLandscapeCanvas = HasLandscapeCanvas;

        Debug.MogReady = MogReady;
        Debug.MadeenReady = MadeenReady;

        Debug.IsInHammerCombo = IsInHammerCombo;
        Debug.HammerComboStep = HammerComboStep;
        Debug.HammerComboStepName = HammerComboStep switch
        {
            0 => "Stamp",
            1 => "Brush",
            2 => "Polish",
            _ => "None"
        };

        Debug.BaseComboStep = BaseComboStep;
        Debug.IsInSubtractiveCombo = IsInSubtractiveCombo;

        Debug.HasStarryMuse = HasStarryMuse;
        Debug.StarryMuseRemaining = StarryMuseRemaining;
        Debug.HasHyperphantasia = HasHyperphantasia;
        Debug.HyperphantasiaStacks = HyperphantasiaStacks;
        Debug.HasInspiration = HasInspiration;
        Debug.HasSubtractiveSpectrum = HasSubtractiveSpectrum;
        Debug.HasRainbowBright = HasRainbowBright;
        Debug.HasStarstruck = HasStarstruck;
        Debug.HasSwiftcast = HasSwiftcast;
        Debug.HasHammerTime = HasHammerTime;
        Debug.HammerTimeStacks = HammerTimeStacks;

        Debug.StarryMuseReady = StarryMuseReady;
        Debug.LivingMuseReady = LivingMuseReady;
        Debug.LivingMuseCharges = LivingMuseCharges;
        Debug.StrikingMuseReady = StrikingMuseReady;
        Debug.SubtractivePaletteReady = SubtractivePaletteReady;
        Debug.TemperaCoatReady = TemperaCoatReady;
        Debug.TemperaGrassaReady = TemperaGrassaReady;
        Debug.SmudgeReady = SmudgeReady;

        Debug.CurrentMp = CurrentMp;
        Debug.MaxMp = MaxMp;

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";
        Debug.NearbyEnemies = NearbyEnemyCount;

        if (HasStarstruck)
            Debug.Phase = "Star Prism";
        else if (HasRainbowBright)
            Debug.Phase = "Rainbow Drip";
        else if (IsInHammerCombo || HasHammerTime)
            Debug.Phase = $"Hammer ({Debug.HammerComboStepName})";
        else if (HasStarryMuse)
            Debug.Phase = "Burst";
        else if (IsInSubtractiveCombo)
            Debug.Phase = "Subtractive";
        else if (InCombat)
            Debug.Phase = "Base Combo";
        else if (NeedsCreatureMotif || NeedsWeaponMotif || NeedsLandscapeMotif)
            Debug.Phase = "Painting";
        else
            Debug.Phase = "Waiting";
    }
}

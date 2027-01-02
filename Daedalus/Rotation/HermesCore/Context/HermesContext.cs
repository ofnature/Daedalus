using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.HermesCore.Helpers;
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

namespace Daedalus.Rotation.HermesCore.Context;

public sealed class HermesContext : IHermesContext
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

    #region IHermesContext Implementation

    public int Ninki { get; }
    public int Kazematoi { get; }

    public bool HasGameMudraStatus { get; }
    public bool IsMudraSequenceActive { get; }
    public bool IsMudraActive { get; }
    public int MudraCount { get; }
    public NINActions.MudraType Mudra1 { get; }
    public NINActions.MudraType Mudra2 { get; }
    public NINActions.MudraType Mudra3 { get; }
    public bool HasKassatsu { get; }
    public bool HasTenChiJin { get; }
    public int TenChiJinStacks { get; }

    public bool HasSuiton { get; }
    public float SuitonRemaining { get; }
    public bool HasBunshin { get; }
    public int BunshinStacks { get; }
    public bool HasPhantomKamaitachiReady { get; }
    public bool HasRaijuReady { get; }
    public int RaijuStacks { get; }
    public bool HasMeisui { get; }
    public bool HasTenriJindoReady { get; }

    public bool HasKunaisBaneOnTarget { get; }
    public float KunaisBaneRemaining { get; }
    public bool HasDokumoriOnTarget { get; }
    public float DokumoriRemaining { get; }
    public bool InMug { get; }
    public bool InTrickAttack { get; }

    public HermesStatusHelper StatusHelper { get; }
    public MeleeDpsPartyHelper PartyHelper { get; }
    public MudraHelper MudraHelper { get; }
    public HermesDebugState Debug { get; }

    public IPartyCoordinationService? PartyCoordinationService { get; }

    public ITrainingService? TrainingService { get; }

    #endregion

    private readonly IBattleChara? _currentTarget;

    public HermesContext(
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
        HermesStatusHelper statusHelper,
        MeleeDpsPartyHelper partyHelper,
        MudraHelper mudraHelper,
        HermesDebugState debugState,
        int ninki,
        int kazematoi,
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
        MudraHelper = mudraHelper;
        Debug = debugState;

        ComboStep = comboStep;
        LastComboAction = lastComboAction;
        ComboTimeRemaining = comboTimeRemaining;

        IsAtRear = isAtRear;
        IsAtFlank = isAtFlank;
        TargetHasPositionalImmunity = targetHasPositionalImmunity;
        HasTrueNorth = statusHelper.HasTrueNorth(player);

        Ninki = ninki;
        Kazematoi = kazematoi;

        InMug = HermesBurstWindowHelper.IsInMugWindow(actionService, (byte)player.Level);
        InTrickAttack = HermesBurstWindowHelper.IsInTrickAttackWindow(actionService, (byte)player.Level);

        HasGameMudraStatus = statusHelper.IsMudraActive(player);
        IsMudraSequenceActive = mudraHelper.IsSequenceActive;
        IsMudraActive = HasGameMudraStatus || IsMudraSequenceActive;
        MudraCount = mudraHelper.MudraCount;
        Mudra1 = mudraHelper.Mudra1;
        Mudra2 = mudraHelper.Mudra2;
        Mudra3 = mudraHelper.Mudra3;

        HasKassatsu = statusHelper.HasKassatsu(player);
        HasTenChiJin = statusHelper.HasTenChiJin(player);
        TenChiJinStacks = statusHelper.GetTenChiJinStacks(player);
        HasSuiton = statusHelper.HasSuiton(player) || mudraHelper.HasSuitonBurstLatch;
        SuitonRemaining = statusHelper.HasSuiton(player)
            ? statusHelper.GetSuitonRemaining(player)
            : mudraHelper.HasSuitonBurstLatch ? MudraHelper.SuitonBurstLatchSeconds : 0f;
        HasBunshin = statusHelper.HasBunshin(player);
        BunshinStacks = statusHelper.GetBunshinStacks(player);
        HasPhantomKamaitachiReady = statusHelper.HasPhantomKamaitachiReady(player);
        HasRaijuReady = statusHelper.HasRaijuReady(player);
        RaijuStacks = statusHelper.GetRaijuStacks(player);
        HasMeisui = statusHelper.HasMeisui(player);
        HasTenriJindoReady = statusHelper.HasTenriJindoReady(player);

        PartyHealthMetrics = CalculatePartyHealth(player);

        _currentTarget = targetingService.FindEnemyForAction(
            configuration.Targeting.EnemyStrategy,
            NINActions.SpinningEdge.ActionId,
            player);

        if (_currentTarget != null)
        {
            HasKunaisBaneOnTarget = statusHelper.HasKunaisBane(_currentTarget, player.EntityId);
            KunaisBaneRemaining = statusHelper.GetKunaisBaneRemaining(_currentTarget, player.EntityId);
            HasDokumoriOnTarget = statusHelper.HasDokumori(_currentTarget, player.EntityId);
            DokumoriRemaining = statusHelper.GetDokumoriRemaining(_currentTarget, player.EntityId);
        }
        else
        {
            HasKunaisBaneOnTarget = false;
            KunaisBaneRemaining = 0f;
            HasDokumoriOnTarget = false;
            DokumoriRemaining = 0f;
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
        Debug.Ninki = Ninki;
        Debug.Kazematoi = Kazematoi;

        Debug.IsMudraActive = IsMudraActive;
        Debug.HasGameMudraStatus = HasGameMudraStatus;
        Debug.IsMudraSequenceActive = IsMudraSequenceActive;
        Debug.MudraCount = MudraCount;
        Debug.MudraSequence = HermesDebugState.FormatMudraSequence(Mudra1, Mudra2, Mudra3);
        Debug.PendingNinjutsu = MudraHelper.TargetNinjutsu;
        Debug.NinjutsuSlotAdjustedId = ActionService.GetAdjustedActionId(NINActions.Ninjutsu.ActionId);
        Debug.NinjutsuSlotFromActionManager = HermesNinjutsuSlotProbe.GetSlotFromActionManager();
        Debug.NinjutsuSlotProbe = HermesNinjutsuSlotProbe.DescribeSlot(Debug.NinjutsuSlotAdjustedId);
        HermesNinjutsuMudraExecutor.PopulateTenChargeDebug(this, Debug);
        Debug.HasKassatsu = HasKassatsu;
        Debug.HasTenChiJin = HasTenChiJin;
        Debug.TenChiJinStacks = TenChiJinStacks;

        Debug.HasSuiton = HasSuiton;
        Debug.SuitonRemaining = SuitonRemaining;
        Debug.HasBunshin = HasBunshin;
        Debug.BunshinStacks = BunshinStacks;
        Debug.HasPhantomKamaitachiReady = HasPhantomKamaitachiReady;
        Debug.HasRaijuReady = HasRaijuReady;
        Debug.RaijuStacks = RaijuStacks;
        Debug.HasMeisui = HasMeisui;
        Debug.HasTenriJindoReady = HasTenriJindoReady;

        Debug.HasKunaisBaneOnTarget = HasKunaisBaneOnTarget;
        Debug.KunaisBaneRemaining = KunaisBaneRemaining;
        Debug.HasDokumoriOnTarget = HasDokumoriOnTarget;
        Debug.DokumoriRemaining = DokumoriRemaining;
        Debug.InMug = InMug;
        Debug.InTrickAttack = InTrickAttack;

        Debug.IsInBurstPhase = HermesTcjBurstGates.IsInBurstPhase(this);
        Debug.CanPushTenChiJinOgcd = HermesNinjutsuDiagnostics.TryGetTcjOgcdBlockReason(this, out var tcjBlock);
        Debug.TcjOgcdBlockReason = tcjBlock;

        Debug.ComboStep = ComboStep;
        Debug.ComboTimeRemaining = ComboTimeRemaining;

        Debug.IsAtRear = IsAtRear;
        Debug.IsAtFlank = IsAtFlank;
        Debug.HasTrueNorth = HasTrueNorth;
        Debug.TargetHasPositionalImmunity = TargetHasPositionalImmunity;

        Debug.CurrentTarget = _currentTarget?.Name?.TextValue ?? "None";
    }
}

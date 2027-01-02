using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Context;
using Daedalus.Rotation.ArtemisCore.Helpers;
using Daedalus.Rotation.ArtemisCore.Modules;
using Daedalus.Rotation.Base;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Positional;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Timeline;

namespace Daedalus.Rotation;

/// <summary>
/// Beastmaster, a limited job (level 1 to 50, no role actions). Role is metadata only: auto-movement is
/// suppressed by <see cref="LimitedJobContentPolicy"/>, and no action has a positional.
/// </summary>
[Rotation("Artemis", JobRegistry.Beastmaster, Role = RotationRole.MeleeDps)]
public sealed class Artemis : BaseMeleeDpsRotation<IArtemisContext, IArtemisModule>
{
    public override string Name => "Artemis";

    public override uint[] SupportedJobIds => [JobRegistry.Beastmaster];

    public override DebugState DebugState => _debugState;

    protected override List<IArtemisModule> Modules => _modules;

    public ArtemisDebugState ArtemisDebug => _artemisDebugState;

    private readonly ArtemisDebugState _artemisDebugState = new();
    private readonly DebugState _debugState = new();

    private readonly ArtemisInstinctTracker _instinct = new();
    private readonly MeleeDpsPartyHelper _partyHelper;
    private readonly List<IArtemisModule> _modules;
    private readonly ITimelineService? _timelineService;
    private readonly RotationScheduler _scheduler;
    private readonly ArtemisBattlehornState _battlehorns = new();
    private readonly Daedalus.Services.Beastmaster.BattlehornReader _battlehornReader;
    private readonly Daedalus.Services.Beastmaster.BeastmasterGaugeReader _gaugeReader;
    private readonly CaptureModule _capture;
    private readonly DamageModule _damage = new();
    private readonly ArtemisTrickPairing _pairing = new();
    private readonly ICombatEventService _combatEvents;
    private static readonly Daedalus.Services.Beastmaster.BattlehornGame HornGame = new();
    private readonly Daedalus.Services.Beastmaster.BattlehornAssigner _hornAssigner = new(HornGame);

    // Set each frame, read by the action-effect hook between frames.
    private uint _playerEntityId;
    private uint _familiarEntityId;

    private int _lastOutHorn = ArtemisFamiliarKeeper.None;
    private System.DateTime _familiarGoneSinceUtc = System.DateTime.MinValue;
    private System.DateTime _lastHornTryUtc = System.DateTime.MinValue;

    /// <summary>Horn presses the game refused in a row; reset when a familiar is out.</summary>
    private int _hornRefusals;

    private string _lastFamiliarName = "";

    /// <summary>Last wait reason logged by the keeper and by the pre-fight Borrow, so each is logged once.</summary>
    private string _hornWaitLogged = "", _preBorrowWaitLogged = "";

    /// <summary>When the boss pull was first held back for the first beast and the pre-fight Borrow.</summary>
    private System.DateTime _pullHoldSinceUtc = System.DateTime.MinValue;

    /// <summary>The first beast is out and the pre-fight Borrow is done or cannot be: nothing left to wait for.</summary>
    private bool _prePullSettled;

    /// <summary>This pull's hold has been let go; not held again until a fight has been fought.</summary>
    private bool _pullHoldReleased;

    protected override bool HoldsBossPull(IPlayerCharacter player)
    {
        if (_pullHoldReleased)
            return false;

        var now = System.DateTime.UtcNow;
        var first = _pullHoldSinceUtc == System.DateTime.MinValue;
        if (first)
            _pullHoldSinceUtc = now;
        var held = (now - _pullHoldSinceUtc).TotalSeconds;
        var cfg = Configuration.Beastmaster;
        var hold = ArtemisFamiliarKeeper.HoldsThePull(
            Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard,
            Daedalus.Services.Beastmaster.CrucibleHints.Degree > 0 || cfg.CrucibleGoal == CrucibleTeamGoal.Legendary,
            cfg.KeepFamiliarOut, _prePullSettled, held);
        if (hold)
        {
            // The boss engine walks the toon to the boss as soon as it names it, and the horn is a cast.
            RotationServices.BossModSafety?.RequestHold(1d);
            if (first)
                RotationServices.DebugLog?.Log(
                    Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
                    "[Crucible] pull held: the first beast and the Borrow go out first");
            return true;
        }

        _pullHoldReleased = true;
        if (!first)
        {
            RotationServices.BossModSafety?.RequestHold(0d);
            RotationServices.DebugLog?.Log(
                Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
                $"[Crucible] pull opened after {held:0.0}s ({(_prePullSettled ? "ready" : "out of time")}); horns: {HornNames()}");
        }

        return false;
    }

    private System.DateTime _preBorrowPressedUtc = System.DateTime.MinValue;
    private bool _preBorrowGaveUp;

    public Artemis(
        IPluginLog log,
        IActionTracker actionTracker,
        ICombatEventService combatEventService,
        IDamageIntakeService damageIntakeService,
        IDamageTrendService damageTrendService,
        Configuration configuration,
        IObjectTable objectTable,
        IPartyList partyList,
        ITargetingService targetingService,
        IHpPredictionService hpPredictionService,
        ActionService actionService,
        IPlayerStatsService playerStatsService,
        IDebuffDetectionService debuffDetectionService,
        IPositionalService positionalService,
        IJobGauges jobGauges,
        IPositionalMovementService? positionalMovementService = null,
        ITimelineService? timelineService = null,
        IErrorMetricsService? errorMetrics = null,
        Daedalus.Services.Consumables.ITinctureDispatcher? tinctureDispatcher = null,
        Daedalus.Services.Pull.IPullIntentService? pullIntentService = null,
        Daedalus.Services.Beastmaster.BeastCaptureLedger? beastCaptureLedger = null)
        : base(
            log,
            actionTracker,
            combatEventService,
            damageIntakeService,
            damageTrendService,
            configuration,
            objectTable,
            partyList,
            targetingService,
            hpPredictionService,
            actionService,
            playerStatsService,
            debuffDetectionService,
            positionalService,
            burstWindowService: null,
            errorMetrics: errorMetrics,
            positionalMovementService: positionalMovementService,
            tinctureDispatcher: tinctureDispatcher,
            pullIntentService: pullIntentService)
    {
        _timelineService = timelineService;
        _partyHelper = new MeleeDpsPartyHelper(objectTable, partyList);
        _scheduler = new RotationScheduler(actionService, jobGauges, configuration, timelineService, errorMetrics);

        _battlehornReader = new Daedalus.Services.Beastmaster.BattlehornReader(log);
        _gaugeReader = new Daedalus.Services.Beastmaster.BeastmasterGaugeReader(log);

        // The action-effect hook sees our Battlehorn presses and the familiar's own actions (the moment to answer its Trick).
        _combatEvents = combatEventService;
        _combatEvents.OnAbilityUsed += OnAbilityUsed;
        _capture = new CaptureModule(beastCaptureLedger, _battlehornReader.IsPetUnlocked);

        // Capture first: a missed capture window cannot be retried this pull.
        _modules = [_capture, _damage];
        _modules.Sort((a, b) => a.Priority.CompareTo(b.Priority));
    }

    #region Abstract Implementation

    /// <summary>Empty: ClientStructs has no Beastmaster gauge; BeastmasterGaugeReader reads it when the context is built.</summary>
    protected override void ReadGaugeValues() { }

    /// <summary>Smash Axe, Axeblade Bite, Shieldsplitter: one chain, no AoE variant.</summary>
    protected override int DetermineComboStep(uint comboAction, float comboTimer)
        => ComputeComboStep(comboAction, comboTimer);

    internal static int ComputeComboStep(uint comboAction, float comboTimer)
    {
        if (comboTimer <= 0)
            return 0;

        return comboAction switch
        {
            44879 => 1, // Smash Axe
            44883 => 2, // Axeblade Bite
            _ => 0,
        };
    }

    /// <summary>Beastmaster spends TP, not MP.</summary>
    protected override void UpdateMpForecast(IPlayerCharacter player)
        => MpForecastService.Update((int)player.CurrentMp, (int)player.MaxMp, hasLucidDreaming: false);

    /// <summary>
    /// Out of combat, keep the Battlehorns on the chosen team (the assigner opens the Master's Bestiary to set
    /// them). Runs here, not in a module, so it also works with no target.
    /// </summary>
    protected override void UpdateJobSpecificServices(IPlayerCharacter player, bool inCombat)
    {
        base.UpdateJobSpecificServices(player, inCombat);

        var cfg = Configuration.Beastmaster;
        _hornAssigner.Tick(
            () => _battlehornReader.UnlockedCount() is null ? null
                : BattlehornTeams.ById(cfg.BattlehornTeam) is { } team
                ? BattlehornTeams.Resolve(team, cfg.SavedBattlehorns,
                    no => _battlehornReader.IsPetUnlocked((uint)no) == true).Rows
                : new int[3],
            allowed: cfg.AutoSetBattlehorns && !inCombat);
    }

    protected override IArtemisContext CreateContext(IPlayerCharacter player, bool inCombat, bool isMoving)
        => new ArtemisContext(
            player: player,
            inCombat: inCombat,
            isMoving: isMoving,
            canExecuteGcd: ActionService.CanExecuteGcd,
            canExecuteOgcd: ActionService.CanExecuteOgcd,
            actionService: ActionService,
            actionTracker: ActionTracker,
            combatEventService: CombatEventService,
            damageIntakeService: DamageIntakeService,
            damageTrendService: DamageTrendService,
            frameCache: FrameCache,
            configuration: Configuration,
            debuffDetectionService: DebuffDetectionService,
            hpPredictionService: HpPredictionService,
            mpForecastService: MpForecastService,
            playerStatsService: PlayerStatsService,
            targetingService: TargetingService,
            objectTable: ObjectTable,
            partyList: PartyList,
            partyHelper: _partyHelper,
            instinct: _instinct,
            debugState: _artemisDebugState,
            comboStep: ComboStep,
            lastComboAction: LastComboAction,
            comboTimeRemaining: ComboTimeRemaining,
            timelineService: _timelineService,
            log: Log,
            trickPairing: _pairing,
            activeBattlehornRow: _battlehorns.Active?.PactNameId ?? 0,
            gauge: _gaugeReader.TryRead(),
            noReplacementHorn: NoReplacementHorn(player),
            wespeWaiting: WespeWaiting(player),
            wespeInRoster: WespeInRoster());

    /// <summary>
    /// No horn but the out beast's own is ready (see ArtemisFamiliarKeeper.NoReplacementHorn). Reads the horns'
    /// cooldowns, not the press status, which also says no during an animation lock and made the check flicker.
    /// </summary>
    private bool NoReplacementHorn(IPlayerCharacter player)
    {
        System.Span<bool> usable = stackalloc bool[ArtemisBattlehornState.SlotCount];
        for (var i = 0; i < usable.Length; i++)
        {
            var horn = BSTActions.Battlehorns[i];
            usable[i] = !_battlehorns[i].IsEmpty
                && ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, horn)
                && ActionService.IsActionReady(horn.ActionId);
        }

        return ArtemisFamiliarKeeper.NoReplacementHorn(_battlehorns.IsPopulatedFromGame, _lastOutHorn, usable);
    }

    /// <summary>A Wespe sits in a horn other than the out one, ready or not (see ArtemisFamiliarKeeper.WespeInRoster).</summary>
    private bool WespeInRoster()
    {
        System.Span<uint> beasts = stackalloc uint[ArtemisBattlehornState.SlotCount];
        for (var i = 0; i < beasts.Length; i++)
            beasts[i] = _battlehorns[i].PactNameId;
        return ArtemisFamiliarKeeper.WespeInRoster(_battlehorns.IsPopulatedFromGame, _lastOutHorn, beasts);
    }

    /// <summary>A Wespe waits in a ready horn other than the out one (see ArtemisFamiliarKeeper.WespeWaiting).</summary>
    private bool WespeWaiting(IPlayerCharacter player)
    {
        System.Span<bool> usable = stackalloc bool[ArtemisBattlehornState.SlotCount];
        System.Span<uint> beasts = stackalloc uint[ArtemisBattlehornState.SlotCount];
        for (var i = 0; i < usable.Length; i++)
        {
            var horn = BSTActions.Battlehorns[i];
            beasts[i] = _battlehorns[i].PactNameId;
            usable[i] = !_battlehorns[i].IsEmpty
                && ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, horn)
                && ActionService.IsActionReady(horn.ActionId);
        }

        return ArtemisFamiliarKeeper.WespeWaiting(_battlehorns.IsPopulatedFromGame, _lastOutHorn, beasts, usable);
    }

    protected override void SyncDebugState(IArtemisContext context)
    {
        _debugState.PlanningState = _artemisDebugState.PlanningState;
        _debugState.PlannedAction = _artemisDebugState.PlannedAction;
        _debugState.DpsState = _artemisDebugState.DamageState;

        _debugState.PlayerHpPercent = (float)context.Player.CurrentHp / context.Player.MaxHp;
        _debugState.PartyListCount = context.PartyList.Length;
        _debugState.TargetInfo = TargetingDebugHelper.FormatTargetInfo(null, context.TargetingService);
    }

    protected override void ExecuteModules(IArtemisContext context, bool isMoving, bool inCombat)
    {
        if (Configuration.Targeting.PauseAllOnStandStillPunisher
            && PlayerSafetyHelper.IsStandStillPunisherActive(context.Player))
            return;
        if (Configuration.Targeting.PauseOnPlayerChannel
            && PlayerSafetyHelper.IsPlayerIntentChannelActive(context.Player))
            return;

        // Drop the instinct chain when combat ends: its 7s window cannot survive a pull gap.
        _lastOutHorn = ArtemisFamiliarKeeper.LastOutBetweenFights(
            _lastOutHorn, Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard, inCombat);
        if (!inCombat)
        {
            _instinct.Reset();
            _capture.Reset();
            _pairing.Reset();
        }

        if (RotationServices.Condition?[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat] == true)
        {
            _pullHoldSinceUtc = System.DateTime.MinValue;
            _pullHoldReleased = false;
            _prePullSettled = false;
        }

        _playerEntityId = context.Player.EntityId;
        _familiarEntityId = context is ArtemisContext artemisContext ? artemisContext.FamiliarEntityId : 0;
        if (!context.HasFamiliar)
            _pairing.Reset();

        // The roster changes out of combat, so it is re-read each frame (three bytes).
        _battlehornReader.TryRead(_battlehorns);
        _artemisDebugState.Battlehorns = _battlehorns.Describe(
                context.FamiliarBeast?.Name ?? (context.HasFamiliar ? "unidentified familiar" : null),
                Daedalus.Services.Beastmaster.FamiliarLookup.HasOneWithNature(context.Player))
            + (context.FamiliarBeast is { } beast ? $" (Trick {beast.TrickAffinity})" : "")
            + (context.Gauge is { } gauge ? $" | {gauge.Describe()}" : " | gauge unreadable");

        // On a board before the fight: Borrow a skin from a beast on the horns, then open on the first horn.
        if (TryPreBorrow(context, isMoving, inCombat))
            return;

        // No familiar: call one back first. The horn is a cast, so the modules sit this frame out.
        if (TryKeepFamiliarOut(context, isMoving))
            return;

        _scheduler.Reset();
        foreach (var module in _modules)
            module.CollectCandidates(context, _scheduler, isMoving);

        // oGCDs go first, not only in a weave window: the instinctual skills are weaponskills on their own 5s recast.
        if (inCombat && ActionService.CanExecuteOgcd)
            _scheduler.DispatchOgcd(context);

        if (ActionService.CanExecuteGcd)
        {
            var gcd = _scheduler.DispatchGcd(context);
            if (StuckReasonHelper.Describe(gcd.Dispatched, gcd.GateFailReasons) is { } stuck)
                context.Debug.DamageState = stuck;
        }
    }

    #endregion

    /// <summary>
    /// Pre-fight Borrow on a Crucible board (plan from BMRV and TPLemont D3 clears): between fights, call a Beastkin
    /// (else Vilekin) from the second or third horn, Borrow its skin, then call the first horn back. The card waits on
    /// Beast Mode (its 90s is halted while a familiar is out) and DamageModule keeps it until used. A horn swap out of
    /// combat costs no horn cooldown. Returns true when something was sent this frame.
    /// </summary>
    private bool TryPreBorrow(IArtemisContext context, bool isMoving, bool inCombat)
    {
        if (inCombat)
        {
            _preBorrowGaveUp = false;
            _preBorrowPressedUtc = System.DateTime.MinValue;
            _preBorrowWaitLogged = "";
            return false;
        }

        var player = context.Player;
        var now = System.DateTime.UtcNow;
        var cfg = Configuration.Beastmaster;
        var wanted = Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard
            && cfg.EnableBorrow && cfg.KeepFamiliarOut && _battlehorns.IsPopulatedFromGame
            && ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, BSTActions.Borrow);
        // The gap after a horn or a Borrow: nothing is pressed inside it, but what is already done is still read.
        var gapOver = (now - _lastHornTryUtc).TotalSeconds >= ArtemisFamiliarKeeper.PreBorrowGapSeconds;
        _prePullSettled = !wanted && context.HasFamiliar; // no Borrow to make: the first beast is all the pull waits for
        if (!wanted || (context.HasFamiliar && context.FamiliarBeast == null))
            return false; // a familiar not yet identified: its horn is unknown

        // A card beast's battle (the Banemite's Geshunpest): Borrow is saved for it, since pressed here its 30s
        // recast would still be running when that beast comes out.
        if (Daedalus.Services.Beastmaster.CrucibleTracker.Current.Enemy is { } foe
            && CrucibleDegreeTeams.CardBeast(Daedalus.Services.Beastmaster.CrucibleHints.Degree, foe.Battle) is { } cardBeast)
        {
            _prePullSettled = context.HasFamiliar;
            if (context.HasFamiliar)
                LogPreBorrowWait($"no Borrow before this fight: it is kept for {BstFamiliars.ByBestiaryNo((uint)cardBeast)?.Name ?? "a beast"}'s card");
            return false;
        }

        System.Span<BeastClassification> kins = stackalloc BeastClassification[ArtemisBattlehornState.SlotCount];
        var outSlot = ArtemisFamiliarKeeper.None;
        for (var i = 0; i < kins.Length; i++)
        {
            var no = _battlehorns[i].PactNameId;
            kins[i] = _battlehorns[i].IsEmpty
                ? BeastClassification.Unknown
                : BstFamiliars.ByBestiaryNo(no)?.Classification ?? BeastClassification.Unknown;
            if (context.FamiliarBeast is { } beast && (uint)beast.BestiaryNo == no)
                outSlot = i;
        }

        // The plan's pick for this battle, else the kin rule.
        var planBeast = Daedalus.Services.Beastmaster.CrucibleTracker.Current.Enemy is { } planFoe
            ? CrucibleDegreeTeams.PreBorrowBeast(Daedalus.Services.Beastmaster.CrucibleHints.Degree, planFoe.Battle)
            : null;
        var planSlot = ArtemisFamiliarKeeper.None;
        for (var i = 0; planBeast != null && i < kins.Length; i++)
        {
            if (!_battlehorns[i].IsEmpty && _battlehorns[i].PactNameId == (uint)planBeast.Value)
                planSlot = i;
        }

        var preSlot = planSlot != ArtemisFamiliarKeeper.None ? planSlot : ArtemisFamiliarKeeper.PickPreBorrowSlot(kins);
        if (preSlot == ArtemisFamiliarKeeper.None)
        {
            _prePullSettled = context.HasFamiliar;
            if (context.HasFamiliar)
                LogPreBorrowWait($"nothing to borrow: no Beastkin or Vilekin on the second or third horn ({HornNames()})");
            return false;
        }

        var card = planSlot != ArtemisFamiliarKeeper.None
            ? ArtemisCooldownRules.KinshipCard(kins[preSlot])
            : ArtemisFamiliarKeeper.PreBorrowCard(kins[preSlot]);
        var modeId = ActionService.GetAdjustedActionId(BSTActions.BeastMode.ActionId);
        var cardHeld = ArtemisFamiliarKeeper.HoldsCardWorthKeeping(modeId);
        if (cardHeld && modeId == card)
            _damage.PreBorrowedCardId = card;

        // A Borrow that did not take within a retry gap is not pressed again before this fight.
        if (!cardHeld && _preBorrowPressedUtc != System.DateTime.MinValue
            && (now - _preBorrowPressedUtc).TotalSeconds >= ArtemisFamiliarKeeper.RetrySeconds)
        {
            _preBorrowGaveUp = true;
            _preBorrowPressedUtc = System.DateTime.MinValue;
            RotationServices.DebugLog?.Log(
                Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Warning,
                "[Crucible] pre-borrow: Borrow did not take; opening without it");
        }

        var mounted = RotationServices.Condition?[
            Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted] == true;
        var pressable = ArtemisFamiliarKeeper.CanPressHornNow(
            ActionService.AnimationLockRemaining, ActionService.SecondsSinceLastAction, ActionService.GcdRemaining);
        var canAct = !player.IsDead && player.CurrentHp > 0 && !isMoving && !mounted && !player.IsCasting
            && !HornGame.IsBestiaryOpen() && pressable;
        // With no beast out the game refuses Borrow whatever its recast, so only the recast decides whether the Borrow
        // beast is worth calling; it then comes out first, with no detour through the first horn.
        var borrowReady = context.HasFamiliar
            ? ActionService.GetActionStatusCode(BSTActions.Borrow.ActionId, player.GameObjectId) == 0
            : ActionService.IsActionReady(BSTActions.Borrow.ActionId);
        var step = ArtemisFamiliarKeeper.NextPreBorrowStep(
            true, canAct, preSlot, outSlot, cardHeld || _preBorrowGaveUp, borrowReady);
        // The card is in hand (or the Borrow was given up) and the beast out is not the one it came from: ready.
        // So is a Borrow still on its recast with none pressed: there is nothing to wait for but a beast.
        var borrowOnRecast = _preBorrowPressedUtc == System.DateTime.MinValue
                             && !ActionService.IsActionReady(BSTActions.Borrow.ActionId);
        // Borrowed from the first horn itself, it is already the beast the fight opens on.
        _prePullSettled = step == ArtemisFamiliarKeeper.PreBorrowStep.None && (cardHeld || _preBorrowGaveUp || borrowOnRecast)
                          && context.HasFamiliar && (outSlot != preSlot || preSlot == 0);
        if (!gapOver)
            return false;
        if (step == ArtemisFamiliarKeeper.PreBorrowStep.None && !cardHeld && !_preBorrowGaveUp)
        {
            LogPreBorrowWait(ArtemisFamiliarKeeper.HornWait(
                    player.IsDead || player.CurrentHp == 0, isMoving, mounted, player.IsCasting, HornGame.IsBestiaryOpen(),
                    pressable, anyHornReady: true) is { } why
                ? $"waiting: {why}"
                : outSlot == preSlot ? "waiting: Borrow is not ready" : "waiting: the horn is not ready");
        }

        var name = BstFamiliars.ByBestiaryNo(_battlehorns[preSlot].PactNameId)?.Name ?? "the beast";
        var cardName = card == BSTActions.BeastskinId ? "Beastskin"
            : card == BSTActions.VileskinId ? "Vileskin"
            : card == BSTActions.ScaleskinId ? "Scaleskin"
            : card == BSTActions.SoulCrushId ? "Soul Crush"
            : card == BSTActions.QuellingWaveId ? "Quelling Wave"
            : "card";
        switch (step)
        {
            case ArtemisFamiliarKeeper.PreBorrowStep.SummonBeast:
                return BlowHornForPreBorrow(player, preSlot, $"[Crucible] pre-borrow: calling {name} for its {cardName}", now);
            case ArtemisFamiliarKeeper.PreBorrowStep.Borrow:
                // Pressed and waiting for the card: not again (given up after a retry gap, above). The first horn
                // follows as soon as the card is held, with no gap of its own.
                if (_preBorrowPressedUtc != System.DateTime.MinValue)
                    return false;
                if (!ActionService.ExecuteOgcd(BSTActions.Borrow, player.GameObjectId))
                    return false;
                _preBorrowPressedUtc = now;
                _damage.PreBorrowedCardId = card;
                _artemisDebugState.PlannedAction = $"Borrow ({name}, before the fight)";
                RotationServices.DebugLog?.Log(
                    Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
                    $"[Crucible] pre-borrow: Borrow from {name} ({cardName})");
                return true;
            case ArtemisFamiliarKeeper.PreBorrowStep.SummonOpener:
                return BlowHornForPreBorrow(player, 0, "[Crucible] pre-borrow: card held, calling the first horn back", now);
            default:
                return false;
        }
    }

    private bool BlowHornForPreBorrow(IPlayerCharacter player, int slot, string log, System.DateTime now)
    {
        var horn = BSTActions.Battlehorns[slot];
        if (!ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, horn)
            || ActionService.GetActionStatusCode(horn.ActionId, player.GameObjectId) != 0)
            return false;

        _lastHornTryUtc = now;
        if (!ActionService.ExecuteOgcd(horn, player.GameObjectId))
            return false;

        _artemisDebugState.PlannedAction = horn.Name;
        _artemisDebugState.DamageState = "Pre-fight Borrow";
        RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info, log);
        return true;
    }

    /// <summary>Blow a Battlehorn when no familiar is out. Returns true when a horn was sent this frame.</summary>
    private bool TryKeepFamiliarOut(IArtemisContext context, bool isMoving)
    {
        var now = System.DateTime.UtcNow;
        var player = context.Player;

        if (context.HasFamiliar)
        {
            var nameNow = context.FamiliarBeast?.Name ?? "a familiar";
            if (_familiarGoneSinceUtc != System.DateTime.MinValue && context.InCombat)
                LogFamiliar($"{nameNow} is out after {(now - _familiarGoneSinceUtc).TotalSeconds:0.0}s with no familiar");
            _lastFamiliarName = nameNow;
            _hornRefusals = 0;
            _hornWaitLogged = "";
            _familiarGoneSinceUtc = System.DateTime.MinValue;

            // Learn the horn from the beast itself, so a death right after a plugin reload (no horn cast seen)
            // still brings the right one back.
            if (context.FamiliarBeast is { } beast)
            {
                for (var i = 0; i < ArtemisBattlehornState.SlotCount; i++)
                {
                    if (_battlehorns[i].PactNameId == (uint)beast.BestiaryNo)
                        _lastOutHorn = i;
                }
            }

            return TrySwapOutFalling(context, isMoving, now) || TrySpareForBuster(context, isMoving, now);
        }

        if (_familiarGoneSinceUtc == System.DateTime.MinValue)
        {
            _familiarGoneSinceUtc = now;
            if (context.InCombat)
                LogFamiliar($"{(_lastFamiliarName.Length > 0 ? _lastFamiliarName : "the familiar")} is gone; horns: {HornNames()}");
        }

        // Bomb push: no familiar until the worm is caught (it would push the bomb off line). Set last frame.
        if (_damage.HoldsFamiliarForBombPush)
        {
            _artemisDebugState.DamageState = "Bomb push — no familiar until the worm is caught";
            return false;
        }

        System.Span<bool> usable = stackalloc bool[ArtemisBattlehornState.SlotCount];
        for (var i = 0; i < usable.Length; i++)
        {
            var horn = BSTActions.Battlehorns[i];
            usable[i] = !_battlehorns[i].IsEmpty
                && ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, horn)
                && ActionService.GetActionStatusCode(horn.ActionId, player.GameObjectId) == 0;
        }

        var mounted = RotationServices.Condition?[
            Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted] == true;
        // Not with the Master's Bestiary open: reassigning a horn there dismisses the familiar on purpose,
        // and a horn blown in the middle of it would fight whoever is doing the assigning.
        var pressable = ArtemisFamiliarKeeper.CanPressHornNow(
            ActionService.AnimationLockRemaining, ActionService.SecondsSinceLastAction, ActionService.GcdRemaining);
        var canAct = !player.IsDead && player.CurrentHp > 0 && !isMoving && !mounted && !player.IsCasting
            && !HornGame.IsBestiaryOpen() && pressable;
        if (context.InCombat && Configuration.Beastmaster.KeepFamiliarOut
            && ArtemisFamiliarKeeper.HornWait(
                player.IsDead || player.CurrentHp == 0, isMoving, mounted, player.IsCasting, HornGame.IsBestiaryOpen(),
                pressable, AnyReady(usable)) is { } wait
            && wait != _hornWaitLogged)
        {
            _hornWaitLogged = wait;
            LogFamiliar($"no familiar for {(now - _familiarGoneSinceUtc).TotalSeconds:0.0}s, the horn waits: {wait}");
        }

        var slot = ArtemisFamiliarKeeper.PickHorn(
            Configuration.Beastmaster.KeepFamiliarOut, context.HasFamiliar, canAct,
            (now - _familiarGoneSinceUtc).TotalSeconds, (now - _lastHornTryUtc).TotalSeconds,
            // On a Crucible board before the fight, the first horn: the order is set per battle, and the beast last
            // out belonged to the previous battle.
            Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard && !context.InCombat
                ? ArtemisFamiliarKeeper.None
                : _lastOutHorn,
            usable);
        if (slot == ArtemisFamiliarKeeper.None)
            return false;

        _lastHornTryUtc = now;
        var chosen = BSTActions.Battlehorns[slot];
        var gone = (now - _familiarGoneSinceUtc).TotalSeconds;
        if (!ActionService.ExecuteOgcd(chosen, player.GameObjectId))
        {
            // Ready, then refused: once is likely a press colliding with another, so the usual gap; repeated refusals
            // back off further, since each one is an error toast.
            _hornRefusals++;
            var backoff = ArtemisFamiliarKeeper.RefusedBackoffSeconds(_hornRefusals);
            _lastHornTryUtc = now.AddSeconds(backoff - ArtemisFamiliarKeeper.RetrySeconds);
            if (context.InCombat)
                LogFamiliar($"{chosen.Name} ({HornName(slot)}) refused by the game, {gone:0.0}s with no familiar "
                            + $"(lock {ActionService.AnimationLockRemaining:0.00}, GCD {ActionService.GcdRemaining:0.00}): "
                            + $"next try in {backoff:0}s", warning: true);
            return false;
        }

        _artemisDebugState.PlannedAction = chosen.Name;
        _artemisDebugState.DamageState = "No familiar — calling one back";
        if (context.InCombat)
            LogFamiliar($"{chosen.Name} ({HornName(slot)}) pressed, {gone:0.0}s after the last one left");
        return true;
    }

    /// <summary>
    /// A falling familiar whose Parting Blow is on cooldown (DamageModule.SwapOutWanted, set last frame): blow the next
    /// ready horn to switch it out before it is knocked out. Returns true when a horn was sent.
    /// </summary>
    private bool TrySwapOutFalling(IArtemisContext context, bool isMoving, System.DateTime now)
    {
        if (!_damage.SwapOutWanted || !_battlehorns.IsPopulatedFromGame)
            return false;

        var player = context.Player;
        System.Span<bool> usable = stackalloc bool[ArtemisBattlehornState.SlotCount];
        for (var i = 0; i < usable.Length; i++)
        {
            var horn = BSTActions.Battlehorns[i];
            usable[i] = !_battlehorns[i].IsEmpty
                && ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, horn)
                && ActionService.IsActionReady(horn.ActionId);
        }

        var pressable = ArtemisFamiliarKeeper.CanPressHornNow(
            ActionService.AnimationLockRemaining, ActionService.SecondsSinceLastAction, ActionService.GcdRemaining);
        var canAct = !player.IsDead && player.CurrentHp > 0 && !isMoving && !player.IsCasting && pressable;
        var slot = ArtemisFamiliarKeeper.PickSwapHorn(
            true, canAct, (now - _lastHornTryUtc).TotalSeconds, _lastOutHorn, usable);
        if (slot == ArtemisFamiliarKeeper.None)
            return false;

        _lastHornTryUtc = now;
        var chosen = BSTActions.Battlehorns[slot];
        var outName = context.FamiliarBeast?.Name ?? "the familiar";
        if (!ActionService.ExecuteOgcd(chosen, player.GameObjectId))
        {
            LogFamiliar($"{outName} falling: {chosen.Name} ({HornName(slot)}) refused by the game "
                        + $"(lock {ActionService.AnimationLockRemaining:0.00}, GCD {ActionService.GcdRemaining:0.00})", warning: true);
            return false;
        }

        _artemisDebugState.PlannedAction = $"{chosen.Name} (swap {outName} out — falling, Parting Blow on cooldown)";
        RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
            $"[Crucible] {outName} falling and Parting Blow on cooldown: {chosen.Name} ({HornName(slot)}) swaps it out");
        return true;
    }

    private static bool AnyReady(System.ReadOnlySpan<bool> horns)
    {
        foreach (var ready in horns)
        {
            if (ready)
                return true;
        }

        return false;
    }

    /// <summary>
    /// A tankbuster is coming, the beast out is kept for a later battle and the beastmaster is hurt
    /// (DamageModule.SpareForBusterWanted, set last frame): blow the horn of a beast no later battle needs, to take
    /// the hit. Returns true when a horn was sent.
    /// </summary>
    private bool TrySpareForBuster(IArtemisContext context, bool isMoving, System.DateTime now)
    {
        if (!_damage.SpareForBusterWanted || !_battlehorns.IsPopulatedFromGame
            || !Daedalus.Services.Beastmaster.CrucibleHints.BeastsNeededLaterKnown)
            return false;

        var player = context.Player;
        var neededLater = Daedalus.Services.Beastmaster.CrucibleHints.BeastsNeededLater;
        System.Span<bool> usable = stackalloc bool[ArtemisBattlehornState.SlotCount];
        System.Span<bool> spare = stackalloc bool[ArtemisBattlehornState.SlotCount];
        for (var i = 0; i < usable.Length; i++)
        {
            var horn = BSTActions.Battlehorns[i];
            usable[i] = !_battlehorns[i].IsEmpty
                && ActionAvailability.MeetsLevelAndLearned(player.Level, ActionService, horn)
                && ActionService.IsActionReady(horn.ActionId);
            spare[i] = !_battlehorns[i].IsEmpty
                && !System.Linq.Enumerable.Contains(neededLater, (int)_battlehorns[i].PactNameId);
        }

        var pressable = ArtemisFamiliarKeeper.CanPressHornNow(
            ActionService.AnimationLockRemaining, ActionService.SecondsSinceLastAction, ActionService.GcdRemaining);
        var canAct = !player.IsDead && player.CurrentHp > 0 && !isMoving && !player.IsCasting && pressable;
        var slot = ArtemisFamiliarKeeper.PickSpareHorn(
            true, canAct, (now - _lastHornTryUtc).TotalSeconds, _lastOutHorn, usable, spare);
        if (slot == ArtemisFamiliarKeeper.None)
            return false;

        _lastHornTryUtc = now;
        var chosen = BSTActions.Battlehorns[slot];
        var outName = context.FamiliarBeast?.Name ?? "the familiar";
        var hp = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 0f;
        if (!ActionService.ExecuteOgcd(chosen, player.GameObjectId))
        {
            LogFamiliar($"a tankbuster is coming: {chosen.Name} ({HornName(slot)}) refused by the game "
                        + $"(lock {ActionService.AnimationLockRemaining:0.00}, GCD {ActionService.GcdRemaining:0.00})", warning: true);
            return false;
        }

        _artemisDebugState.PlannedAction = $"{chosen.Name} ({HornName(slot)} takes the tankbuster — {outName} is kept)";
        RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
            $"[Crucible] a tankbuster is coming and you are at {hp:P0}: {chosen.Name} ({HornName(slot)}) comes out to take it, "
            + $"{outName} is kept for a later battle");
        return true;
    }

    private string HornName(int slot)
        => _battlehorns[slot].IsEmpty ? "empty"
            : BstFamiliars.ByBestiaryNo(_battlehorns[slot].PactNameId)?.Name ?? $"#{_battlehorns[slot].PactNameId}";

    private string HornNames()
        => string.Join(" > ", System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, ArtemisBattlehornState.SlotCount), HornName));

    private static void LogFamiliar(string message, bool warning = false)
        => RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Action,
            warning ? Daedalus.Services.Debug.DebugLogSeverity.Warning : Daedalus.Services.Debug.DebugLogSeverity.Info,
            "[Familiar] " + message);

    /// <summary>Logs each distinct reason once between fights.</summary>
    private void LogPreBorrowWait(string why)
    {
        if (why == _preBorrowWaitLogged)
            return;
        _preBorrowWaitLogged = why;
        RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Action, Daedalus.Services.Debug.DebugLogSeverity.Info,
            "[Crucible] pre-borrow: " + why);
    }

    /// <summary>Battlehorn action ids, in slot order.</summary>
    private static readonly uint[] BattlehornIds = [44881, 44892, 44894];

    /// <summary>Auto-attack action ids: the familiar's swings are not its Trick resolving.</summary>
    private static bool IsAutoAttack(uint actionId) => actionId is 7 or 8;

    private void OnAbilityUsed(uint casterEntityId, uint actionId)
    {
        if (casterEntityId == 0)
            return;

        if (casterEntityId == _playerEntityId)
        {
            var slot = System.Array.IndexOf(BattlehornIds, actionId);
            if (slot >= 0)
            {
                _battlehorns.OnSummoned(slot);
                _lastOutHorn = slot;
            }

            return;
        }

        if (casterEntityId == _familiarEntityId && !IsAutoAttack(actionId))
            _pairing.OnFamiliarAction();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _combatEvents.OnAbilityUsed -= OnAbilityUsed;
        base.Dispose(disposing);
    }
}

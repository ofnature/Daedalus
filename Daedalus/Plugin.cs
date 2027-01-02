using System;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Ipc;
using Daedalus.Rotation;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Calculation;
using Daedalus.Services.Combat;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Debug;
using Daedalus.Services.Healing;
using Daedalus.Services.Input;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Services.Scholar;
using Daedalus.Services.Cache;
using Daedalus.Services.Tank;
using Daedalus.Services.Positional;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Services.Analytics;
using Daedalus.Services.FFLogs;
using Daedalus.Services.Training;
using Daedalus.Timeline;
using Daedalus.Training;
using Daedalus.Localization;
using Daedalus.Services.Drawing;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Windows;
using Daedalus.Windows.Debug.Tabs;
using Daedalus.Windows.Training;

namespace Daedalus;

public sealed class Plugin : IDalamudPlugin
{
    public const string PluginVersion = "0.1.147";
    private const string CommandName = "/daedalus";

    /// <summary>LAN relay channel for Necromancer Deep Freeze "heal me to full" announcements.</summary>
    private const string DoomTopOffChannel = "daedalus.doom.topoff";
    private const string CommandAlias = "/dae";

    private readonly IDalamudPluginInterface pluginInterface;
    private readonly IFramework framework;
    private readonly IObjectTable objectTable;
    private readonly IPartyList partyList;
    private readonly IPluginLog log;
    private readonly IClientState clientState;
    private readonly ICommandManager commandManager;
    private readonly IChatGui chatGui;
    private readonly Daedalus.Services.Beastmaster.BeastCaptureLedger beastCaptureLedger;
#if DEBUG
    private readonly Daedalus.Services.Beastmaster.GaugeScanWatcher? gaugeScanWatcher;
#endif
    private readonly IDataManager dataManager;
    private readonly ICondition condition;
    private readonly IGameConfig gameConfig;
    private readonly IJobGauges jobGauges;
    private readonly ITargetManager targetManager;
    private Daedalus.Services.Combat.StrikingDummyReset? strikingDummyReset;
    private Daedalus.Services.Beastmaster.CrucibleTracker? crucibleTracker;
    private CrucibleWindow? crucibleWindow;
    private CrucibleTeamWindow? crucibleTeamWindow;
    private readonly CrucibleResultWindow crucibleResultWindow = new();
    private readonly Daedalus.Services.Beastmaster.CrucibleResultWatcher crucibleResultWatcher = new();
    private Daedalus.Services.Beastmaster.CrucibleRunLedgerFile? crucibleRunLedger;
    private Daedalus.Services.Beastmaster.CrucibleRecorder? crucibleRecorder;
    private Daedalus.Services.Beastmaster.CrucibleHornSetter? crucibleHornSetter;
    private Daedalus.Services.Beastmaster.CrucibleRosterLoader? crucibleRosterLoader;
    private Daedalus.Services.Beastmaster.CrucibleAutoPilot? crucibleAutoPilot;
    private Daedalus.Services.Beastmaster.CrucibleLoop? crucibleLoop;
    private Daedalus.Services.Beastmaster.CrucibleWalker? crucibleWalker;
    private Daedalus.Services.Beastmaster.CrucibleBestiaryScanner? crucibleBestiaryScanner;
    private Func<int, bool>? crucibleIsCaptured;
    private Func<Daedalus.Data.CrucibleBoard, System.Collections.Generic.IReadOnlyList<int>>? crucibleRosterFor;
    private Daedalus.Services.Beastmaster.CrucibleBonusWatcher? crucibleBonusWatcher;

    // Original AutoFaceTargetOnAction value, restored on unload.
    private bool? _originalAutoFaceTarget;

    private readonly Configuration configuration;
    private readonly ActionTracker actionTracker;
    private readonly CombatEventService combatEventService;
    private readonly DamageIntakeService damageIntakeService;
    private readonly DoTTrackingService dotTrackingService;
    private readonly HealingIntakeService healingIntakeService;
    private readonly DamageTrendService damageTrendService;
    private readonly CooldownPlanner cooldownPlanner;
    private readonly TargetingService targetingService;
    private readonly GapCloserSafetyService gapCloserSafetyService;
    private readonly TimeToKillService timeToKillService;
    private readonly ShieldTrackingService shieldTrackingService;
    private readonly HpPredictionService hpPredictionService;
    private readonly ActionService actionService;
    private readonly Dalamud.Plugin.Services.IToastGui toastGui;
    private readonly Daedalus.Services.Debug.DebugLogService debugLogService;
    private readonly PlayerStatsService playerStatsService;
    private readonly HealingSpellSelector healingSpellSelector;
    private readonly SpellStatusService spellStatusService;
    private readonly DebugService debugService;
    private readonly DebuffDetectionService debuffDetectionService;
    private readonly RotationManager rotationManager;
    private readonly ServiceContainer serviceContainer;
    private readonly RotationFactory rotationFactory;

    private readonly EnmityService enmityService;
    private readonly TankCooldownService tankCooldownService;

    private readonly PositionalService positionalService;
    private readonly VNavService vNavService;
    private readonly MovementArbiter movementArbiter;
    private readonly BossHandlingRouter bossModSafetyService;
    private readonly MinervaSafetyService minervaSafetyService;
    private readonly CastMovementHoldService castMovementHoldService;
    private readonly Daedalus.Services.Debug.JobActionDumpService jobActionDumpService;
    private readonly BossModForecastService bossModForecastService;
    private readonly PositionalMovementService positionalMovementService;
    private readonly BmrAiConfigService bmrAiConfigService;
    private readonly SamuraiPositionalAnticipationProvider samuraiPositionalAnticipationProvider;
    private readonly NinjaPositionalAnticipationProvider ninjaPositionalAnticipationProvider;

    private readonly BurstWindowService burstWindowService;

    // Shift = burst now, Ctrl = conservative.
    private readonly ModifierKeyService modifierKeyService;

    private readonly TimelineService timelineService;

    private readonly PartyCoordinationService? partyCoordinationService;
    private readonly PartyCoordinationIpc? partyCoordinationIpc;
    private readonly Daedalus.Services.Network.LanCoordinator? lanCoordinator;
    private readonly Daedalus.Services.Network.CoordinationBus? coordinationBus;
    private readonly Daedalus.Services.Targeting.PartyTargetingCoordinator? partyTargetingCoordinator;
    private readonly LanPartyWindow? lanPartyWindow;

    private readonly PerformanceTracker performanceTracker;
    private readonly DpsMeterService dpsMeterService;
    private readonly BluLoadoutService bluLoadoutService;
    private readonly Daedalus.Services.Blu.DeathImmunityLedger deathImmunityLedger;

    private readonly FFlogsService? fflogsService;

    private readonly FightSummaryService? fightSummaryService;

    private readonly TrainingDataRegistry trainingDataRegistry;
    private readonly TrainingService trainingService;
    private readonly RealTimeCoachingService realTimeCoachingService;
    private readonly DecisionValidationService decisionValidationService;
    private readonly SpacedRepetitionService spacedRepetitionService;

    private readonly DaedalusLocalization localization;
    private readonly GameDataLocalizer gameDataLocalizer;

    private readonly WindowSystem windowSystem = new("Daedalus");
    private readonly ConfigWindow configWindow;
    private readonly MainWindow mainWindow;
    private readonly Daedalus.Windows.Dock.EdgeDockWindow edgeDockWindow;
    private readonly Daedalus.Windows.Dock.DockLayoutShare dockLayout;
    private readonly ControlWindow controlWindow;
    private readonly NavControlWindow navControlWindow;
    private readonly RaidWindow raidWindow;
    private readonly MissingWindow missingWindow;
    private readonly BluMimicryWindow bluMimicryWindow;
    private bool wasOnBlu;
    private readonly DebugWindow debugWindow;
    private readonly WelcomeWindow welcomeWindow;
    private readonly AnalyticsWindow analyticsWindow;
    private readonly TrainingWindow trainingWindow;
    private readonly ChangelogWindow changelogWindow;
    private readonly HintOverlay hintOverlay;
    private readonly OverlayWindow overlayWindow;
    private readonly ActionFeedWindow actionFeedWindow;
    private readonly DpsMeterWindow dpsMeterWindow;
    private readonly DrawCanvas drawCanvas;
    private readonly DrawingService drawingService;
    private readonly AoETracker aoeTracker;
    private readonly SmartAoEService smartAoEService;

    private readonly DaedalusIpc DaedalusIpc;
    private readonly LanRosterIpc lanRosterIpc;
    private readonly PluginRelayIpc pluginRelayIpc;
    private readonly Daedalus.Services.Party.PartyInviteAcceptService partyInviteAcceptService;
    private readonly Daedalus.Services.Party.LimitBreakService limitBreakService;
    private readonly Daedalus.Services.Party.LevelSyncService levelSyncService;
    private readonly RsrCompatIpc rsrCompatIpc;
    private readonly AutomationBusyBridge[] automationBridges;
    private readonly QuestionableIpc questionableIpc;
    private readonly Daedalus.Services.Farm.FarmModeService farmModeService;
    private readonly Daedalus.Services.Farm.GarlandDropSource garlandDropSource;
    private readonly FarmWindow farmWindow;
    private readonly OccultWindow occultWindow;
    private readonly UpdateCheckerService updateCheckerService;

    private readonly Daedalus.Services.Pull.PullIntentService pullIntentService;
    private readonly Daedalus.Services.Content.HighEndContentService highEndContentService;
    private readonly Daedalus.Services.Pull.CountdownService countdownService;
    private readonly Daedalus.Services.Content.DutyContentService dutyContentService;
    private readonly Daedalus.Services.Content.DutyConfigurationService dutyConfigurationService;
    private readonly Daedalus.Services.Consumables.DalamudInventoryProbe inventoryProbe;
    private readonly Daedalus.Services.Consumables.DalamudTinctureCooldownProbe tinctureCooldownProbe;
    private readonly Daedalus.Services.Occult.PhantomJobService phantomJobService;
    private readonly Daedalus.Services.Occult.ElementalWeaknessLog elementalWeaknessLog;
    private readonly Daedalus.Services.Occult.PotFateTracker potFateTracker;
    private readonly Daedalus.Services.Occult.PhantomBuffCycleService phantomBuffCycle;
    private readonly Daedalus.Services.Occult.ChestLedger chestLedger;
    private readonly Daedalus.Services.Occult.TreasuresightLog treasuresightLog;
    private readonly Daedalus.Services.Debug.DeathReleaseWatch deathReleaseWatch;
    private readonly Daedalus.Services.Consumables.ConsumableService consumableService;
    private readonly Daedalus.Services.Consumables.TinctureDispatcher tinctureDispatcher;
    private readonly Daedalus.Services.Consumables.PhoenixDownService phoenixDownService;
    private readonly Daedalus.Services.Interaction.MechanicInteractService mechanicInteractService;
    private readonly Daedalus.Services.Movement.DodgeSprintService dodgeSprintService;
    private readonly Daedalus.Services.Eureka.EurekaService eurekaService;
    private readonly Daedalus.Services.Pull.BossPullService bossPullService;
    private readonly Daedalus.Services.Consumables.EtherService etherService;
    private readonly Daedalus.Services.Consumables.DeepDungeonPotionService deepDungeonPotionService;

    private readonly ErrorMetricsService errorMetricsService;

    // Stored so Dispose can unsubscribe them.
    private readonly Action<uint, uint> onAbilityUsedHandler;
    private readonly Action<FightSession> onSessionCompletedHandler;
    public Plugin(
        IDalamudPluginInterface pluginInterface,
        IFramework framework,
        IObjectTable objectTable,
        IPartyList partyList,
        IPluginLog log,
        IClientState clientState,
        ICommandManager commandManager,
        IChatGui chatGui,
        IDataManager dataManager,
        ICondition condition,
        IGameConfig gameConfig,
        IGameInteropProvider gameInteropProvider,
        ITargetManager targetManager,
        IJobGauges jobGauges,
        ITextureProvider textureProvider,
        IGameGui gameGui,
        INotificationManager notificationManager,
        IKeyState keyState,
        IDtrBar dtrBar,
        IToastGui toastGui,
        Dalamud.Plugin.Services.IFateTable fateTable)
    {
        this.toastGui = toastGui;
        this.pluginInterface = pluginInterface;
        this.framework = framework;
        this.objectTable = objectTable;
        this.partyList = partyList;
        this.log = log;
        this.clientState = clientState;
        this.commandManager = commandManager;
        this.chatGui = chatGui;
        this.dataManager = dataManager;
        this.condition = condition;
        this.gameConfig = gameConfig;
        Rotation.Base.RotationServices.Condition = condition;
        this.jobGauges = jobGauges;
        this.targetManager = targetManager;

        this.configuration = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();

        // Version 2 -> 3: move Seraph off the old "on cooldown" default, which burns a 120s heal at
        // full HP. A later re-pick is kept.
        if (configuration.Version < 3)
        {
            if (configuration.Scholar.SeraphStrategy == Daedalus.Config.SeraphUsageStrategy.OnCooldown)
                configuration.Scholar.SeraphStrategy = Daedalus.Config.SeraphUsageStrategy.SaveForDamage;
            configuration.Version = 3;
            pluginInterface.SavePluginConfig(configuration);
        }

        // Version 3 -> 4: turn off SaveDamageForBurst, the old default. Phantom nukes outhit the
        // job's own skills, so holding them leaves damage unspent. A later re-enable is kept.
        if (configuration.Version < 4)
        {
            configuration.Occult.SaveDamageForBurst = false;
            configuration.Version = 4;
            pluginInterface.SavePluginConfig(configuration);
        }

        // Version 4 -> 5: no-op. The step it held moved to Mercury; the bump keeps later migrations in order.
        if (configuration.Version < 5)
        {
            configuration.Version = 5;
            pluginInterface.SavePluginConfig(configuration);
        }

        // Version 5 -> 6: Astrologian heals oGCD first. Only values still at the old defaults move.
        if (configuration.Version < 6)
        {
            configuration.Astrologian.MigrateToOgcdFirstHealDefaults();
            configuration.Version = 6;
            pluginInterface.SavePluginConfig(configuration);
        }

        // Version 6 -> 7: turn on AvoidSplashOnIdleEnemies, since saved configs hold the old false
        // default. A later opt-out is kept.
        if (configuration.Version < 7)
        {
            configuration.Targeting.AvoidSplashOnIdleEnemies = true;
            configuration.Version = 7;
            pluginInterface.SavePluginConfig(configuration);
        }

        // Must exist before any UI is built.
        this.localization = new DaedalusLocalization(clientState, configuration, log);
        this.gameDataLocalizer = new GameDataLocalizer(dataManager);

        HealingCalculator.LoadCalibration(configuration.Calibration);

        this.actionTracker = new ActionTracker(dataManager, configuration);
        this.combatEventService = new CombatEventService(gameInteropProvider, log, objectTable, configuration);
        this.damageIntakeService = new DamageIntakeService(combatEventService);
        this.dotTrackingService = new DoTTrackingService(combatEventService, damageIntakeService);
        this.healingIntakeService = new HealingIntakeService(combatEventService);
        this.damageTrendService = new DamageTrendService(damageIntakeService, healingIntakeService);
        this.cooldownPlanner = new CooldownPlanner(damageIntakeService, damageTrendService, configuration);
        this.gapCloserSafetyService = new GapCloserSafetyService(configuration, targetManager);

        // The content classifiers and runtime config overlay must exist before TargetingService, which
        // reads the overlaid config. Primed for the current zone in case the plugin loads inside a duty.
        this.highEndContentService = new Daedalus.Services.Content.HighEndContentService(dataManager);
        this.highEndContentService.OnTerritoryChanged((ushort)clientState.TerritoryType);
        this.dutyContentService = new Daedalus.Services.Content.DutyContentService(dataManager);
        this.dutyConfigurationService = new Daedalus.Services.Content.DutyConfigurationService(configuration, dutyContentService);
        this.dutyContentService.OnTerritoryChanged(
            (ushort)clientState.TerritoryType,
            highEndContentService.IsHighEndZone,
            partyList.Length);
        this.dutyConfigurationService.Refresh();

        this.timeToKillService = new TimeToKillService();
        this.targetingService = new TargetingService(objectTable, partyList, targetManager, dutyConfigurationService.RotationConfiguration, gapCloserSafetyService, timeToKillService);
        this.shieldTrackingService = new ShieldTrackingService(objectTable, partyList, log);

        this.hpPredictionService = new HpPredictionService(
            combatEventService,
            configuration,
            shieldTrackingService,
            damageTrendService);
        this.debugLogService = new Daedalus.Services.Debug.DebugLogService(
            configuration, pluginInterface.ConfigDirectory.FullName, log);
        combatEventService.AttachDebugLog(debugLogService);
        // Logs every client error toast beside the [Action] stream, to tell whose press caused it.
        toastGui.ErrorToast += OnErrorToast;
        this.actionService = new ActionService(actionTracker, objectTable: objectTable, dataManager: dataManager,
            debugLog: debugLogService);
        // Refusal-line snapshot: job, cast and the gauge that gates the dropped action, read at drop time.
        this.actionService.DebugStateProbe = () =>
        {
            var p = objectTable.LocalPlayer;
            if (p is null)
                return "no player";
            var s = $"job {p.ClassJob.RowId}, casting {(p.IsCasting ? "yes" : "no")}";
            if (p.ClassJob.RowId == Daedalus.Data.JobRegistry.Samurai)
            {
                var g = jobGauges.Get<Dalamud.Game.ClientState.JobGauge.Types.SAMGauge>();
                s += $", sen {(g.HasSetsu ? "S" : "-")}{(g.HasGetsu ? "G" : "-")}{(g.HasKa ? "K" : "-")}" +
                     $", meditation {g.MeditationStacks}, kenki {g.Kenki}";
            }

            return s;
        };
        this.playerStatsService = new PlayerStatsService(log, dataManager);

        this.healingSpellSelector = new HealingSpellSelector(
            actionService,
            playerStatsService,
            hpPredictionService,
            combatEventService,
            configuration,
            damageTrendService);

        this.spellStatusService = new SpellStatusService(actionService);

        this.debuffDetectionService = new DebuffDetectionService(dataManager);

        // Must precede TankCooldownService.
        this.timelineService = new TimelineService(log, combatEventService);
        this.onAbilityUsedHandler = (sourceId, actionId) => timelineService.OnAbilityUsed(sourceId, actionId);
        combatEventService.OnAbilityUsed += this.onAbilityUsedHandler;

        this.damageIntakeService.SetTimelineService(this.timelineService);

        this.enmityService = new EnmityService(objectTable, partyList);
        this.tankCooldownService = new TankCooldownService(configuration.Tank, this.timelineService);

        this.positionalService = new PositionalService();
        this.vNavService = new VNavService(pluginInterface, log, () => configuration.Nav.NavmeshPlugin);
        // One boss engine drives, chosen in Settings > General. Consumers see only the router, so none
        // can talk to the engine that is not in charge.
        var bossModEngine = new BossModSafetyService(pluginInterface, log);
        var minervaEngine = new MinervaSafetyService(pluginInterface, log);
        this.minervaSafetyService = minervaEngine;
        // Minerva knows which casts are gazes; the look-away latch and the pre-face retry read it through PlayerSafetyHelper.
        Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.ExternalLookAway = minervaEngine.MustNotTurnReader();
        // Mechanics that punish any action, known before their status is on the character.
        Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.ExternalStandStill = minervaEngine.MustNotActReader();
        this.bossModSafetyService = new BossHandlingRouter(
            bossModEngine, minervaEngine, () => configuration.BossHandling, () => configuration.MovementPolling);
        // Onslaught during a dodge dashes the character back into the AOE; the router says who is steering.
        this.gapCloserSafetyService.ExternalSteering = () => this.bossModSafetyService.IsBmrNavigating;
        // A dash must not start on ground that stops being safe before the dash ends.
        this.gapCloserSafetyService.SecondsSafeHere = () => this.bossModSafetyService.NextDamageInSeconds;
        // Nor land on ground about to go off. A gap closer ends on its target, so this is Phantom Kick's
        // leap check run over the whole dash.
        this.gapCloserSafetyService.LandingSafe = (from, to) =>
            Daedalus.Rotation.Common.Helpers.TargetedDashGuard.IsTargetedDashSafe(
                from, to, new System.Numerics.Vector2(to.X - from.X, to.Z - from.Z).Length(),
                this.vNavService, this.bossModSafetyService);
        // Never an invincible boss or the wrong floor's half; adds first when the module raises them.
        // Only Minerva publishes these lists; under BossMod they are empty.
        this.targetingService.ForbiddenTargets = () => this.bossModSafetyService.ForbiddenTargets;
        this.targetingService.PriorityTargets = () => this.bossModSafetyService.PriorityTargets;
        this.targetingService.FightModuleName = () => this.bossModSafetyService.FightModuleName;

        this.movementArbiter = new MovementArbiter(
            vNavService, bossModSafetyService, () => configuration.Nav.YieldToBmrMovement,
            debugLog: debugLogService);
        Rotation.Base.RotationServices.VNav = movementArbiter;
        Rotation.Base.RotationServices.MovementArbiter = movementArbiter;
        Rotation.Base.RotationServices.BossModSafety = bossModSafetyService;
        this.bossModForecastService = new BossModForecastService(pluginInterface, log);
        this.positionalMovementService = new PositionalMovementService(movementArbiter, bossModSafetyService);

        // BMR's AI preset gets the raw BossMod engine, and nothing while Minerva drives, so a BossMod
        // preset is never applied while Minerva does the dodging.
        this.bmrAiConfigService = new BmrAiConfigService(
            pluginInterface,
            new BossHandlingRouter(bossModEngine, InactiveSafetyService.Instance,
                () => configuration.BossHandling),
            log, debugLogService, dtrBar, commandManager);

        this.jobActionDumpService = new Daedalus.Services.Debug.JobActionDumpService(dataManager);
        this.castMovementHoldService = new CastMovementHoldService(
            pluginInterface, configuration, bossModSafetyService, objectTable, log,
            () => configuration.BossHandling, minervaEngine.RequestHold);
        this.samuraiPositionalAnticipationProvider = new SamuraiPositionalAnticipationProvider();
        this.ninjaPositionalAnticipationProvider = new NinjaPositionalAnticipationProvider();

        if (configuration.PartyCoordination.EnablePartyCoordination)
        {
            this.partyCoordinationService = new PartyCoordinationService(configuration.PartyCoordination, log);
            this.partyCoordinationIpc = new PartyCoordinationIpc(pluginInterface, partyCoordinationService, log);
        }

        // The shared pull T0, read from the countdown agent and mirrored on the LAN for fleet toons outside
        // the party. Built before the LAN block; the broadcast lambda resolves the bus at call time.
        this.countdownService = new Daedalus.Services.Pull.CountdownService(
            log,
            t0Ticks => this.coordinationBus?.BroadcastCountdownStart(
                new Daedalus.Services.Network.LanCountdownPayload { T0Ticks = t0Ticks }));

        // Opt-in cross-machine UDP. Same-machine toons keep Dalamud IPC; the CoordinationBus mirrors and
        // dedups between the two transports.
        if (configuration.PartyCoordination.LanCoordinatorEnabled)
        {
            var machineId = configuration.PartyCoordination.GetOrCreateMachineId();
            pluginInterface.SavePluginConfig(configuration); // persist a freshly-generated machine id
            this.lanCoordinator = new Daedalus.Services.Network.LanCoordinator(
                log, machineId, configuration.PartyCoordination.LanPort);
            this.coordinationBus = new Daedalus.Services.Network.CoordinationBus(
                log, lanCoordinator, partyCoordinationService, machineId);
            this.coordinationBus.HeartbeatProvider = BuildLanHeartbeat;
            // The tank's loose-mob pickup acts for roster toons and nobody else.
            this.targetingService.FleetToonResolver = this.coordinationBus.IsFleetToon;
            // BLU: the burst signal is the synced Moon Flute start; readiness rides the BurstReady channel.
            // Static-backed because rotations cannot see the bus.
            this.coordinationBus.OnBurstFire +=
                () => Daedalus.Services.Blu.BluCoordinationState.NotifyBurstFire(DateTime.UtcNow);
            Daedalus.Services.Blu.BluCoordinationState.SignalBurstReady =
                () => this.coordinationBus?.BroadcastBurstReady();

            // Fleet Final Sting: arm the static order; the pump refreshes this toon's slot and the
            // DamageModule fires at its stagger time.
            this.coordinationBus.OnExecuteSting += payload =>
                Daedalus.Services.Blu.BluFleetStingCommand.Arm(payload.TargetId, payload.Stingers, DateTime.UtcNow);

            // Adopt a remote T0 when no local countdown is visible.
            this.coordinationBus.OnCountdownStart += payload =>
                this.countdownService.OnRemoteCountdown(payload.T0Ticks);

            // Freeze/shatter pick: each box flags itself when it is the chosen toon; the flag rides its
            // heartbeat, so every box's election converges within about 2s.
            this.coordinationBus.OnBluPreferShatter += payload =>
                Daedalus.Services.Blu.BluFleetPreference.PreferFreezeShatter =
                    payload.SenderId.Length > 0 && payload.SenderId == this.coordinationBus?.LocalSenderId;

            // Fleet mimicry command from the LAN window: every BLU box applies it locally.
            this.coordinationBus.OnBluMimicry += payload =>
            {
                if (objectTable.LocalPlayer?.ClassJob.RowId != JobRegistry.BlueMage) return;
                if (payload.Remove)
                {
                    Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.SuppressAuto(15);
                    TryRemoveMimicryByTargetlessCast();
                }
                else
                {
                    Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.Request(
                        (Daedalus.Config.DPS.BluRole)payload.Role);
                }
            };
            this.lanCoordinator.Start(); // a bind failure logs and falls back to IPC-only (Status=Error)
            this.clientState.TerritoryChanged += OnLanTerritoryChanged;
            Windows.Config.Shared.PartyCoordinationSection.LanStatusSource = () =>
            {
                var status = lanCoordinator.Status.ToString();
                var detail = lanCoordinator.Status == Daedalus.Services.Network.LanStatus.Error
                    ? lanCoordinator.LastError
                    : $"{coordinationBus!.PeerToonCount} peer toon(s), {coordinationBus.PeerMachineCount} machine(s)";
                return (lanCoordinator.Status == Daedalus.Services.Network.LanStatus.Connected ? "Connected"
                        : lanCoordinator.Status == Daedalus.Services.Network.LanStatus.Error ? "Error"
                        : status, detail);
            };
        }

        // Built after partyCoordinationService so it can use IPC data. Cast events open the window as soon
        // as a party member casts a known raid buff, before the status scan sees it land.
        this.burstWindowService = new BurstWindowService(
            this.partyCoordinationService,
            this.combatEventService,
            partyList,
            objectTable);

        // Exposed statically on BurstHoldHelper so every pooling decision reads the override.
        this.modifierKeyService = new ModifierKeyService(keyState, configuration);
        BurstHoldHelper.ModifierKeys = this.modifierKeyService;

        this.performanceTracker = new PerformanceTracker(
            configuration.Analytics,
            actionTracker,
            combatEventService,
            objectTable,
            partyList,
            log,
            dataManager,
            partyCoordinationService,
            pluginInterface.ConfigDirectory.FullName);

        // BLU spell set and loadout apply. The game refuses SetBlueMageActions while Aetheric Mimicry is
        // up, so the apply reads the active mimicry statuses and cancels them first.
        this.bluLoadoutService = new BluLoadoutService(
            () => objectTable.LocalPlayer?.ClassJob.RowId ?? 0,
            () =>
            {
                var lp = objectTable.LocalPlayer;
                if (lp?.StatusList == null) return System.Array.Empty<uint>();
                var active = new System.Collections.Generic.List<uint>();
                foreach (var status in lp.StatusList)
                {
                    if (status.StatusId is Daedalus.Data.BLUActions.StatusIds.AethericMimicryTank
                        or Daedalus.Data.BLUActions.StatusIds.AethericMimicryDps
                        or Daedalus.Data.BLUActions.StatusIds.AethericMimicryHealer)
                        active.Add(status.StatusId);
                }
                return active;
            },
            log,
            TryRemoveMimicryByTargetlessCast);

        // Learned death-family susceptibility, read by the Missile chain gate and the BLU window.
        this.deathImmunityLedger = new Daedalus.Services.Blu.DeathImmunityLedger(
            pluginInterface.ConfigDirectory.FullName,
            objectTable,
            () =>
            {
                try
                {
                    var territory = dataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>()?
                        .GetRowOrDefault(clientState.TerritoryType);
                    return territory?.PlaceName.Value.Name.ToString() ?? "";
                }
                catch { return ""; }
            },
            log,
            () => (ushort)clientState.TerritoryType);

        // Hand-played Missiles feed the ledger too. The effect type decides: damage = Weak, full resist =
        // Immune evidence, a miss = no information (and it cancels the pending HP probe, which would read
        // the untouched HP as Immune).
        this.combatEventService.OnLocalActionOnTarget += (actionId, targetId, outcome) =>
        {
            if (actionId != Daedalus.Data.BLUActions.Missile.ActionId) return;
            var target = objectTable.SearchById(targetId);
            if (target is not Dalamud.Game.ClientState.Objects.Types.IBattleNpc npc || npc.MaxHp == 0) return;
            var observation = outcome switch
            {
                Daedalus.Services.LocalActionOutcome.DamageDealt => Daedalus.Services.Blu.ProbeObservation.Hit,
                Daedalus.Services.LocalActionOutcome.Missed => Daedalus.Services.Blu.ProbeObservation.Missed,
                Daedalus.Services.LocalActionOutcome.NoEffect => Daedalus.Services.Blu.ProbeObservation.NoEffect,
                _ => (Daedalus.Services.Blu.ProbeObservation?)null,
            };
            if (observation == null)
            {
                // Unknown packet shape: fall back to the 3s HP probe, which dedups against the dispatch path's own.
                this.deathImmunityLedger?.NotifyProbeCast(
                    npc.GameObjectId, npc.NameId, npc.Name?.TextValue ?? "", npc.MaxHp, npc.CurrentHp);
                return;
            }
            this.deathImmunityLedger?.NotifyProbeObservation(
                npc.GameObjectId, npc.NameId, npc.Name?.TextValue ?? "", npc.MaxHp, observation.Value);
        };

        // With LAN on, the bus adds cross-toon self-reporting.
        this.dpsMeterService = new DpsMeterService(
            combatEventService, objectTable, configuration.Parser,
            partyList, () => (ushort)clientState.TerritoryType);
        if (this.coordinationBus != null)
            this.dpsMeterService.AttachCoordinationBus(this.coordinationBus);

        // Party-wide target mode (Focus / Split / Kill Adds). The overlay is rebuilt whenever the mode changes.
        if (this.coordinationBus != null)
        {
            this.partyTargetingCoordinator = new Daedalus.Services.Targeting.PartyTargetingCoordinator(
                this.coordinationBus, objectTable, targetManager, this.dpsMeterService);
            this.dutyConfigurationService.PartyModeOverlayProvider =
                this.partyTargetingCoordinator.BuildTargetingOverlay;
            this.coordinationBus.OnTargetModeChanged += () => this.dutyConfigurationService.Refresh();
            // Also on eligibility flips (job change mid-mode, login).
            this.partyTargetingCoordinator.OnEnforcementStateChanged += () => this.dutyConfigurationService.Refresh();
        }

        this.fflogsService = new FFlogsService(configuration.FFLogs, log);

        this.fightSummaryService = new FightSummaryService(
            performanceTracker, actionTracker, burstWindowService, fflogsService, configuration);

        this.trainingDataRegistry = new TrainingDataRegistry(log);
        this.trainingService = new TrainingService(configuration.Training, objectTable, trainingDataRegistry, log);

        this.realTimeCoachingService = new RealTimeCoachingService(
            configuration.Training,
            trainingService,
            log);

        this.decisionValidationService = new DecisionValidationService(
            configuration.Training,
            log);

        this.spacedRepetitionService = new SpacedRepetitionService(
            configuration.Training,
            trainingService,
            log);

        this.trainingService.SetSpacedRepetitionService(this.spacedRepetitionService);

        this.onSessionCompletedHandler = session => this.trainingService.UpdateRecommendations(session);
        this.performanceTracker.OnSessionCompleted += this.onSessionCompletedHandler;

        this.errorMetricsService = new ErrorMetricsService();

        // Driven each frame by Update from IsCasting, QueuedActionId and InCombat.
        this.pullIntentService = new Daedalus.Services.Pull.PullIntentService();

        this.inventoryProbe = new Daedalus.Services.Consumables.DalamudInventoryProbe(errorMetricsService);
        this.tinctureCooldownProbe = new Daedalus.Services.Consumables.DalamudTinctureCooldownProbe(errorMetricsService);

        this.phantomJobService = new Daedalus.Services.Occult.PhantomJobService(
            clientState, objectTable, dataManager, inventoryProbe, gameGui, log);

        this.potFateTracker = new Daedalus.Services.Occult.PotFateTracker(fateTable, clientState, gameGui, dataManager,
            configuration.Occult, SaveConfiguration);
        this.chestLedger = new Daedalus.Services.Occult.ChestLedger(
            configuration.Occult, objectTable, clientState, dataManager, SaveConfiguration,
            pluginInterface.ConfigDirectory.FullName);
        this.treasuresightLog = new Daedalus.Services.Occult.TreasuresightLog(chatGui, clientState, log);
        this.deathReleaseWatch = new Daedalus.Services.Debug.DeathReleaseWatch(objectTable, debugLogService);
        Daedalus.Rotation.Base.RotationServices.DebugLog = debugLogService;
        // Learns Occult enemies' elemental weaknesses (statuses 5322-5325, revealed by Occult Libra) and
        // persists them; the ice list feeds Deep Freeze value.
        this.elementalWeaknessLog = new Daedalus.Services.Occult.ElementalWeaknessLog(
            objectTable, clientState, log, pluginInterface.ConfigDirectory.FullName, debugLogService, fateTable);

        // Not Debug-only: the shipped auto-capture rule reads it. Only GaugeScanWatcher is Debug-only.
        this.beastCaptureLedger = new Daedalus.Services.Beastmaster.BeastCaptureLedger(
            pluginInterface.ConfigDirectory.FullName, log);
#if DEBUG
        this.gaugeScanWatcher = new Daedalus.Services.Beastmaster.GaugeScanWatcher(
            chatGui, objectTable, clientState, dataManager, this.actionService, this.beastCaptureLedger,
            () => configuration.Beastmaster.EnableScanLogging, log);
#endif

        // Phantom duty actions, run before and after every job's modules via BaseRotation. Inert outside
        // Occult Crescent.
        var phantomLayer = new Daedalus.Rotation.Phantom.PhantomActionLayer(
            actionService, jobGauges, configuration, phantomJobService, timelineService, errorMetricsService, log,
            burstWindowService);
        phantomLayer.DebugLog = debugLogService;
        phantomLayer.TimeToKill = timeToKillService;
        Rotation.Base.RotationServices.TimeToKill = timeToKillService;
        // A healer mid-Comet cannot answer a Deep Freeze top-off call, so the layer cancels the cast.
        phantomLayer.CancelCast = CancelCurrentCast;
        // A debuff the enemy resisted or is immune to is not recast at it.
        combatEventService.OnLocalActionOnTarget += phantomLayer.NotifyLocalActionOutcome;
        phantomLayer.PartyCoordination = partyCoordinationService;
        // Oracle's Recuperation cleanses what Esuna would, so it asks the same detection.
        phantomLayer.CleansableDebuffSeconds = chara =>
        {
            var (_, priority, remaining) = debuffDetectionService.FindHighestPriorityDebuff(chara);
            return priority == Services.Debuff.DebuffPriority.None ? null : remaining;
        };
        // Pass the name too: one creature can have several NameIds (Crescent Void Viper 13896/13907,
        // Animated Doll 13893/13894), and KnownWeakness falls back on the name.
        phantomLayer.TargetWeakness = (nameId, name) => elementalWeaknessLog.KnownWeakness(nameId, name);
        // Only Safe counts: Imminent means something lands inside the window, Unsafe that we are already
        // in it. With BMR absent it reports Safe, and the hold watcher still releases if that changes.
        phantomLayer.CastSafety = (position, window) =>
            bossModSafetyService.QueryPositionSafety(position, window)
                == Daedalus.Services.Positional.Navigation.PositionSafety.Safe;

        // The same check for every ordinary hard cast. BossMod answers from its forbidden zones, Minerva
        // from MaxCastTime.
        Daedalus.Rotation.Common.Helpers.MechanicCastGate.CastSpotSafety = (position, window) =>
            bossModSafetyService.QueryPositionSafety(position, window)
                == Daedalus.Services.Positional.Navigation.PositionSafety.Safe;
        // Phantom Kick is a leap: the navmesh checks for floor where it lands, the boss engine checks the path.
        phantomLayer.DashSafety = (from, to) =>
            Daedalus.Rotation.Common.Helpers.TargetedDashGuard.IsTargetedDashSafe(
                from, to,
                Daedalus.Rotation.Common.Helpers.TargetedDashGuard.PhantomKickDashYalms,
                vNavService, bossModSafetyService);
        // Necromancer Deep Freeze Dooms its caster until a heal to full, so it fires only with a live
        // party healer or a live, non-stale LAN fleet healer.
        phantomLayer.HealerAvailable = () =>
        {
            foreach (var member in partyList)
            {
                if (member.GameObject is Dalamud.Game.ClientState.Objects.Types.IBattleChara m
                    && !m.IsDead
                    && m.GameObjectId != objectTable.LocalPlayer?.GameObjectId
                    && Data.JobRegistry.IsHealer(member.ClassJob.RowId))
                    return true;
            }

            if (coordinationBus != null)
            {
                var now = DateTime.UtcNow;
                foreach (var peer in coordinationBus.Roster)
                {
                    if (!peer.IsStale(now) && peer.HpPercent > 0f && Data.JobRegistry.IsHealer(peer.JobId))
                        return true;
                }
            }

            return false;
        };
        Daedalus.Rotation.Base.RotationServices.PhantomLayer = phantomLayer;

        // Announced over LAN so healers on other boxes prioritise the Doomed toon even when they cannot
        // read its status list.
        Daedalus.Services.Occult.DoomTopOffWatch.OnLocalRequest = (name, reason) =>
        {
            chatGui.Print($"Daedalus: {reason} on {name}, healers topping to full.");
            coordinationBus?.PublishPluginRelay(DoomTopOffChannel, System.Text.Json.JsonSerializer.Serialize(name));
        };
        if (coordinationBus != null)
        {
            coordinationBus.OnPluginRelay += (_, channel, json) =>
            {
                if (!string.Equals(channel, DoomTopOffChannel, StringComparison.Ordinal))
                    return;
                try
                {
                    var name = System.Text.Json.JsonSerializer.Deserialize<string>(json);
                    if (!string.IsNullOrWhiteSpace(name))
                        Daedalus.Services.Occult.DoomTopOffWatch.Record(name!);
                }
                catch (Exception ex)
                {
                    log.Warning(ex, "[Doom] malformed top-off relay payload");
                }
            };
        }

        // Variant dungeon duty actions: Cure pre-empt, Spirit Dart upkeep, Eagle Eye, Rampart, coordinated Raise.
        Daedalus.Rotation.Base.RotationServices.VariantLayer = new Daedalus.Rotation.Phantom.VariantActionLayer(
            actionService, jobGauges, configuration, phantomJobService, timelineService, errorMetricsService, log,
            partyCoordinationService, timeToKillService);

        // Role-play quest battles: Minerva names the played character's kit (Minerva.Hints.RoleplayActions) and
        // this presses it, standing the job rotation down. Minerva only.
        Daedalus.Rotation.Base.RotationServices.RoleplayLayer = new Daedalus.Rotation.Roleplay.RoleplayActionLayer(
            actionService, jobGauges, configuration, phantomJobService, timelineService, errorMetricsService, log,
            () => configuration.Nav.PlayRoleplayKits && configuration.BossHandling == Daedalus.Config.BossHandling.Minerva,
            () => this.minervaSafetyService.RoleplayActions);

        // Deep-dungeon transformations: a pomander's form has one action and the job's are refused; this presses it.
        Daedalus.Rotation.Base.RotationServices.TransformLayer = new Daedalus.Rotation.Transform.TransformActionLayer(
            actionService, jobGauges, configuration, timelineService, errorMetricsService, log);

        // Bozja Lost Actions, the set from RSR's Bozja rotation. Lost Seraph Strike leaps onto its target, so it
        // gets the gap closers' landing check.
        var bozjaLayer = new Daedalus.Rotation.Phantom.BozjaActionLayer(
            actionService, jobGauges, configuration, phantomJobService, timelineService, errorMetricsService, log,
            partyCoordinationService);
        bozjaLayer.DashSafety = (from, to) =>
            Daedalus.Rotation.Common.Helpers.TargetedDashGuard.IsTargetedDashSafe(
                from, to, new System.Numerics.Vector2(to.X - from.X, to.Z - from.Z).Length(),
                vNavService, bossModSafetyService);
        Daedalus.Rotation.Base.RotationServices.BozjaLayer = bozjaLayer;

        // Eureka Logos Actions: the same layer over the Logos list, with its own settings.
        Daedalus.Rotation.Base.RotationServices.LogosLayer = new Daedalus.Rotation.Phantom.BozjaActionLayer(
            actionService, jobGauges, configuration, phantomJobService, timelineService, errorMetricsService, log,
            partyCoordinationService, Daedalus.Data.LogosActionData.All, () => configuration.Eureka.Logos, "Eureka");

        // Eureka: the Magia Board (the game's /magiaauto) and elemental levels.
        this.eurekaService = new Daedalus.Services.Eureka.EurekaService(configuration, clientState, condition, objectTable, log, chatGui);

        // The per-fight inventory-empty warning goes to chat.
        this.consumableService = new Daedalus.Services.Consumables.ConsumableService(
            configuration.Consumables,
            pullIntentService,
            highEndContentService,
            inventoryProbe,
            tinctureCooldownProbe,
            chatGui);

        // Shared by the pre-pull TinctureCandidate (PrePullModule) and the in-combat re-pot (BaseRotation).
        this.tinctureDispatcher = new Daedalus.Services.Consumables.TinctureDispatcher(
            consumableService,
            burstWindowService,
            actionService,
            objectTable);

        // All healers dead: a non-tank toon hardcasts Phoenix Down (item 4570) on the nearest dead healer.
        // Off by default; the bus adds the one-caster-per-corpse claim.
        this.phoenixDownService = new Daedalus.Services.Consumables.PhoenixDownService(
            actionService,
            inventoryProbe,
            configuration,
            log);
        this.phoenixDownService.IsDesignatedOffTank = () =>
            partyCoordinationService?.LocalTankSwapRole == Daedalus.Services.Party.TankSwapRole.DesignatedOffTank;
        // A corpse out of the 15y range is walked to by Minerva when it is the engine: the request replaces its
        // uptime goal while it lasts, and danger still moves the toon.
        this.phoenixDownService.RequestApproach = (point, range, seconds) =>
            configuration.BossHandling == Daedalus.Config.BossHandling.Minerva
            && this.minervaSafetyService.RequestStandNear(point, range, seconds);
        if (this.coordinationBus != null)
        {
            this.phoenixDownService.Bus = this.coordinationBus;
            this.coordinationBus.OnPhoenixDown += this.phoenixDownService.OnForeignClaim;
        }

        // The object a fight needs clicked (an Empty Vessel, a fruit, a lever), as Minerva's module names it. Minerva
        // walks the toon there where the fight needs it and presses nothing; the click is ours.
        this.mechanicInteractService = new Daedalus.Services.Interaction.MechanicInteractService(
            objectTable,
            () => configuration.Nav.InteractForMechanics && configuration.BossHandling == Daedalus.Config.BossHandling.Minerva,
            () => this.minervaSafetyService.InteractTargetId,
            log)
        {
            RequestHold = seconds => this.minervaSafetyService.RequestHold(seconds),
        };

        // Sprint out of what walking cannot clear in time, as Minerva's dodge asks; the button is ours.
        this.dodgeSprintService = new Daedalus.Services.Movement.DodgeSprintService(
            () => configuration.Nav.SprintForDodges && configuration.BossHandling == Daedalus.Config.BossHandling.Minerva,
            () => this.minervaSafetyService.WantSprint,
            () => condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted],
            log);

        // The boss nobody else will pull (only Trust or Duty Support NPCs in the party), as Minerva names it: targeted
        // here, opened on by the rotation (BaseRotation, the boss-pull engage).
        this.bossPullService = new Daedalus.Services.Pull.BossPullService(
            objectTable,
            targetManager,
            () => configuration.Nav.PullWhenNobodyElseWill && configuration.BossHandling == Daedalus.Config.BossHandling.Minerva,
            () => this.minervaSafetyService.PullTargetId,
            () => condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.Mounted],
            log);

        // Strongest ether grade in the bag first, stepping down as stock runs out. Off by default
        // (Consumables ▸ EnableEthers) since it spends real items.
        this.etherService = new Daedalus.Services.Consumables.EtherService(
            actionService,
            inventoryProbe,
            configuration,
            chatGui,
            log);

        // The deep dungeon's own regen potion on low HP (Consumables ▸ EnableDeepDungeonPotions, default off).
        this.deepDungeonPotionService = new Daedalus.Services.Consumables.DeepDungeonPotionService(
            actionService,
            inventoryProbe,
            configuration,
            log);

        // Must exist before the service container.
        this.aoeTracker = new AoETracker();
        this.smartAoEService = new SmartAoEService(targetingService, dataManager, aoeTracker, log);
        this.smartAoEService.SubscribeToCombatEvents(combatEventService);

        this.serviceContainer = CreateServiceContainer();

        this.rotationManager = new RotationManager();
        this.rotationFactory = new RotationFactory(serviceContainer, log);
        var rotationCount = rotationFactory.DiscoverAndRegisterFactories(rotationManager);
        log.Information("Registered {Count} rotation modules via auto-discovery", rotationCount);

        this.debugService = new DebugService(
            actionTracker,
            actionService,
            combatEventService,
            hpPredictionService,
            playerStatsService,
            healingSpellSelector,
            spellStatusService,
            rotationManager,
            targetingService,
            objectTable,
            dataManager,
            configuration,
            movementArbiter,
            debugLogService,
            movementArbiter);

        this.drawingService = new DrawingService(pluginInterface, configuration.DrawHelper, gameGui, log);
        this.drawCanvas = new DrawCanvas(drawingService, configuration, objectTable, clientState, targetManager, gameGui, positionalService, rotationManager, partyList, dataManager);
        this.updateCheckerService = new UpdateCheckerService(PluginVersion, notificationManager, log);
        this.configWindow = new ConfigWindow(configuration, SaveConfiguration, updateCheckerService, textureProvider, dutyContentService,
            new Daedalus.Services.Plugins.PluginStatusService(pluginInterface), phantomJobService);
        this.controlWindow = new ControlWindow(configuration, SaveConfiguration, rotationManager, textureProvider);
        this.navControlWindow = new NavControlWindow(configuration, SaveConfiguration, bmrAiConfigService, movementArbiter, castMovementHoldService);
        this.raidWindow = new RaidWindow(configuration, SaveConfiguration, dutyContentService, deathImmunityLedger);
        this.missingWindow = new MissingWindow(debugService, bluLoadoutService);
        this.bluMimicryWindow = new BluMimicryWindow(
            objectTable, partyList, TryRemoveMimicryByTargetlessCast, configuration, SaveConfiguration);
        Windows.Config.DPS.BlueMageSection.PartySizeSource = () => partyList.Length; // Solo-role lock

        // Fleet FATE sync: every box in the group runs the game's own /levelsync on.
        this.levelSyncService = new Daedalus.Services.Party.LevelSyncService(
            Daedalus.Services.GameTextCommand.Send, line => log.Info(line));

        // Fleet limit-break call: every box hears it, only the toon whose role matches acts.
        this.limitBreakService = new Daedalus.Services.Party.LimitBreakService(objectTable, log);
        if (coordinationBus != null)
        {
            coordinationBus.OnLevelSync += () => this.levelSyncService.Request();
            coordinationBus.OnLimitBreak += role => this.limitBreakService.Call(role);
            coordinationBus.OnLimitBreakFired += (role, who) => this.limitBreakService.NoteRemoteFire(role, who);
            coordinationBus.OnLimitBreakFailed += (role, who, why) =>
                this.limitBreakService.NoteRemoteFailure(role, who, why);

            // The acting toon reports success and failure, so the operator's window can tell a call that
            // never arrived from a cast that was refused.
            this.limitBreakService.OnFired = role => coordinationBus.BroadcastLimitBreakFired(
                role, objectTable.LocalPlayer?.Name.TextValue ?? "");
            this.limitBreakService.OnFailed = (role, why) => coordinationBus.BroadcastLimitBreakFailed(
                role, objectTable.LocalPlayer?.Name.TextValue ?? "", why);
        }

        if (coordinationBus != null && lanCoordinator != null)
            this.lanPartyWindow = new LanPartyWindow(coordinationBus, lanCoordinator, configuration, SaveConfiguration, objectTable, targetManager, limitBreakService);
            LanPartyWindow.TerritorySource = () => (ushort)clientState.TerritoryType;
        this.mainWindow = new MainWindow(configuration, SaveConfiguration, OpenConfigUI, OpenDebugUI, OpenAnalyticsUI, OpenTrainingUI, OpenChangelogUI, OpenOverlayUI, OpenControlUI, OpenNavControlUI, OpenRaidUI, OpenMissingUI, PluginVersion, rotationManager, textureProvider,
            actionTracker: actionTracker, dutyContent: dutyContentService);
        this.mainWindow.LanConnected = () => this.lanCoordinator?.Status == Daedalus.Services.Network.LanStatus.Connected;
        if (lanPartyWindow != null)
            this.mainWindow.OpenLanParty = () => lanPartyWindow.Toggle();
        var smartAoETab = new SmartAoETab(aoeTracker, drawCanvas, objectTable);
        this.debugWindow = new DebugWindow(debugService, configuration, timelineService, smartAoETab, debugLogService, phantomJobService, elementalWeaknessLog, chestLedger, objectTable,
            this.beastCaptureLedger,
#if DEBUG
            this.gaugeScanWatcher,
#else
            null,
#endif
            this.phoenixDownService,
            partyList,
            this.partyCoordinationService);
        this.welcomeWindow = new WelcomeWindow(configuration, SaveConfiguration, OpenConfigUI);
        this.analyticsWindow = new AnalyticsWindow(performanceTracker, configuration, SaveConfiguration, fflogsService, fightSummaryService);
        this.trainingWindow = new TrainingWindow(trainingService, configuration, decisionValidationService, spacedRepetitionService);
        this.changelogWindow = new ChangelogWindow();
        this.hintOverlay = new HintOverlay(realTimeCoachingService, configuration.Training);
        this.overlayWindow = new OverlayWindow(configuration, SaveConfiguration, rotationManager, partyList, this.timelineService, dutyContentService, bossModForecastService);
        this.actionFeedWindow = new ActionFeedWindow(configuration, SaveConfiguration, actionService, textureProvider);
        this.dpsMeterWindow = new DpsMeterWindow(configuration, SaveConfiguration, dpsMeterService);
        this.mainWindow.OpenParser = () => this.dpsMeterWindow.Toggle();
        this.mainWindow.ParserActive = () => this.dpsMeterService.Current != null;

        // Farm mode: kill profile mobs at spots until X items are in the bag.
        var farmMountHelper = new Daedalus.Services.Farm.FarmMountHelper(condition, dataManager, clientState, log);
        this.farmModeService = new Daedalus.Services.Farm.FarmModeService(
            configuration, objectTable, targetManager, targetingService, movementArbiter,
            inventoryProbe, clientState, farmMountHelper, log);
        this.farmModeService.Notify += message => chatGui.Print(message);
        this.garlandDropSource = new Daedalus.Services.Farm.GarlandDropSource(dataManager, log);
        this.farmWindow = new FarmWindow(
            farmModeService, garlandDropSource, dataManager, targetManager, clientState, objectTable,
            configuration, SaveConfiguration, farmMountHelper);
        this.mainWindow.OpenFarm = () => this.farmWindow.Toggle();
        this.mainWindow.FarmActive = () => this.farmModeService.IsRunning;
        this.mainWindow.OpenOccult = () => this.occultWindow?.Toggle(); // built further down
        this.mainWindow.InOccultZone = () =>
            Daedalus.Data.PhantomJobData.OccultTerritoryIds.Contains((ushort)this.clientState.TerritoryType);

        // A striking dummy never dies: the game's own "Reset Striking Dummy Enmity" is how a practice fight ends.
        this.strikingDummyReset = new Daedalus.Services.Combat.StrikingDummyReset(objectTable, targetManager, m => log.Info(m));
        this.mainWindow.DummyTargeted = () => this.strikingDummyReset.ShouldShowButton(condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat]);
        this.mainWindow.DummyResetHolding = () => this.strikingDummyReset.Holding;
        this.mainWindow.ResetDummy = () => ResetStrikingDummies();

        this.DaedalusIpc = new DaedalusIpc(
            pluginInterface,
            configuration,
            SaveConfiguration,
            log,
            PluginVersion,
            () => rotationManager);

        // Read-only LAN roster IPC for companion plugins (Charon). Always registered: it returns "[]" while
        // LAN is off, so consumers can tell no roster from Daedalus absent.
        this.lanRosterIpc = new LanRosterIpc(pluginInterface, () => coordinationBus, log);
        this.pluginRelayIpc = new PluginRelayIpc(pluginInterface, () => coordinationBus, log);
        this.pluginRelayIpc.WireBusEvents(); // no-op when the LAN coordinator is disabled (bus null)

        // Receive half of one-click grouping: auto-accept invites from rostered toons (opt-in).
        this.partyInviteAcceptService = new Daedalus.Services.Party.PartyInviteAcceptService(gameGui, log);

        // Tank-swap triggers: detrimental, stackable Status rows whose description says damage taken is
        // increased (the sheet has no modifier data). Per-content overrides go through RegisterContentOverride.
        Daedalus.Rotation.Common.Helpers.TankSwapDebuffWatch.Initialize(
            dataManager, () => (ushort)clientState.TerritoryType, log);

        // The LAN window's designated off-tank name, so FindTankInParty can prefer the main tank pre-pull
        // (Kardia and other anchors). SenderId is "Name@World".
        Daedalus.Rotation.Common.Helpers.TrustPartyRoleHelper.DesignatedOffTankNameSource = () =>
        {
            var senderId = coordinationBus?.OffTankSenderId;
            if (string.IsNullOrEmpty(senderId))
                return null;

            var at = senderId.IndexOf('@');
            return at > 0 ? senderId[..at] : senderId;
        };

        // RSR-compat gates let Questionable's kill-quest module (set to "Rotation Solver Reborn") start and
        // stop Daedalus. Questionable targets the mobs itself.
        this.rsrCompatIpc = new RsrCompatIpc(pluginInterface, configuration, log);
        this.rsrCompatIpc.OverrideChanged += enabled =>
            chatGui.Print($"Daedalus rotation {(enabled ? "started" : "stopped")} by quest plugin.");
        Daedalus.Rotation.Base.RotationServices.RsrCompat = rsrCompatIpc;

        // These plugins pick their rotation plugin by internal name, so the RSR-compat gates cannot hook
        // them; Daedalus fights while their busy IPC reports a task. Each owns movement and targeting.
        this.automationBridges =
        [
            new AutomationBusyBridge(pluginInterface, configuration, log, "Henchman", "Henchman.IsBusy", busyGateValue: true),
            new AutomationBusyBridge(pluginInterface, configuration, log, "AutoDuty", "AutoDuty.IsStopped", busyGateValue: false),
            new AutomationBusyBridge(pluginInterface, configuration, log, "Theseus", "Theseus.IsBusy", busyGateValue: true),
            new AutomationBusyBridge(pluginInterface, configuration, log, "Odysseus", "Odysseus.IsBusy", busyGateValue: true),
            new AutomationBusyBridge(pluginInterface, configuration, log, "Parcae", "Parcae.IsBusy", busyGateValue: true),
            new AutomationBusyBridge(pluginInterface, configuration, log, "Demeter", "Demeter.IsBusy", busyGateValue: true),
            new AutomationBusyBridge(pluginInterface, configuration, log, "Orion", "Orion.IsBusy", busyGateValue: true),
        ];
        foreach (var bridge in this.automationBridges)
        {
            var name = bridge.PluginName;
            bridge.OverrideChanged += enabled =>
                chatGui.Print(enabled
                    ? configuration.AutomationSuppressedByDisable
                        ? $"Daedalus is disabled — ignoring combat request from {name}. Click Enable to let automation fight."
                        : $"Daedalus rotation started — {name} is running."
                    : $"Daedalus rotation stopped — {name} finished.");
        }

        // Without a combat module configured Questionable never targets kill mobs, so this reads its step
        // IPC and targets the nearest attackable enemy during a Combat step. Coexists with the RSR-compat path.
        this.questionableIpc = new QuestionableIpc(
            pluginInterface, configuration, log, targetManager, targetingService, objectTable);
        this.questionableIpc.OverrideChanged += enabled =>
            chatGui.Print(enabled
                ? configuration.AutomationSuppressedByDisable
                    ? "Daedalus is disabled — ignoring Questionable combat request. Click Enable to let automation fight."
                    : string.IsNullOrEmpty(this.questionableIpc.CurrentQuestId)
                        ? "Daedalus rotation started — Questionable combat (objective mobs / cleanup)."
                        : $"Daedalus rotation started — Questionable kill step (quest {this.questionableIpc.CurrentQuestId})."
                : "Daedalus rotation stopped — Questionable combat done.");

        if (fightSummaryService != null)
        {
            var fightSummaryWindow = new FightSummaryWindow(
                fightSummaryService, framework, configuration,
                () => { analyticsWindow.IsOpen = true; });
            windowSystem.AddWindow(fightSummaryWindow);
        }

        windowSystem.AddWindow(configWindow);
        windowSystem.AddWindow(mainWindow);

        // Each dock tab draws its window's own body. The layout is shared with Charon's tabs; on the same
        // spot Daedalus (order 10) goes before Charon (20).
        if (configuration.MigrateEdgeDock())
            pluginInterface.SavePluginConfig(configuration);

        this.dockLayout = new Daedalus.Windows.Dock.DockLayoutShare(pluginInterface, "Daedalus", order: 10);
        var eurekaDockSection = new Daedalus.Windows.Config.Shared.EurekaSection(configuration, SaveConfiguration, phantomJobService);
        this.edgeDockWindow = new Daedalus.Windows.Dock.EdgeDockWindow(
        [
            // Fixed width because the main body sizes its buttons off the space left.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("main", "Daedalus", () => true, () => mainWindow.Draw(), 288f),
            // The Occult HUD sizes itself to its content, so no fixed width.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("occult", "Occult",
                () => configuration.EdgeDockOccultTab
                      && Daedalus.Data.PhantomJobData.OccultTerritoryIds.Contains((ushort)clientState.TerritoryType),
                () => occultWindow?.Draw()), // built further down; the tab only draws after that
            // Crucible run controls: on a board, with its screens open, at Lauda in the Central Shroud, or while a
            // loop has runs left. Sizes to its content.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("crucible", "Crucible",
                () => configuration.EdgeDockCrucibleTab
                      && (Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard
                          || Daedalus.Services.Beastmaster.CrucibleHornSetter.BoardScreensOpen()
                          || clientState.TerritoryType == Daedalus.Data.CrucibleLoopRules.LaudaTerritoryId
                          || configuration.Beastmaster.CrucibleLoopRuns > 0),
                () => crucibleTeamWindow?.DrawControls()), // built further down; the tab only draws after that
            // Sizes to its content.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("eureka", "Eureka",
                () => configuration.EdgeDockEurekaTab && eurekaService.InEureka,
                () => eurekaDockSection.DrawDock()),
            // Fixed width: the Party Coordination body right-aligns its controls off the window's width.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("party", "Party",
                () => configuration.EdgeDockPartyTab && lanPartyWindow != null
                      && configuration.PartyCoordination.LanCoordinatorEnabled,
                () => lanPartyWindow?.Draw(), 680f), // narrower cuts off the off-tank picker, burst column and footer
            // Fixed width (the Parser window's own default): its bars fill whatever width they are given.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("parser", "Parser",
                () => configuration.EdgeDockParserTab,
                () => dpsMeterWindow.Draw(), 360f),
            // Fixed width with wrapping: the option descriptions are single long lines.
            new Daedalus.Windows.Dock.EdgeDockWindow.Tab("control", "Control",
                () => configuration.EdgeDockControlTab,
                () =>
                {
                    Dalamud.Bindings.ImGui.ImGui.PushTextWrapPos(0f);
                    controlWindow.Draw();
                    Dalamud.Bindings.ImGui.ImGui.PopTextWrapPos();
                }, 380f),
        ],
        id => id switch
        {
            "occult" => (configuration.EdgeDockOccultEdge, configuration.EdgeDockOccultAlong),
            "party" => (configuration.EdgeDockPartyEdge, configuration.EdgeDockPartyAlong),
            "crucible" => (configuration.EdgeDockCrucibleEdge, configuration.EdgeDockCrucibleAlong),
            "eureka" => (configuration.EdgeDockEurekaEdge, configuration.EdgeDockEurekaAlong),
            "parser" => (configuration.EdgeDockParserEdge, configuration.EdgeDockParserAlong),
            "control" => (configuration.EdgeDockControlEdge, configuration.EdgeDockControlAlong),
            _ => (configuration.EdgeDockMainEdge, configuration.EdgeDockMainAlong),
        },
        (id, edge, along) =>
        {
            switch (id)
            {
                case "occult": (configuration.EdgeDockOccultEdge, configuration.EdgeDockOccultAlong) = (edge, along); break;
                case "party": (configuration.EdgeDockPartyEdge, configuration.EdgeDockPartyAlong) = (edge, along); break;
                case "crucible": (configuration.EdgeDockCrucibleEdge, configuration.EdgeDockCrucibleAlong) = (edge, along); break;
                case "eureka": (configuration.EdgeDockEurekaEdge, configuration.EdgeDockEurekaAlong) = (edge, along); break;
                case "parser": (configuration.EdgeDockParserEdge, configuration.EdgeDockParserAlong) = (edge, along); break;
                case "control": (configuration.EdgeDockControlEdge, configuration.EdgeDockControlAlong) = (edge, along); break;
                default: (configuration.EdgeDockMainEdge, configuration.EdgeDockMainAlong) = (edge, along); break;
            }

            SaveConfiguration();
        },
        dockLayout);
        windowSystem.AddWindow(edgeDockWindow);
        windowSystem.AddWindow(controlWindow);
        windowSystem.AddWindow(navControlWindow);
        windowSystem.AddWindow(raidWindow);
        windowSystem.AddWindow(missingWindow);
        windowSystem.AddWindow(bluMimicryWindow);
        if (lanPartyWindow != null)
            windowSystem.AddWindow(lanPartyWindow);
        windowSystem.AddWindow(debugWindow);
        windowSystem.AddWindow(welcomeWindow);
        windowSystem.AddWindow(analyticsWindow);
        windowSystem.AddWindow(trainingWindow);
        windowSystem.AddWindow(changelogWindow);
        windowSystem.AddWindow(hintOverlay);
        windowSystem.AddWindow(overlayWindow);
        windowSystem.AddWindow(dpsMeterWindow);
        windowSystem.AddWindow(farmWindow);

        // Switches support jobs to collect their 30-minute self-buffs and always switches back. Beside a
        // Knowledge Crystal the buffs reach the whole party in the zone.
        this.phantomBuffCycle = new Daedalus.Services.Occult.PhantomBuffCycleService(
            new Daedalus.Services.Occult.GamePhantomBuffWorld(
                phantomJobService, actionService, objectTable, condition, message => log.Info(message)),
            message => log.Info(message));

        // Opens on entering Occult Crescent, closes on leaving.
        this.occultWindow = new OccultWindow(
            phantomJobService, potFateTracker, phantomBuffCycle, configuration.Occult, treasuresightLog);
        windowSystem.AddWindow(occultWindow);
        this.clientState.TerritoryChanged += OnOccultTerritoryChanged;
        OnOccultTerritoryChanged(clientState.TerritoryType); // plugin may load mid-zone

        // The Crucible of the Unbroken (Beastmaster's board game), read from the game's own XBM sheets.
        this.crucibleTracker = new Daedalus.Services.Beastmaster.CrucibleTracker(
            Daedalus.Services.Beastmaster.CrucibleSheetReader.Read(dataManager, m => log.Info(m)));
        var crucibleBestiary = new Daedalus.Services.Beastmaster.BattlehornReader(log);

        // The beasts that carry every battle on the horns: the Legendary team (three of one kin), else the core team.
        System.Collections.Generic.IReadOnlyList<int> CrucibleCarryTeam(Daedalus.Data.CrucibleBoard board)
        {
            var bst = configuration.Beastmaster;
            int RankOf(int no) => bst.CrucibleRanks.TryGetValue(no, out var rank) ? rank : 1;
            var captured = Daedalus.Data.BstFamiliars.All
                .Where(b => crucibleBestiary.IsPetUnlocked((uint)b.BestiaryNo) == true).Select(b => b.BestiaryNo).ToList();
            return bst.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.Legendary
                ? Daedalus.Data.CrucibleLevelPlan.LegendaryTeam(bst.CrucibleCoreTeam, captured, RankOf, board.RankCap, board.Index)
                : Daedalus.Data.CrucibleLevelPlan.Core(bst.CrucibleCoreTeam, captured, RankOf);
        }
        this.crucibleHornSetter = new Daedalus.Services.Beastmaster.CrucibleHornSetter(
            crucibleTracker.Index, m => log.Info(m),
            (board, battle) => Daedalus.Data.CrucibleLevelPlan.HornChoice(
                configuration.Beastmaster.CrucibleGoal,
                configuration.Beastmaster.CrucibleHornPicks.TryGetValue(Daedalus.Data.CrucibleHornPlan.PickKey(board, battle), out var picks) ? picks : null,
                CrucibleCarryTeam(board),
                crucibleTracker.Index.EnemiesInBattle(battle).FirstOrDefault(),
                Daedalus.Data.CrucibleDegreeTeams.For(Daedalus.Services.Beastmaster.CrucibleHints.Degree, battle)),
            no => configuration.Beastmaster.CrucibleRanks.TryGetValue(no, out var known) ? known : 0);
        this.crucibleWindow = new CrucibleWindow(
            crucibleTracker.Index, no => crucibleBestiary.IsPetUnlocked((uint)no), () => crucibleHornSetter.Status)
        {
            Legendary = () => configuration.Beastmaster.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.Legendary,
        };
        this.crucibleRosterLoader = new Daedalus.Services.Beastmaster.CrucibleRosterLoader(m => log.Info(m), (no, rank) =>
        {
            // Ranks only rise: a lower reading is the board's sync (board 1 shows everyone at 5 or under), so
            // keep the highest seen.
            if (configuration.Beastmaster.CrucibleRanks.TryGetValue(no, out var known) && known >= rank)
                return;
            configuration.Beastmaster.CrucibleRanks[no] = rank;
            QueueCrucibleRanksSave();
        });
        this.crucibleAutoPilot = new Daedalus.Services.Beastmaster.CrucibleAutoPilot(
            m => log.Info(m), id => crucibleTracker.Index.BeastGear.Contains(id), id => crucibleTracker.Index.ItemName(id),
            id => crucibleTracker.Index.ItemEffect(id), id => crucibleTracker.Index.CrucibleItems.Contains(id));
        this.crucibleLoop = new Daedalus.Services.Beastmaster.CrucibleLoop(m => log.Info(m));
        // The Bestiary's rank is synced to the board too, but its EXP is true: the rank only rises, and EXP
        // falling is a rank-up.
        this.crucibleBestiaryScanner = new Daedalus.Services.Beastmaster.CrucibleBestiaryScanner(m => log.Info(m), (no, rank, exp) =>
        {
            var bst = configuration.Beastmaster;
            int? knownRank = bst.CrucibleRanks.TryGetValue(no, out var r) ? r : null;
            int? knownExp = bst.CrucibleExp.TryGetValue(no, out var e) ? e : null;
            var (newRank, newExp) = Daedalus.Data.CrucibleBestiaryDetail.Merge(knownRank, knownExp, rank, exp);
            if (newRank == knownRank && newExp == knownExp)
                return;
            if (knownRank is { } before && newRank > before && rank <= before)
                log.Info($"Crucible: {Daedalus.Data.BstFamiliars.ByBestiaryNo((uint)no)?.Name ?? $"#{no}"} ranked up to {newRank} (EXP {knownExp} -> {exp}).");
            bst.CrucibleRanks[no] = newRank;
            if (newExp is { } kept)
                bst.CrucibleExp[no] = kept;
            else
                bst.CrucibleExp.Remove(no);
            QueueCrucibleRanksSave();
        });
        this.crucibleWalker = new Daedalus.Services.Beastmaster.CrucibleWalker(crucibleTracker.Index, movementArbiter, m => log.Info(m),
            () => configuration.Beastmaster.CrucibleLearnedForkSides, SaveConfiguration);
        crucibleIsCaptured = no => crucibleBestiary.IsPetUnlocked((uint)no) == true;
        crucibleRosterFor = board =>
        {
            var bst = configuration.Beastmaster;
            int RankOf(int no) => bst.CrucibleRanks.TryGetValue(no, out var rank) ? rank : 1;
            var captured = Daedalus.Data.BstFamiliars.All
                .Where(b => crucibleBestiary.IsPetUnlocked((uint)b.BestiaryNo) == true).Select(b => b.BestiaryNo).ToList();
            if (bst.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.Legendary)
                return Daedalus.Data.CrucibleLevelPlan.LegendaryTeam(bst.CrucibleCoreTeam, captured, RankOf, board.RankCap, board.Index);
            var core = Daedalus.Data.CrucibleLevelPlan.Core(bst.CrucibleCoreTeam, captured, RankOf);
            return bst.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.Level
                ? Daedalus.Data.CrucibleLevelPlan.LevelRoster(core, captured, RankOf, board.RosterCap > 0 ? board.RosterCap : 10)
                : Daedalus.Data.CrucibleLevelPlan.ClearRoster(crucibleTracker.Index, board, core, no => captured.Contains(no),
                    // The layout sets the degree before the team, so the agent already holds this run's.
                    Daedalus.Data.CrucibleDegreeTeams.Roster(Daedalus.Services.Beastmaster.CrucibleLoop.SelectedDegree() ?? 0,
                        board.Index, no => captured.Contains(no)));
        };
        // English status names (it matches "Damage Down" / "Vulnerability Up"), and the roster the board was
        // entered with: the loader's team, else the goal's.
        var englishStatus = dataManager.GetExcelSheet<Lumina.Excel.Sheets.Status>(Dalamud.Game.ClientLanguage.English);
        var statusNames = new System.Collections.Generic.Dictionary<uint, string>();
        this.crucibleBonusWatcher = new Daedalus.Services.Beastmaster.CrucibleBonusWatcher(
            id =>
            {
                if (!statusNames.TryGetValue(id, out var name))
                    statusNames[id] = name = englishStatus.GetRowOrDefault(id)?.Name.ExtractText() ?? "";
                return name;
            },
            board => crucibleRosterLoader is { Team.Count: > 0 } loaded ? loaded.Team : crucibleRosterFor(board),
            m => log.Info(m));
        this.crucibleRunLedger = new Daedalus.Services.Beastmaster.CrucibleRunLedgerFile(
            pluginInterface.ConfigDirectory.FullName, m => log.Info(m));
        crucibleAutoPilot.GearTaken += () => crucibleBonusWatcher.GearTaken();
        crucibleAutoPilot.Rested += () => crucibleBonusWatcher.Rested();
        this.crucibleTeamWindow = new CrucibleTeamWindow(
            crucibleTracker.Index, no => crucibleBestiary.IsPetUnlocked((uint)no), () => crucibleHornSetter,
            () => crucibleRosterLoader, () => crucibleAutoPilot, () => crucibleLoop, () => crucibleWalker, () => crucibleBestiaryScanner, () => crucibleRecorder,
            () => configuration.Beastmaster, SaveConfiguration, () => Daedalus.Services.Beastmaster.CrucibleFood.MealsInBags(dataManager));
        this.crucibleRecorder = new Daedalus.Services.Beastmaster.CrucibleRecorder(
            gameInteropProvider, pluginInterface.ConfigDirectory.FullName, m => log.Info(m), combatEventService)
        {
            ActionNameLookup = id => dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>().GetRowOrDefault(id)?.Name.ExtractText() is { Length: > 0 } n
                ? n
                : $"#{id}",
        };
        windowSystem.AddWindow(crucibleWindow);
        windowSystem.AddWindow(crucibleTeamWindow);
        windowSystem.AddWindow(crucibleResultWindow);
        // Keeps a Clear or Legendary run's points up after the game's result screen closes.
        crucibleResultWatcher.ResultRead += result =>
        {
            crucibleBonusWatcher?.Finished();
            // Every run goes to the ledger, so how often a setup reaches Legendary can be counted.
            if (Daedalus.Services.Beastmaster.CrucibleBonusWatcher.Tracker is { } run && crucibleRunLedger != null)
            {
                crucibleRunLedger.Record(new Daedalus.Data.CrucibleLedgerEntry(
                    System.DateTime.UtcNow, objectTable.LocalPlayer?.Name.TextValue ?? "",
                    run.Board.Index, result.Board, result.Mode, Daedalus.Data.CrucibleLoopRules.DegreeOfMode(result.Mode),
                    configuration.Beastmaster.CrucibleGoal.ToString(),
                    crucibleRosterLoader is { Team.Count: > 0 } loaded ? loaded.Team : crucibleRosterFor?.Invoke(run.Board) ?? [],
                    result.Total, result.Rank, Daedalus.Data.CrucibleResultRules.LegendaryLine(run.Board.Index),
                    result.CompletionPct, result.Performance, result.BonusTotal,
                    result.Bonuses.Select(b => $"{b.Name} {b.Points}").ToList(),
                    result.RemainingHp, (int)(objectTable.LocalPlayer?.MaxHp ?? 0), result.HpPoints, run.KnockOuts,
                    crucibleRunLedger.LastEnemy));
            }

            // Remaining-HP points against max HP, logged to work out the game's formula.
            log.Info($"Crucible: remaining HP {result.RemainingHp:N0} of {objectTable.LocalPlayer?.MaxHp ?? 0:N0} max"
                     + $" scored {result.HpPoints:N0} ({result.Board}, {result.Mode}).");
            // Only one-shot runs (Legendary, Third Degree) get the result window.
            var goal = configuration.Beastmaster.CrucibleGoal;
            if (Daedalus.Data.CrucibleLoopRules.IsOneShot(goal))
                crucibleResultWindow.Show(result, Daedalus.Services.Beastmaster.CrucibleTracker.Current.Board, legendary: true);
        };
        this.clientState.TerritoryChanged += OnCrucibleTerritoryChanged;
        OnCrucibleTerritoryChanged(clientState.TerritoryType); // plugin may load mid-board
        overlayWindow.IsOpen = configuration.Overlay.IsVisible;
        windowSystem.AddWindow(actionFeedWindow);
        // Visibility is gated by DrawConditions via ActionFeed.IsVisible, so the window stays open.
        actionFeedWindow.IsOpen = true;

        windowSystem.AddWindow(drawCanvas);

        mainWindow.IsOpen = configuration.MainWindowVisible;
        mainWindow.RespectCloseHotkey = !configuration.PreventEscapeClose;
        debugWindow.IsOpen = false;

        pluginInterface.UiBuilder.Draw += DrawUI;
        pluginInterface.UiBuilder.OpenConfigUi += OpenConfigUI;
        pluginInterface.UiBuilder.OpenMainUi += OpenMainUI;
        pluginInterface.UiBuilder.DisableCutsceneUiHide = configuration.ShowDuringCutscenes;

        this.commandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open Daedalus window (short alias: /dae). Subcommands: toggle | debug | log | occult | crucible | dummy | dumpjob [id] | dumppet | hardcast [on|off|toggle]"
        });
        this.commandManager.AddHandler(CommandAlias, new CommandInfo(OnCommand)
        {
            HelpMessage = "Short alias for /daedalus."
        });

        this.framework.Update += OnFrameworkUpdate;

        clientState.TerritoryChanged += OnTerritoryChanged;

        if (clientState.TerritoryType != 0)
        {
            timelineService.LoadForZone(clientState.TerritoryType);
        }

        // Runs in the background after 15s.
        updateCheckerService.StartupCheck();
    }

    private void OnTerritoryChanged(uint zoneId) => OnTerritoryChanged((ushort)zoneId);

    private void OnTerritoryChanged(ushort zoneId)
    {
        highEndContentService.OnTerritoryChanged(zoneId);
        dutyContentService.OnTerritoryChanged(zoneId, highEndContentService.IsHighEndZone, partyList.Length);
        dutyConfigurationService.Refresh();
        rotationManager.NotifyTerritoryChanged(zoneId);
        consumableService.OnTerritoryChanged();
        timelineService.LoadForZone(zoneId);
        combatEventService.Clear();
        hpPredictionService.ClearPendingHeals();
        damageIntakeService.Clear();
        damageIntakeService.CleanupExpiredEntries();
        healingIntakeService.Clear();
        healingIntakeService.CleanupExpiredEntries();
    }

    private ServiceContainer CreateServiceContainer()
    {
        var container = new ServiceContainer();

        container.Register<IPluginLog>(log);
        container.Register<Daedalus.Services.Beastmaster.BeastCaptureLedger>(this.beastCaptureLedger);
        container.Register<IObjectTable>(objectTable);
        container.Register<IPartyList>(partyList);
        container.Register<IJobGauges>(jobGauges);

        // Rotations consume the duty-aware snapshot; UI and persistence use the saved configuration.
        container.Register(dutyConfigurationService.RotationConfiguration);
        container.Register<Daedalus.Services.Content.IDutyContentService, Daedalus.Services.Content.DutyContentService>(dutyContentService);
        container.Register<Daedalus.Services.Content.IDutyConfigurationService, Daedalus.Services.Content.DutyConfigurationService>(dutyConfigurationService);
        container.Register<IActionTracker, ActionTracker>(actionTracker);
        container.Register(actionService);
        container.Register<ICombatEventService, CombatEventService>(combatEventService);
        container.Register<IDamageIntakeService, DamageIntakeService>(damageIntakeService);
        container.Register<IDamageTrendService, DamageTrendService>(damageTrendService);
        container.Register<ITargetingService, TargetingService>(targetingService);
        container.Register<IGapCloserSafetyService, GapCloserSafetyService>(gapCloserSafetyService);
        container.Register<ITimeToKillService, TimeToKillService>(timeToKillService);
        container.Register<IHpPredictionService, HpPredictionService>(hpPredictionService);
        container.Register<IPlayerStatsService, PlayerStatsService>(playerStatsService);
        container.Register<IDebuffDetectionService, DebuffDetectionService>(debuffDetectionService);

        container.Register(healingSpellSelector);
        container.Register<ICooldownPlanner, CooldownPlanner>(cooldownPlanner);
        container.Register<IShieldTrackingService, ShieldTrackingService>(shieldTrackingService);

        container.Register<IEnmityService, EnmityService>(enmityService);
        container.Register<ITankCooldownService, TankCooldownService>(tankCooldownService);
        container.Register<IPositionalService, PositionalService>(positionalService);
        container.Register<IVNavService, MovementArbiter>(movementArbiter);
        container.Register<IMovementArbiter, MovementArbiter>(movementArbiter);
        container.Register<IBossModSafetyService, BossHandlingRouter>(bossModSafetyService);
        container.Register<IBossModForecastService, BossModForecastService>(bossModForecastService);
        container.Register<IDpsMeterService, DpsMeterService>(dpsMeterService);
        container.Register<IBluLoadoutService, BluLoadoutService>(bluLoadoutService);
        container.Register<Daedalus.Services.Blu.IDeathImmunityLedger, Daedalus.Services.Blu.DeathImmunityLedger>(deathImmunityLedger);
        container.Register<IPositionalMovementService, PositionalMovementService>(positionalMovementService);
        container.Register(samuraiPositionalAnticipationProvider);
        container.Register(ninjaPositionalAnticipationProvider);

        container.Register<IBurstWindowService, BurstWindowService>(burstWindowService);

        container.Register<Daedalus.Services.Pull.IPullIntentService, Daedalus.Services.Pull.PullIntentService>(pullIntentService);
        container.Register<Daedalus.Services.Consumables.ITinctureDispatcher, Daedalus.Services.Consumables.TinctureDispatcher>(tinctureDispatcher);

        container.Register<IModifierKeyService, ModifierKeyService>(modifierKeyService);

        container.Register<ISmartAoEService, SmartAoEService>(smartAoEService);

        // Optional: rotations take these as null-default parameters.
        container.Register<ITimelineService, TimelineService>(timelineService);
        if (partyCoordinationService != null)
            container.Register<IPartyCoordinationService, PartyCoordinationService>(partyCoordinationService);
        container.Register<ITrainingService, TrainingService>(trainingService);
        container.Register<IErrorMetricsService, ErrorMetricsService>(errorMetricsService);
        if (fightSummaryService != null)
            container.Register<IFightSummaryService, FightSummaryService>(fightSummaryService);

        return container;
    }

    private static readonly string[] _emptyRosterNames = [];

    // TODO: call per frame once cross-machine accept has a per-box opt-in and handles the cross-world prompt.
    /// <summary>Feeds the invite auto-accept service. Not called yet.</summary>
    private void UpdatePartyInviteAccept()
    {
        var enabled = configuration.PartyCoordination.AutoAcceptRosterInvites && coordinationBus != null;
        var inParty = partyList.Length > 0;

        if (!enabled || inParty)
        {
            partyInviteAcceptService.Update(false, inParty, _emptyRosterNames);
            return;
        }

        var names = new System.Collections.Generic.List<string>();
        foreach (var peer in coordinationBus!.Roster)
        {
            if (peer.CharacterName.Length > 0 && peer.SenderId != coordinationBus.LocalSenderId)
                names.Add(peer.CharacterName);
        }

        partyInviteAcceptService.Update(true, false, names);
    }

    /// <summary>Own content id from ClientStructs PlayerState, since this SDK's IClientState lacks it. 0 when unavailable.</summary>
    private static unsafe ulong GetLocalContentId()
    {
        try
        {
            var uiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
            return uiState != null ? uiState->PlayerState.ContentId : 0;
        }
        catch
        {
            return 0;
        }
    }

    private DateTime _bluCoordinationLastUpdate = DateTime.MinValue;

    /// <summary>
    /// Refreshes the static multi-BLU coordination snapshot and Cactguard's tankbuster forecast, at most
    /// once a second. Static because rotations cannot see the bus. Resets to solo defaults off BLU.
    /// </summary>
    private void UpdateBluCoordination()
    {
        var now = DateTime.UtcNow;
        if ((now - _bluCoordinationLastUpdate).TotalSeconds < 1.0) return;
        _bluCoordinationLastUpdate = now;

        var player = objectTable.LocalPlayer;
        if (player == null || player.ClassJob.RowId != JobRegistry.BlueMage)
        {
            Daedalus.Services.Blu.BluCoordinationState.Reset();
            return;
        }

        // The earlier of the two BMR buster forecasts. Both read MaxValue without BMR: no buster coming.
        Daedalus.Services.Blu.BluCoordinationState.NextTankbusterInSeconds = Math.Min(
            bossModForecastService.NextTankbusterInSeconds,
            bossModForecastService.NextTankbusterDamageInSeconds);

        var localCaps = Daedalus.Services.Blu.BluCapabilityMap.Compute(
            id => actionService.IsActionLearned(id) && bluLoadoutService.IsSlotted(id),
            configuration.BlueMage.Role,
            configuration.BlueMage.EnableFleetSting);

        if (coordinationBus == null)
        {
            Daedalus.Services.Blu.BluCoordinationState.Apply(
                Daedalus.Services.Blu.BluCoordinationSnapshot.SelfOwnsEverything);
            return;
        }

        var localSenderId = coordinationBus.LocalSenderId;
        var bluRoster = new System.Collections.Generic.List<Daedalus.Services.Blu.BluPeerCapability>();
        foreach (var peer in coordinationBus.Roster)
        {
            if (peer.IsStale(now) || peer.JobId != JobRegistry.BlueMage) continue;
            // Dead peers drop out of every election; heartbeats keep flowing while dead, so staleness never catches it.
            if (peer.SenderId != localSenderId && peer.HpPercent <= 0f) continue;
            // Our own heartbeat caps can be up to 2s stale, so use the fresh local read.
            bluRoster.Add(peer.SenderId == localSenderId
                ? new(localSenderId, localCaps)
                : new(peer.SenderId, (Daedalus.Services.Blu.BluCapabilities)peer.BluCapabilities));
        }
        if (localSenderId.Length > 0 && !bluRoster.Any(p => p.SenderId == localSenderId))
            bluRoster.Add(new(localSenderId, localCaps));

        Daedalus.Services.Blu.BluCoordinationState.Apply(
            Daedalus.Services.Blu.BluCoordinationCalculator.Compute(
                localSenderId, bluRoster, clientState.TerritoryType));

        UpdateFleetSting(now, localSenderId, bluRoster);
    }

    private bool _fleetStingAutoFiredThisCombat;

    private DateTime? _potFiredForT0;
    private bool _raiseHoldPaused;

    /// <summary>
    /// Fires the pre-pull tincture at the job's offset before the shared T0, once per countdown. The
    /// T0 latch allows 2s because the recomputed T0 jitters by milliseconds between reads.
    /// </summary>
    private void UpdateCountdownPot()
    {
        var t0 = countdownService.T0Utc;
        if (t0 == null)
        {
            _potFiredForT0 = null;
            return;
        }
        if (_potFiredForT0 is { } fired && Math.Abs((fired - t0.Value).TotalSeconds) < 2.0)
            return;

        var player = objectTable.LocalPlayer;
        if (player == null) return;
        if (!configuration.Consumables.EnableAutoTincture) return;
        if (!highEndContentService.IsHighEndZone && !configuration.Consumables.UseOutsideHighEnd) return;

        var jobId = player.ClassJob.RowId;
        if (!Daedalus.Services.Pull.PrePullPotScheduler.ShouldFirePot(
                countdownService.SecondsUntilPull,
                Daedalus.Services.Pull.PrePullPotScheduler.PotOffsetSeconds(jobId),
                alreadyFiredForThisT0: false))
            return;

        if (!consumableService.TryGetTinctureForJob(jobId, out var itemId, out var isHq))
        {
            consumableService.OnTinctureSkippedDueToEmptyBag(jobId);
            _potFiredForT0 = t0; // don't spam the warning every frame of the window
            return;
        }
        if (!consumableService.IsTinctureReady(jobId))
            return; // item cooldown: a pot from the previous pull is still ticking

        if (actionService.ExecuteItem(itemId, isHq, player.GameObjectId))
        {
            _potFiredForT0 = t0;
            log.Information($"[Countdown] pre-pull tincture at T-{countdownService.SecondsUntilPull:F1}s");
        }
    }

    /// <summary>
    /// Refreshes the local toon's slot in a live sting order (dead stingers drop out, later indexes shift
    /// up), and fires the auto trigger in Coil turns when this toon is the first planned stinger.
    /// </summary>
    private void UpdateFleetSting(
        DateTime now, string localSenderId,
        System.Collections.Generic.List<Daedalus.Services.Blu.BluPeerCapability> bluRoster)
    {
        // Dead stingers are found by roster HP, since heartbeats keep flowing while dead.
        if (Daedalus.Services.Blu.BluFleetStingCommand.IsArmed(now) && coordinationBus != null)
        {
            var deadSenders = new System.Collections.Generic.HashSet<string>();
            foreach (var peer in coordinationBus.Roster)
                if (!peer.IsStale(now) && peer.HpPercent <= 0f && peer.SenderId != localSenderId)
                    deadSenders.Add(peer.SenderId);

            var slot = -1;
            var alive = 0;
            foreach (var stinger in Daedalus.Services.Blu.BluFleetStingCommand.OriginalOrder)
            {
                if (deadSenders.Contains(stinger)) continue;
                if (stinger == localSenderId) { slot = alive; break; }
                alive++;
            }
            Daedalus.Services.Blu.BluFleetStingCommand.SetMySlot(slot);
        }

        // Only the first planned stinger's box broadcasts, once per combat.
        var player = objectTable.LocalPlayer;
        var inCombat = player != null
            && (player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
        if (!inCombat)
        {
            _fleetStingAutoFiredThisCombat = false;
            return;
        }

        if (_fleetStingAutoFiredThisCombat || coordinationBus == null) return;
        if (!configuration.BlueMage.EnableFleetSting) return;
        if (Daedalus.Data.BluDutyAssignments.FleetStingHpPercent(clientState.TerritoryType) is not { } thresholdPercent)
            return;
        if (targetManager.Target is not Dalamud.Game.ClientState.Objects.Types.IBattleNpc boss
            || boss.MaxHp == 0 || boss.CurrentHp == 0)
            return;
        if ((float)boss.CurrentHp / boss.MaxHp * 100f > thresholdPercent)
            return;

        var estSting = Daedalus.Rotation.ProteusCore.Helpers.FinalStingCalculator.Estimate(
            configuration.BlueMage.FinalStingBaselineDamage, configuration.BlueMage.FinalStingBaselinePotency);
        var order = Daedalus.Services.Blu.BluFleetStingPlanner.Plan(
            boss.CurrentHp, estSting, configuration.BlueMage.FleetStingSafetyPercent / 100f, bluRoster);
        if (order.Count == 0 || order[0] != localSenderId)
            return; // not the coordinator

        _fleetStingAutoFiredThisCombat = true;
        coordinationBus.BroadcastExecuteSting(new Daedalus.Services.Network.LanExecuteStingPayload
        {
            TargetId = boss.GameObjectId,
            Stingers = System.Linq.Enumerable.ToArray(order),
        });
        log.Information($"[BLU] Fleet sting AUTO trigger: {order.Count} stinger(s) on {boss.Name?.TextValue} ({thresholdPercent:F0}% threshold)");
    }

    /// <summary>Local toon heartbeat for the LAN roster (null when not logged in).</summary>
    private Daedalus.Services.Network.LanHeartbeatPayload? BuildLanHeartbeat()
    {
        var player = objectTable.LocalPlayer;
        if (player == null || lanCoordinator == null)
            return null;

        // Sender id is per toon, "Name@World"; set here so a relog refreshes it.
        var world = player.HomeWorld.Value.Name.ToString();
        lanCoordinator.SenderId = $"{player.Name.TextValue}@{world}";

        var jobId = player.ClassJob.RowId;
        var role = JobRegistry.IsTank(jobId) ? "Tank" : JobRegistry.IsHealer(jobId) ? "Healer" : "DPS";
        var inCombat = (player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
        var enemyTarget = targetManager.Target as Dalamud.Game.ClientState.Objects.Types.IBattleNpc;

        // Burst readiness rides the heartbeat cadence (raid buff off cooldown; jobs without one report
        // ready in combat). The all-ready auto-fire depends on it.
        if (coordinationBus is { IsBurstFireActive: false }
            && Daedalus.Services.Network.BurstReadinessHelper.IsBurstReady(
                jobId, inCombat, actionService.IsActionReady, actionService.IsActionLearned))
        {
            coordinationBus.BroadcastBurstReady();
        }

        return new Daedalus.Services.Network.LanHeartbeatPayload
        {
            CharacterName = player.Name.TextValue,
            JobId = jobId,
            JobAbbrev = player.ClassJob.Value.Abbreviation.ToString(),
            HpPercent = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 0f,
            Role = role,
            Status = clientState.IsPvP ? "PvP" : "OK",
            TargetId = enemyTarget?.GameObjectId ?? 0,
            InCombat = inCombat,
            PartyGroupId = partyList.Length > 0 ? (ulong)partyList.PartyId : 0,
            ContentId = GetLocalContentId(),
            PlayerEntityId = player.EntityId,
            HomeWorldId = (ushort)player.HomeWorld.RowId,
            PosX = player.Position.X,
            PosY = player.Position.Y,
            PosZ = player.Position.Z,
            // Learned and slotted, the rotation's own check, so a toon never advertises what it cannot cast.
            BluCapabilities = jobId == JobRegistry.BlueMage
                ? (uint)Daedalus.Services.Blu.BluCapabilityMap.Compute(
                    id => actionService.IsActionLearned(id) && bluLoadoutService.IsSlotted(id),
                    configuration.BlueMage.Role,
                    configuration.BlueMage.EnableFleetSting)
                : 0u,
            // Wire sentinel: 0 = never bursted (the serializer omits zeros), so a burst in progress is clamped to 0.1.
            SecondsSinceLastBurst = burstWindowService.SecondsSinceLastBurstStart switch
            {
                < 0f => 0f,
                var s => Math.Max(s, 0.1f),
            },
        };
    }

    private DateTime _lanHealerDownLastCheck = DateTime.MinValue;
    private DateTime _lanHealerDownLastBroadcast = DateTime.MinValue;

    /// <summary>Broadcasts HealerDown when every party healer is dead, at most once per 10s.</summary>
    private void UpdateLanHealerDownDetector()
    {
        var now = DateTime.UtcNow;
        if ((now - _lanHealerDownLastCheck).TotalSeconds < 1) return;
        _lanHealerDownLastCheck = now;

        var player = objectTable.LocalPlayer;
        if (player == null || partyList.Length == 0) return;
        var inCombat = (player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
        if (!inCombat) return;

        var healers = 0;
        var deadHealers = 0;
        var deadNames = new System.Collections.Generic.List<string>();
        foreach (var member in partyList)
        {
            if (member?.ClassJob.RowId is not { } jobId || !JobRegistry.IsHealer(jobId)) continue;
            healers++;
            if (member.CurrentHP == 0)
            {
                deadHealers++;
                deadNames.Add(member.Name.TextValue);
            }
        }

        if (healers > 0 && healers == deadHealers && (now - _lanHealerDownLastBroadcast).TotalSeconds > 10)
        {
            _lanHealerDownLastBroadcast = now;
            coordinationBus!.BroadcastHealerDown(string.Join(",", deadNames));
            log.Warning($"LAN: all {healers} healer(s) down — HealerDown broadcast");
        }
    }

    /// <summary>
    /// Resolves this toon's tank swap role each frame: the per-toon config preference wins, else the LAN
    /// window's off-tank designation, else Undesignated. Mirrored into the coordination service because the
    /// bus is outside the rotation DI container.
    /// </summary>
    private void UpdateLocalTankSwapRole()
    {
        if (partyCoordinationService == null)
            return;

        var preference = configuration.PartyCoordination.PreferredTankRole;
        if (preference != Daedalus.Config.TankRolePreference.Auto)
        {
            partyCoordinationService.LocalTankSwapRole = preference == Daedalus.Config.TankRolePreference.OffTank
                ? Daedalus.Services.Party.TankSwapRole.DesignatedOffTank
                : Daedalus.Services.Party.TankSwapRole.DesignatedMainTank;
            return;
        }

        if (coordinationBus == null)
        {
            partyCoordinationService.LocalTankSwapRole = Daedalus.Services.Party.TankSwapRole.Undesignated;
            return;
        }

        var offTank = coordinationBus.OffTankSenderId;
        partyCoordinationService.LocalTankSwapRole = offTank.Length == 0
            ? Daedalus.Services.Party.TankSwapRole.Undesignated
            : offTank == coordinationBus.LocalSenderId
                ? Daedalus.Services.Party.TankSwapRole.DesignatedOffTank
                : Daedalus.Services.Party.TankSwapRole.DesignatedMainTank;
    }

    /// <summary>Occult zone HUD auto-visibility (config-gated).</summary>
    private void OnOccultTerritoryChanged(uint territory)
    {
        var inZone = Daedalus.Data.PhantomJobData.OccultTerritoryIds.Contains((ushort)territory);
        var docked = configuration.EdgeDockEnabled && configuration.EdgeDockOccultTab;
        occultWindow.IsOpen = inZone && configuration.Occult.ShowOccultHud && !docked;
    }

    private Dalamud.Plugin.Ipc.ICallGateSubscriber<float>? minervaTankbusterIn;
    private Dalamud.Plugin.Ipc.ICallGateSubscriber<float>? minervaInvulnerabilityIn;
    private Dalamud.Plugin.Ipc.ICallGateSubscriber<float>? minervaTankbusterOnMeIn;
    private Dalamud.Plugin.Ipc.ICallGateSubscriber<bool>? minervaTankCooldownsOnCallIn;

    /// <summary>
    /// Seconds until the next raidwide the boss engine forecasts, for the healers: Minerva's
    /// "Minerva.Hints.SecondsUntilRaidwide" (NaN when none). <see cref="float.MaxValue"/> when nothing is known,
    /// Minerva is not the boss engine, or it does not answer.
    /// </summary>
    private float ReadSecondsUntilRaidwide()
    {
        if (configuration.BossHandling != Daedalus.Config.BossHandling.Minerva)
            return float.MaxValue;
        try
        {
            minervaRaidwideIn ??= pluginInterface.GetIpcSubscriber<float>("Minerva.Hints.SecondsUntilRaidwide");
            return Daedalus.Services.Combat.FightRaidwideHint.FromEngine(minervaRaidwideIn.InvokeFunc());
        }
        catch
        {
            return float.MaxValue;
        }
    }

    /// <summary>Minerva's forecast of the next tankbuster aimed at this character; MaxValue when none, when Minerva is
    /// not the boss engine, or when its build has no such gate.</summary>
    private float ReadSecondsUntilTankbusterOnMe()
    {
        if (configuration.BossHandling != Daedalus.Config.BossHandling.Minerva)
            return float.MaxValue;
        try
        {
            minervaTankbusterOnMeIn ??= pluginInterface.GetIpcSubscriber<float>("Minerva.Hints.SecondsUntilTankbusterOnMe");
            return Daedalus.Services.Combat.FightTankbusterHint.FromEngine(minervaTankbusterOnMeIn.InvokeFunc());
        }
        catch
        {
            return float.MaxValue;
        }
    }

    /// <summary>Minerva's word that the fight in progress calls the tank's long cooldowns; false when it does not,
    /// when Minerva is not the boss engine, or when its build has no such gate.</summary>
    private bool ReadTankCooldownsOnCall()
    {
        if (configuration.BossHandling != Daedalus.Config.BossHandling.Minerva)
            return false;
        try
        {
            minervaTankCooldownsOnCallIn ??= pluginInterface.GetIpcSubscriber<bool>("Minerva.Hints.TankCooldownsOnCall");
            return minervaTankCooldownsOnCallIn.InvokeFunc();
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Seconds until a hit this character needs its invulnerability for, from Minerva's
    /// "Minerva.Hints.SecondsUntilInvulnerability" (NaN when none, or when it is aimed at someone else).
    /// <see cref="float.MaxValue"/> when nothing is known, Minerva is not the boss engine, or it does not answer.
    /// </summary>
    private float ReadSecondsUntilInvulnerability()
    {
        if (configuration.BossHandling != Daedalus.Config.BossHandling.Minerva)
            return float.MaxValue;
        try
        {
            minervaInvulnerabilityIn ??= pluginInterface.GetIpcSubscriber<float>("Minerva.Hints.SecondsUntilInvulnerability");
            return Daedalus.Services.Combat.FightInvulnerabilityHint.FromEngine(minervaInvulnerabilityIn.InvokeFunc());
        }
        catch
        {
            return float.MaxValue;
        }
    }

    /// <summary>
    /// Seconds until the next predicted tankbuster on the beastmaster, from the boss engine in charge: Minerva's
    /// "Minerva.Hints.SecondsUntilTankbuster" (NaN when none; it covers the Crucible bait busters), else the
    /// earlier of BossMod's two buster forecasts. <see cref="float.MaxValue"/> when nothing is known.
    /// </summary>
    private float ReadSecondsUntilTankbuster()
    {
        if (configuration.BossHandling == Daedalus.Config.BossHandling.Minerva)
        {
            try
            {
                minervaTankbusterIn ??= pluginInterface.GetIpcSubscriber<float>("Minerva.Hints.SecondsUntilTankbuster");
                var seconds = minervaTankbusterIn.InvokeFunc();
                return float.IsNaN(seconds) ? float.MaxValue : Math.Max(0f, seconds);
            }
            catch
            {
                return float.MaxValue; // Minerva not loaded or not answering: no warning
            }
        }

        return Math.Min(bossModForecastService.NextTankbusterInSeconds, bossModForecastService.NextTankbusterDamageInSeconds);
    }

    private Dalamud.Plugin.Ipc.ICallGateSubscriber<ulong[]>? minervaTargetsToInterrupt;

    /// <summary>
    /// Minerva's "Minerva.Hints.TargetsToInterrupt": enemies casting something to stop, for Soul Crush on a board.
    /// Empty with another boss engine, or when Minerva is not answering.
    /// </summary>
    private ulong[] ReadTargetsToInterrupt()
    {
        if (configuration.BossHandling != Daedalus.Config.BossHandling.Minerva)
            return [];

        try
        {
            minervaTargetsToInterrupt ??= pluginInterface.GetIpcSubscriber<ulong[]>("Minerva.Hints.TargetsToInterrupt");
            return minervaTargetsToInterrupt.InvokeFunc() ?? [];
        }
        catch
        {
            return [];
        }
    }

    private Dalamud.Plugin.Ipc.ICallGateSubscriber<float>? minervaRaidwideIn;
    private Dalamud.Plugin.Ipc.ICallGateSubscriber<uint>? minervaRaidwideActionId;

    /// <summary>
    /// Seconds until the next raidwide Snarl's Cover can take, from the boss engine in charge: Minerva's
    /// "Minerva.Hints.SecondsUntilRaidwide" (NaN when none) with "NextRaidwideActionId" naming it, so the uncoverable
    /// ones (ArtemisCooldownRules.UncoverableRaidwides) are skipped; an older Minerva without the id reads as coverable.
    /// Else BossMod's raidwide forecast. <see cref="float.MaxValue"/> when nothing is known.
    /// </summary>
    private float ReadSecondsUntilCoverableRaidwide()
    {
        if (configuration.BossHandling != Daedalus.Config.BossHandling.Minerva)
            return bossModForecastService.NextRaidwideInSeconds;

        float seconds;
        try
        {
            minervaRaidwideIn ??= pluginInterface.GetIpcSubscriber<float>("Minerva.Hints.SecondsUntilRaidwide");
            seconds = minervaRaidwideIn.InvokeFunc();
        }
        catch
        {
            return float.MaxValue; // Minerva not loaded or not answering: no warning
        }

        if (float.IsNaN(seconds))
            return float.MaxValue;

        uint actionId = 0;
        try
        {
            minervaRaidwideActionId ??= pluginInterface.GetIpcSubscriber<uint>("Minerva.Hints.NextRaidwideActionId");
            actionId = minervaRaidwideActionId.InvokeFunc();
        }
        catch
        {
            // Not published by this Minerva: the raidwide is read as coverable.
        }

        return Daedalus.Rotation.ArtemisCore.Helpers.ArtemisCooldownRules.CoverableRaidwideSeconds(Math.Max(0f, seconds), actionId);
    }

    /// <summary>Crucible window auto-visibility: open on entering a board, closed on leaving (Beastmaster setting).</summary>
    private void OnCrucibleTerritoryChanged(uint territory)
    {
        if (crucibleWindow == null || crucibleTracker == null)
            return;
        var onBoard = crucibleTracker.Index.BoardForTerritory(territory) != null;
        var docked = configuration.EdgeDockEnabled && configuration.EdgeDockCrucibleTab;
        crucibleWindow.IsOpen = onBoard && configuration.Beastmaster.CrucibleWindowAutoOpen && !docked;
    }

    /// <summary>Zone-in: broadcast our job and role.</summary>
    private void OnLanTerritoryChanged(uint territory)
    {
        var player = objectTable.LocalPlayer;
        if (player == null || coordinationBus == null)
            return;

        var jobId = player.ClassJob.RowId;
        coordinationBus.BroadcastRoleAssignment(new Daedalus.Services.Network.LanRolePayload
        {
            CharacterName = player.Name.TextValue,
            JobId = jobId,
            Role = JobRegistry.IsTank(jobId) ? "Tank" : JobRegistry.IsHealer(jobId) ? "Healer" : "DPS",
        });
    }

    private DateTime crucibleRanksSaveDueUtc = DateTime.MaxValue;

    /// <summary>
    /// Rank readings arrive a dozen at a time and each config save is a synchronous write on the framework
    /// thread, so they are batched into one save 1.5s after the last reading.
    /// </summary>
    private void QueueCrucibleRanksSave() => crucibleRanksSaveDueUtc = DateTime.UtcNow.AddSeconds(1.5);

    private void FlushCrucibleRanksSave(bool force = false)
    {
        if (crucibleRanksSaveDueUtc == DateTime.MaxValue || (!force && DateTime.UtcNow < crucibleRanksSaveDueUtc))
            return;
        crucibleRanksSaveDueUtc = DateTime.MaxValue;
        SaveConfiguration();
    }

    private void SaveConfiguration()
    {
        configuration.MainWindowVisible = mainWindow.IsOpen;
        mainWindow.RespectCloseHotkey = !configuration.PreventEscapeClose;
        pluginInterface.UiBuilder.DisableCutsceneUiHide = configuration.ShowDuringCutscenes;
        configuration.Analytics.AnalyticsWindowVisible = analyticsWindow.IsOpen;
        configuration.Training.TrainingWindowVisible = trainingWindow.IsOpen;
        configuration.Overlay.IsVisible = overlayWindow.IsOpen;
        dutyConfigurationService.Refresh();
        pluginInterface.SavePluginConfig(configuration);
    }

    private void DrawUI()
    {
        if (!clientState.IsLoggedIn)
            return;

        welcomeWindow.ShowIfNeeded();

        edgeDockWindow.IsOpen = configuration.EdgeDockEnabled && edgeDockWindow.AnyTab();

        windowSystem.Draw();
    }

    private void OpenConfigUI() => configWindow.Toggle();

    private void OpenMainUI() => mainWindow.Toggle();

    private void OpenDebugUI() => debugWindow.Toggle();

    private void OpenAnalyticsUI() => analyticsWindow.Toggle();

    private void OpenTrainingUI() => trainingWindow.Toggle();

    private void OpenChangelogUI() => changelogWindow.Toggle();

    private void OpenOverlayUI() => overlayWindow.Toggle();

    private void OpenControlUI() => controlWindow.Toggle();

    private void OpenNavControlUI() => navControlWindow.Toggle();

    private void OpenRaidUI() => raidWindow.Toggle();

    private void OpenMissingUI() => missingWindow.Toggle();

    /// <summary>Reset nearby striking dummies' enmity and say so in chat.</summary>
    private void ResetStrikingDummies()
    {
        var reset = strikingDummyReset?.Reset() ?? 0;
        chatGui.Print(reset == 0
            ? "Daedalus: no striking dummy within 50 yalms to reset."
            : $"Daedalus: reset {reset} striking dumm{(reset == 1 ? "y" : "ies")} - rotation paused until combat ends.");
    }

    private void OnCommand(string command, string args)
    {
        var trimmed = args.Trim().ToLowerInvariant();
        var spaceIdx = trimmed.IndexOf(' ');
        var subcommand = spaceIdx >= 0 ? trimmed[..spaceIdx] : trimmed;
        var subArg = spaceIdx >= 0 ? trimmed[(spaceIdx + 1)..].Trim() : string.Empty;

        switch (subcommand)
        {
            case "toggle":
                configuration.SetEnabledByUser(!configuration.Enabled);
                SaveConfiguration();
                DaedalusIpc.NotifyStateChanged(configuration.Enabled);
                var status = configuration.Enabled ? "enabled" : "disabled";
                chatGui.Print($"Daedalus {status}");
                log.Info($"Daedalus {status}");
                break;

            case "debug":
                debugWindow.Toggle();
                SaveConfiguration();
                break;

            // The way to the debug log for someone asked to send it: opens its folder with the file selected.
            case "log":
                chatGui.Print(debugLogService.RevealFile()
                    ? $"Daedalus: debug log is {debugLogService.FilePath}"
                    : "Daedalus: could not open the debug log folder.");
                break;

            case "hardcast":
                HandleHardcastCommand(subArg);
                break;

            // "/dae crucible record" writes down a run for the farming mode.
            case "crucible":
                if (subArg == "record")
                    chatGui.Print("Daedalus: " + (crucibleRecorder?.Toggle() ?? "the recorder is not available."));
                else if (subArg == "team")
                    crucibleTeamWindow?.Toggle();
                else if (subArg == "pause")
                {
                    Daedalus.Services.Beastmaster.CrucibleHints.AutomationPaused = !Daedalus.Services.Beastmaster.CrucibleHints.AutomationPaused;
                    chatGui.Print(Daedalus.Services.Beastmaster.CrucibleHints.AutomationPaused
                        ? "Daedalus: Crucible automation paused (autopilot, walker, loop, horns). /dae crucible pause again to resume."
                        : "Daedalus: Crucible automation resumed.");
                }
                else if (subArg == "result")
                    crucibleResultWindow.Toggle(); // the last run's points
                else
                    crucibleWindow?.Toggle();
                break;

            // End a practice fight: the game's "Reset Striking Dummy Enmity", for every dummy in range.
            case "dummy":
                ResetStrikingDummies();
                break;

            // The HUD's auto-open only runs on a territory change, so this is the way back after closing it
            // inside the zone. Works anywhere.
            case "occult":
                occultWindow.Toggle();
                break;

            // Dumps a job's action data from this client's sheets, for a job not yet on XIVAPI. With no argument
            // it reads the current job; "/dae dumpjob 43" reads any ClassJob, even before it is unlocked.
            case "dumpjob":
            {
                var dumpJobId = uint.TryParse(subArg, out var requested)
                    ? requested
                    : objectTable.LocalPlayer?.ClassJob.RowId ?? 0u;
                if (dumpJobId == 0)
                {
                    chatGui.Print("Daedalus: no job to dump (loading screen? try again in-world, or pass a ClassJob id).");
                    break;
                }

                var dumpName = dataManager.GetExcelSheet<Lumina.Excel.Sheets.ClassJob>()
                    ?.GetRowOrDefault(dumpJobId)?.Name.ExtractText() ?? $"Job {dumpJobId}";
                var dumpRows = jobActionDumpService.Collect(dumpJobId);
                log.Info("[dumpjob]" + System.Environment.NewLine + Daedalus.Services.Debug.JobActionDumpService.Format(dumpJobId, dumpName, dumpRows));
                chatGui.Print(dumpRows.Count == 0
                    ? $"Daedalus: no actions found for ClassJob {dumpJobId} ({dumpName}) - see /xllog."
                    : $"Daedalus: dumped {dumpRows.Count} {dumpName} action(s) to /xllog.");
                break;
            }

            // The familiar's skills live on the pet hotbar, not on any ClassJob, so dumpjob cannot see them. Its
            // instinctual skill carries one of the four affinities. Dump once per familiar.
            case "dumppet":
            {
                var petRows = jobActionDumpService.CollectPetBar();
                log.Info("[dumppet]" + System.Environment.NewLine
                    + Daedalus.Services.Debug.JobActionDumpService.Format(
                        Daedalus.Services.Debug.JobActionDumpService.PetBarPseudoJobId,
                        "Pet hotbar", petRows));
                chatGui.Print(petRows.Count == 0
                    ? "Daedalus: pet hotbar is empty — summon a familiar first. See /xllog."
                    : $"Daedalus: dumped {petRows.Count} pet action(s) to /xllog.");
                break;
            }

            default:
                mainWindow.Toggle();
                break;
        }
    }

    private void HandleHardcastCommand(string subArg)
    {
        var current = configuration.Resurrection.AllowHardcastRaise;
        bool newValue;

        switch (subArg)
        {
            case "on":
            case "enable":
            case "true":
                newValue = true;
                break;
            case "off":
            case "disable":
            case "false":
                newValue = false;
                break;
            case "":
            case "toggle":
                newValue = !current;
                break;
            default:
                chatGui.Print($"Usage: /daedalus hardcast [on|off|toggle]. Currently {(current ? "on" : "off")}.");
                return;
        }

        configuration.Resurrection.AllowHardcastRaise = newValue;
        SaveConfiguration();
        var state = newValue ? "enabled" : "disabled";
        chatGui.Print($"Daedalus hardcast raise {state}.");
        log.Info($"Hardcast raise {state}");
    }

    private const string AutoFaceTargetConfig = "AutoFaceTargetOnAction";

    /// <summary>
    /// Forces the game's "Auto-face Target when using an action" on while the rotation is enabled and restores
    /// the player's value when disabled or unloaded. Without it UseAction refuses facing-required weaponskills
    /// whenever the character is not facing the target.
    /// </summary>
    private void EnsureAutoFaceTarget()
    {
        try
        {
            if (!configuration.EffectiveEnabled)
            {
                // Restore the player's original value if we ever overrode it.
                if (_originalAutoFaceTarget.HasValue)
                {
                    gameConfig.UiControl.Set(AutoFaceTargetConfig, _originalAutoFaceTarget.Value);
                    _originalAutoFaceTarget = null;
                }
                return;
            }

            var current = gameConfig.UiControl.GetBool(AutoFaceTargetConfig);
            _originalAutoFaceTarget ??= current;

            // Off while a gaze is being cast so our actions do not turn the character into the boss.
            var desired = !(configuration.EnableLookAwaySafety
                            && PlayerSafetyHelper.IsLookAwayMechanicActive(objectTable));
            if (current != desired)
                gameConfig.UiControl.Set(AutoFaceTargetConfig, desired);
        }
        catch
        {
            // GameConfig can throw during zone transitions or before login; retry next frame.
        }
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        try
        {
            EnsureAutoFaceTarget();

            debugService.Update();

            potFateTracker.Update();
            // No-op unless a cycle is running; restores the starting job on every exit path, faults included.
            phantomBuffCycle.Tick();
            chestLedger.Update();
            deathReleaseWatch.Update();
#if DEBUG
            // Its toggle turns collection off without turning off auto-capture.
            gaugeScanWatcher?.Tick();
#endif

#if DEBUG
            // Weakness learning is dev-time gathering: Release never scans or writes, but still loads the
            // table so the element pickers work.
            elementalWeaknessLog.Update();
#endif

            // Before rotation execution, so movement gating is at most one frame old.
            movementArbiter.BeginFrame();

            // Drains the socket-thread inbox, sends the 2s heartbeat, ages the roster. Framework thread only;
            // the receive thread never touches game state.
            coordinationBus?.Update();
            limitBreakService.Update();
            levelSyncService.Update();
            if (coordinationBus != null)
                UpdateLanHealerDownDetector();

            // A disabled toon must not use items. Phoenix Down works without LAN; the bus only adds the claim.
            if (configuration.EffectiveEnabled)
            {
                phoenixDownService.Update(objectTable.LocalPlayer, partyList);
                etherService.Update(objectTable.LocalPlayer);
                deepDungeonPotionService.Update(objectTable.LocalPlayer);
                mechanicInteractService.Update(objectTable.LocalPlayer);
                dodgeSprintService.Update(objectTable.LocalPlayer);
                bossPullService.Update(objectTable.LocalPlayer);
                eurekaService.Update(objectTable.LocalPlayer,
                    objectTable.LocalPlayer is { } me && Daedalus.Data.JobRegistry.IsTank(me.ClassJob.RowId));
            }

            // After the bus pump so mode state is current. This runs before the EffectiveEnabled return
            // below, so it needs its own gate.
            if (configuration.EffectiveEnabled && strikingDummyReset?.Holding != true)
                partyTargetingCoordinator?.Tick();

            UpdateLocalTankSwapRole();

            shieldTrackingService.Update();

            timelineService.Update();

            // Before the rotation runs, so BurstHoldHelper sees the latest intent.
            modifierKeyService.Update();

            // Before performanceTracker and outside the dead-player gate, so sessions end when the player
            // dies mid-fight.
            {
                var lp = objectTable.LocalPlayer;
                if (lp != null)
                {
                    var inCombat = (lp.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
                    combatEventService.UpdateCombatState(inCombat);
                }
                else
                {
                    combatEventService.UpdateCombatState(false);
                }
            }

            performanceTracker.Update();

            dpsMeterService.Update();

            // Throttled internally; no-op off BLU.
            bluLoadoutService.Update();
            deathImmunityLedger.Update();
            UpdateBluAutoRoleLoadout();
            UpdateBluCoordination();

            countdownService.Update();
            UpdateCountdownPot();

            // Hardcast-raise movement hold: pause BMR AI steering while a raiser needs the toon still.
            // Edge-toggled; the hold is expiry-driven so it cannot stick.
            {
                var holdActive = Daedalus.Services.Positional.RaiseCastHold.Active;

                // The hold pauses BMR's dodging, so if the ground turns deadly under the caster, release
                // it and let the cast be interrupted.
                if (holdActive
                    && bossModSafetyService.IsAvailable
                    && objectTable.LocalPlayer is { } raiseHolder
                    && bossModSafetyService.QueryPositionSafety(raiseHolder.Position, 2f)
                        is Daedalus.Services.Positional.Navigation.PositionSafety.Unsafe
                        or Daedalus.Services.Positional.Navigation.PositionSafety.Imminent)
                {
                    Daedalus.Services.Positional.RaiseCastHold.Clear();
                    holdActive = false;
                    debugLogService.Log(Daedalus.Services.Debug.DebugLogCategory.Nav,
                        Daedalus.Services.Debug.DebugLogSeverity.Warning,
                        "Raise hold released — ground danger under the caster; letting BMR dodge (cast interrupts)");
                }

                if (configuration.BossHandling == Daedalus.Config.BossHandling.Minerva)
                {
                    // Minerva's hold is timed and re-asserted, not latched: ask every frame the raise wants
                    // stillness; asking for 0 releases it the frame the hold lapses.
                    if (holdActive)
                        minervaSafetyService.RequestHold(1d);
                    else if (_raiseHoldPaused)
                        minervaSafetyService.RequestHold(0d);
                    _raiseHoldPaused = holdActive;
                }
                else if (holdActive != _raiseHoldPaused)
                {
                    bmrAiConfigService.SetAiMovementPaused(holdActive);
                    _raiseHoldPaused = holdActive;
                }
            }

            // Mimicry window opens on switching to BLU (a manual close holds until the next switch) and
            // closes on leaving BLU.
            {
                var onBlu = objectTable.LocalPlayer?.ClassJob.RowId == JobRegistry.BlueMage;
                if (onBlu && !wasOnBlu && configuration.BlueMage.ShowMimicryWindowOnBlu)
                    bluMimicryWindow.IsOpen = true;
                else if (!onBlu && wasOnBlu)
                    bluMimicryWindow.IsOpen = false;
                wasOnBlu = onBlu;
            }

            trainingService.Update();

            realTimeCoachingService.Update();
            hintOverlay.HandleInput();

            if (!clientState.IsLoggedIn)
                return;

            var localPlayer = objectTable.LocalPlayer;
            if (localPlayer == null)
                return;

            // Tincture automation. Outside the Enabled gate so the latch stays correct when re-enabled
            // mid-fight, and outside the dead-player gate so combat entry after a wipe resets it.
            {
                var inCombatNow = (localPlayer.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
                consumableService.OnCombatStateChanged(inCombatNow);

                var (queuedId, queuedHostile) = ReadQueuedActionInfo();
                var castTargetHostile = false;
                if (localPlayer.IsCasting && localPlayer.CastTargetObjectId != 0)
                {
                    var castTargetObj = objectTable.SearchById(localPlayer.CastTargetObjectId);
                    castTargetHostile = castTargetObj is Dalamud.Game.ClientState.Objects.Types.IBattleNpc bn
                                        && bn.SubKind == Daedalus.Compat.BattleNpcKinds.Combatant;
                }

                pullIntentService.Update(
                    isPlayerCasting: localPlayer.IsCasting,
                    isCastTargetHostile: castTargetHostile,
                    queuedActionId: queuedId,
                    isQueuedActionHostile: queuedHostile,
                    isInCombat: inCombatNow,
                    utcNow: DateTime.UtcNow);
            }

            // Throttled internally. Must run before the enabled gate.
            foreach (var bridge in automationBridges)
                bridge.Update();
            questionableIpc.Update();
            castMovementHoldService.Update();

            // A disabled toon must not keep targeting or roaming; a farm run resumes on re-enable.
            if (configuration.EffectiveEnabled)
                farmModeService.Update();

            // Automation never fights a training dummy: drop the target and end the override, leaving the
            // master switch alone. Odysseus is the exception: job quests send it to a dummy (TrainingDummyPolicy).
            if (configuration.ExternalCombatOverride
                && targetManager.Target is IBattleChara autoTarget
                && RsrCompatIpc.IsTrainingDummy(autoTarget.NameId)
                && !Daedalus.Services.Combat.TrainingDummyPolicy.AutomationMayFight(configuration.ExternalCombatOverrideSource))
            {
                targetManager.Target = null;
                configuration.ExternalCombatOverride = false;
                chatGui.Print("Daedalus: training dummy targeted during automated combat — target dropped, rotation stopped.");
                log.Warning("External-combat override aborted: training dummy (NameId {0}) was targeted.", autoTarget.NameId);
            }

            // A hard target the boss engine forbids (a reflect, an invulnerable phase) still takes auto-attacks even
            // though every action skips it: swap it, or drop it until the engine lets it be hit again.
            if (targetingService.GuardForbiddenHardTarget(
                    configuration.EffectiveEnabled ? objectTable.LocalPlayer : null,
                    condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat]) is { } forbiddenLine)
                log.Info($"Targeting: {forbiddenLine}");

            // A hard-target change no Daedalus writer registered is the user clicking: movement pulses hold for
            // the grace window. Observed every frame, even disabled, so re-enable never triggers on a stale diff.
            Daedalus.Services.Targeting.ManualControlGrace.NoteFrame(targetManager.Target?.GameObjectId ?? 0);

            // Which Crucible board and enemy, before any gate: the window shows it with the rotation off too, and
            // Artemis reads it this frame for Snarl / Challenge.
            crucibleTracker?.Update(clientState.TerritoryType, objectTable.LocalPlayer, targetManager.Target, objectTable);
            crucibleRecorder?.AutoRecord(
                configuration.Beastmaster.CrucibleAutoRecordLegendary
                && Daedalus.Data.CrucibleLoopRules.IsOneShot(configuration.Beastmaster.CrucibleGoal),
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard);
            crucibleRecorder?.Update(clientState.TerritoryType, condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat],
                objectTable.LocalPlayer, objectTable);
            var crucibleRunning = !Daedalus.Services.Beastmaster.CrucibleHints.AutomationPaused;
            crucibleHornSetter?.Update(
                crucibleRunning
                && Daedalus.Data.CrucibleHornPlan.ShouldSetHorns(configuration.Beastmaster.AutoCrucibleHorns, configuration.ExternalCombatOverrideSource),
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.Board);
            crucibleRosterLoader?.Update();
            crucibleRunLedger?.Update(Daedalus.Services.Beastmaster.CrucibleTracker.Current);
            crucibleResultWatcher.Update();
            crucibleBonusWatcher?.Update(
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.Board, objectTable.LocalPlayer, objectTable);
            FlushCrucibleRanksSave();
            Daedalus.Services.Combat.FightInvulnerabilityHint.SecondsUntilWanted = ReadSecondsUntilInvulnerability();
            Daedalus.Services.Combat.FightTankbusterHint.SecondsUntil = ReadSecondsUntilTankbusterOnMe();
            Daedalus.Services.Combat.FightTankbusterHint.CooldownsOnCall = ReadTankCooldownsOnCall();
            Daedalus.Services.Combat.FightRaidwideHint.SecondsUntil = ReadSecondsUntilRaidwide();
            Daedalus.Services.Beastmaster.CrucibleHints.SecondsUntilTankbuster =
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard ? ReadSecondsUntilTankbuster() : float.MaxValue;
            Daedalus.Services.Beastmaster.CrucibleHints.Degree = Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard
                ? System.Math.Max(0, Daedalus.Services.Beastmaster.CrucibleLoop.SelectedDegree() ?? 0)
                : 0;
            Daedalus.Data.CrucibleDegreeTeams.Active = configuration.Beastmaster.CrucibleDegreePlan;
            Daedalus.Services.Beastmaster.CrucibleHints.SecondsUntilRaidwide =
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard ? ReadSecondsUntilCoverableRaidwide() : float.MaxValue;
            Daedalus.Services.Beastmaster.CrucibleHints.TargetsToInterrupt =
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard ? ReadTargetsToInterrupt() : [];
            crucibleBestiaryScanner?.Update();
            var thirdDegreeRun = configuration.Beastmaster.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.ThirdDegree;
            crucibleAutoPilot?.Update(
                crucibleRunning && configuration.Beastmaster.CrucibleAutoPilot
                && Daedalus.Data.CrucibleHornPlan.ShouldSetHorns(configuration.Beastmaster.AutoCrucibleHorns, configuration.ExternalCombatOverrideSource),
                Daedalus.Services.Beastmaster.CrucibleTracker.Current.Board, crucibleHornSetter,
                // Third Degree takes and uses everything: survival is the only goal.
                configuration.Beastmaster.CrucibleLootTakeItems || thirdDegreeRun,
                objectTable.LocalPlayer is { MaxHp: > 0 } self ? (float)self.CurrentHp / self.MaxHp : 1f,
                configuration.Beastmaster.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.Legendary,
                // Legendary takes potions too (holding is free) but drinks only as a last resort.
                configuration.Beastmaster.CrucibleLootTakePotions || thirdDegreeRun,
                configuration.Beastmaster.CrucibleUsePotions || thirdDegreeRun,
                targetManager.Target is Dalamud.Game.ClientState.Objects.Types.IBattleChara { MaxHp: > 0 } foe
                    ? (float)foe.CurrentHp / foe.MaxHp
                    : null);
            if (crucibleWalker != null && crucibleIsCaptured != null)
            {
                var busy = condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat]
                           || condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.Casting]
                           || condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.BetweenAreas]
                           || condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.BetweenAreas51]
                           || condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.OccupiedInEvent]
                           || condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.OccupiedInCutSceneEvent]
                           || condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.OccupiedInQuestEvent];
                crucibleWalker.Update(
                    crucibleRunning && configuration.Beastmaster.CrucibleAutoPilot && configuration.Beastmaster.CrucibleWalkBoard,
                    Daedalus.Services.Beastmaster.CrucibleTracker.Current.Board, objectTable.LocalPlayer, busy, crucibleIsCaptured,
                    configuration.Beastmaster.CrucibleGoal == Daedalus.Data.CrucibleTeamGoal.Legendary);
            }

            if (crucibleLoop != null && crucibleRosterFor != null)
            {
                // Legendary and Third Degree are one attempt: never more than the run Start run begins. Only what the
                // loop itself changes is saved, so looking at a one-shot goal never rewrites the saved count.
                var runsPassed = Daedalus.Data.CrucibleLoopRules.RunsLeft(
                    configuration.Beastmaster.CrucibleGoal, configuration.Beastmaster.CrucibleLoopRuns);
                var runsLeft = runsPassed;
                crucibleLoop.Update(
                    crucibleRunning && configuration.Beastmaster.CrucibleAutoPilot, ref runsLeft, Daedalus.Services.Beastmaster.CrucibleTracker.Current.Board,
                    objectTable.LocalPlayer, objectTable, condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat],
                    crucibleRosterFor, crucibleRosterLoader,
                    Daedalus.Data.CrucibleLoopRules.EnteredDegree(configuration.Beastmaster.CrucibleGoal, configuration.Beastmaster.CrucibleDegree),
                    configuration.Beastmaster is { CrucibleLoopUntilMaxRank: true, CrucibleGoal: Daedalus.Data.CrucibleTeamGoal.Level }
                    && crucibleIsCaptured is { } isCaptured
                        ? () => Daedalus.Data.CrucibleLoopRules.LevelingFinished(
                            Daedalus.Data.BstFamiliars.All.Select(b => b.BestiaryNo).Where(isCaptured).ToList(),
                            no => configuration.Beastmaster.CrucibleRanks.TryGetValue(no, out var rank) ? rank : null)
                        : null,
                    configuration.Beastmaster.CrucibleFoodItemId);
                if (runsLeft != runsPassed)
                {
                    configuration.Beastmaster.CrucibleLoopRuns = runsLeft;
                    SaveConfiguration();
                }
            }
            // Docked, the Team tab shows it instead and the floating window does not open by itself.
            crucibleTeamWindow?.Follow(configuration.Beastmaster.CrucibleTeamPickerAutoOpen
                                       && !(configuration.EdgeDockEnabled && configuration.EdgeDockCrucibleTab)
                                       && Daedalus.Services.Beastmaster.CrucibleHornSetter.BoardScreensOpen());

            // After "End dummy fight" the rotation sits out until combat has ended: while the combat flag
            // lingers it would pick the dummy back up and pull it again.
            strikingDummyReset?.Update(condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat]);
            if (strikingDummyReset?.Holding == true)
                return;

            if (!configuration.EffectiveEnabled)
                return;

            if (localPlayer.CurrentHp == 0)
            {
                // Arms the revive hold from the last frame down, so the first frame back up is already held.
                Daedalus.Services.Combat.ReviveGrace.NoteDead(configuration.ReviveHoldMinSeconds, configuration.ReviveHoldSeconds);
                return;
            }

            partyCoordinationService?.Update(
                localPlayer.EntityId,
                localPlayer.ClassJob.RowId,
                configuration.EffectiveEnabled);

            gapCloserSafetyService.Update(localPlayer, targetManager.Target as IBattleChara);

            // Lazy enumeration; the service throttles to about 1 Hz.
            timeToKillService.Update(
                objectTable.OfType<IBattleChara>()
                    .Where(o => o.ObjectKind == Dalamud.Game.ClientState.Objects.Enums.ObjectKind.BattleNpc));

            var jobId = localPlayer.ClassJob.RowId;
            if (!rotationManager.UpdateActiveRotation(jobId))
                return;

            rotationManager.Execute(localPlayer);

            UpdateBmrAiConfig(jobId);
        }
        catch (Exception ex)
        {
            log.Error(ex, "Error in OnFrameworkUpdate");
        }
    }

    /// <summary>
    /// Removes Aetheric Mimicry by casting it with no target, which strips the buff; status-off does not
    /// remove it. Returns whether the cast was submitted.
    /// </summary>
    private bool TryRemoveMimicryByTargetlessCast()
    {
        var previousTarget = targetManager.Target;
        try
        {
            targetManager.Target = null;
            var submitted = actionService.ExecuteGcd(Daedalus.Data.BLUActions.AethericMimicry, 0xE0000000);
            log.Information($"[BLU] Targetless Aetheric Mimicry cast (buff removal): submitted={submitted}");
            return submitted;
        }
        catch (Exception ex)
        {
            log.Warning(ex, "[BLU] Targetless mimicry removal cast failed");
            return false;
        }
        finally
        {
            // Restore after submit: the cast took its empty target at submit time.
            if (previousTarget != null)
                Daedalus.Services.Targeting.ManualControlGrace.RecordOwnWrite(previousTarget.GameObjectId);
            targetManager.Target = previousTarget;
        }
    }

    // Last BLU role seen. Null until the first BLU frame, so only an actual role change triggers an apply.
    private Daedalus.Config.DPS.BluRole? bluObservedRole;

    /// <summary>
    /// When the BLU role changes and <c>AutoApplyRoleLoadout</c> is on, loads the Blue Academy set for the new
    /// role (learned spells only). Held in combat, in a duty or while casting, and retried once clear.
    /// </summary>
    private void UpdateBluAutoRoleLoadout()
    {
        var lp = objectTable.LocalPlayer;
        if (lp == null || lp.ClassJob.RowId != JobRegistry.BlueMage) return;

        var role = configuration.BlueMage.Role;
        if (bluObservedRole == null) { bluObservedRole = role; return; }
        if (bluObservedRole == role) return;

        if (!configuration.BlueMage.AutoApplyRoleLoadout)
        {
            bluObservedRole = role; // feature off: just track
            return;
        }

        var inCombat = (lp.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;
        if (inCombat || Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.IsInInstancedDuty() || lp.IsCasting)
            return;

        if (bluLoadoutService.IsApplyPending) return; // one handshake at a time

        var loadout = BluLoadoutComposer.ForRole(role);
        var slots = BluLoadoutComposer.Compose(loadout, id => actionService.IsActionLearned(id));

        // Cancels Aetheric Mimicry first (the game refuses set changes while it is up), then applies; the
        // rotation recasts mimicry after.
        bluLoadoutService.RequestApplyLoadout(slots);
        log.Information($"[BLU] Role changed to {role} — applying the {loadout.Name} loadout");

        bluObservedRole = role; // one attempt per role change, success or not
    }

    /// <summary>
    /// Manages BossMod Reborn's AI movement config by role, fed with the active melee rotation's next
    /// positional. No-op when disabled or BMR is not loaded.
    /// </summary>
    private void UpdateBmrAiConfig(uint jobId)
    {
        PositionalType? requiredPositional = null;
        PositionalType? anticipatedPositional = null;
        var boundaryCamping = false;
        if (rotationManager.ActiveRotation is Daedalus.Rotation.Common.IHasPositionals hp)
        {
            requiredPositional = hp.Positionals.RequiredPositional;
            anticipatedPositional = hp.AnticipatedPositional;
            boundaryCamping = hp.Positionals.BoundaryCampingActive;
        }

        // Minerva is asked for the side per frame and the request expires, so a rotation that stops asking
        // stops steering. The anticipated side comes first: RequiredPositional says nothing during Meikyo
        // Shisui or on Hakaze.
        if (configuration.BossHandling == Daedalus.Config.BossHandling.Minerva
            && (anticipatedPositional ?? requiredPositional) is { } side
            && condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat]
            && !Daedalus.Services.Targeting.ManualControlGrace.IsActive)
        {
            // Minerva's mask: Flank 2, Rear 4, both when Daedalus camps the boundary and owns the angle.
            var mask = boundaryCamping ? 6
                : side == PositionalType.Rear ? 4
                : side == PositionalType.Flank ? 2
                : 0;
            if (mask != 0)
                minervaSafetyService.RequestPositional(mask, 2.5d);
        }

        bmrAiConfigService.Update(new BmrAiConfigService.Request(
            Enabled: configuration.Nav.AutoManageBmrAi,
            JobId: jobId,
            RequiredPositional: requiredPositional,
            RangedStandDistance: configuration.Nav.BmrRangedStandDistance,
            RangedMinDistance: configuration.Nav.BmrRangedMinDistance,
            BoundaryCampingActive: boundaryCamping,
            ForbiddenZonesLive: bossModSafetyService.ForbiddenZonesCount > 0,
            InCombat: condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.InCombat]));
    }

    /// <summary>Queued action id and whether it can target hostiles; (null, false) when nothing is queued.</summary>
    private unsafe (uint? queuedId, bool queuedHostile) ReadQueuedActionInfo()
    {
        var am = Daedalus.Services.SafeGameAccess.GetActionManager(errorMetricsService);
        if (am == null) return (null, false);

        var queuedId = am->QueuedActionId;
        if (queuedId == 0) return (null, false);

        var sheet = dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>();
        if (sheet is null) return (queuedId, false);

        var rowOpt = sheet.GetRowOrDefault(queuedId);
        if (!rowOpt.HasValue) return (queuedId, false);

        return (queuedId, rowOpt.Value.CanTargetHostile);
    }

    /// <summary>
    /// Logs every client error toast next to the [Action] refusal stream: a toast with a Daedalus refusal
    /// line within a frame was our press, one standing alone was another plugin's.
    /// </summary>
    private void OnErrorToast(ref Dalamud.Game.Text.SeStringHandling.SeString message, ref bool isHandled)
    {
        var text = message.TextValue;
        if (string.IsNullOrEmpty(text))
            return;
        debugLogService.Log(Daedalus.Services.Debug.DebugLogCategory.Action,
            Daedalus.Services.Debug.DebugLogSeverity.Info,
            $"error toast: \"{text}\"");
    }

    private static unsafe void CancelCurrentCast()
        => FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance()->Hotbar.CancelCast();

    public void Dispose()
    {
        HealingCalculator.SaveCalibration(configuration.Calibration);
        pluginInterface.SavePluginConfig(configuration);
#if DEBUG
        elementalWeaknessLog.Save();
        gaugeScanWatcher?.Dispose();
#endif
        beastCaptureLedger.Save();
        Daedalus.Services.Occult.DoomTopOffWatch.OnLocalRequest = null;

        // Static hooks must not survive a plugin reload with dead captures.
        Daedalus.Rotation.Common.Helpers.TrustPartyRoleHelper.DesignatedOffTankNameSource = null;
        Daedalus.Rotation.Common.Helpers.TankSwapDebuffWatch.Shutdown();
        Daedalus.Rotation.Common.Helpers.MechanicCastGate.CastSpotSafety = null;
        Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.ExternalLookAway = null;
        Daedalus.Rotation.Common.Helpers.PlayerSafetyHelper.ExternalStandStill = null;

        if (_originalAutoFaceTarget.HasValue)
        {
            try { gameConfig.UiControl.Set(AutoFaceTargetConfig, _originalAutoFaceTarget.Value); }
            catch { /* game shutting down */ }
            _originalAutoFaceTarget = null;
        }

        framework.Update -= OnFrameworkUpdate;
        toastGui.ErrorToast -= OnErrorToast;
        clientState.TerritoryChanged -= OnOccultTerritoryChanged;
        clientState.TerritoryChanged -= OnCrucibleTerritoryChanged;
        crucibleRecorder?.Dispose();

        if (lanCoordinator != null)
        {
            clientState.TerritoryChanged -= OnLanTerritoryChanged;
            coordinationBus?.Dispose();
            lanCoordinator.Dispose();
        }
        clientState.TerritoryChanged -= OnTerritoryChanged;
        combatEventService.OnAbilityUsed -= this.onAbilityUsedHandler;
        performanceTracker.OnSessionCompleted -= this.onSessionCompletedHandler;
        commandManager.RemoveHandler(CommandName);
        commandManager.RemoveHandler(CommandAlias);

        pluginInterface.UiBuilder.Draw -= DrawUI;
        pluginInterface.UiBuilder.OpenConfigUi -= OpenConfigUI;
        pluginInterface.UiBuilder.OpenMainUi -= OpenMainUI;

        actionFeedWindow.Dispose();
        lanPartyWindow?.Dispose();
        windowSystem.RemoveAllWindows();
        dockLayout.Dispose();
        DaedalusIpc.Dispose();
        lanRosterIpc.Dispose();
        pluginRelayIpc.Dispose();
        rsrCompatIpc.Dispose();
        foreach (var bridge in automationBridges)
            bridge.Dispose();
        questionableIpc.Dispose();
        castMovementHoldService.Dispose();
        farmModeService.Dispose();
        garlandDropSource.Dispose();
        partyCoordinationIpc?.Dispose();
        fflogsService?.Dispose();
        updateCheckerService.Dispose();

        rotationManager.Dispose();

        // Subscribers of CombatEventService go before the container disposes it.
        dotTrackingService.Dispose();
        healingIntakeService.Dispose();

        serviceContainer?.Dispose();

        performanceTracker.Dispose();
        treasuresightLog.Dispose();
        eurekaService.Dispose();
        dpsMeterService.Dispose();
        drawingService.Dispose();
        localization.Dispose();
    }
}

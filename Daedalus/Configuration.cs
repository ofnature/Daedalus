using System;
using Dalamud.Configuration;
using Daedalus.Config;
using Daedalus.Config.DPS;
using Daedalus.Services.Targeting;

namespace Daedalus;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 7;

    // Runtime state
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Transient combat override driven by external automation plugins: Questionable through the
    /// RSR-compat IPC (<c>RotationSolverReborn.ChangeOperatingMode</c>, on at kill-step start / off
    /// at fight end), Henchman through the <c>Henchman.IsBusy</c> poll, AutoDuty through
    /// <c>AutoDuty.IsStopped</c>, and Theseus through <c>Theseus.IsBusy</c>. Never persisted — a
    /// crash mid-task must not leave the rotation
    /// permanently enabled, and the user's master switch stays untouched.
    /// Backed by process-wide state, NOT instance state: rotations run on a snapshot copy of this
    /// object (<see cref="Services.Content.DutyConfigurationService.RotationConfiguration"/>) that
    /// only refreshes on zone/settings changes — an instance flag written by the IPC bridges on the
    /// saved config would never reach the rotation mid-task.
    /// </summary>
    [Newtonsoft.Json.JsonIgnore]
    public bool ExternalCombatOverride
    {
        get => ExternalCombatOverrideState.Active && !AutomationSuppressedByDisable;
        set => ExternalCombatOverrideState.Active = value;
    }

    /// <summary>
    /// The user explicitly turned the master switch OFF — automation bridges may not
    /// drive combat until the user turns it back ON. Persisted (survives restarts) and
    /// NOT session-scoped: Questionable releases/reacquires the override per mob, so any
    /// per-session suppression silently expires between kills (v0.1.44 field report:
    /// a disabled GNB kept pulling quest mobs). Fresh installs default false, so the
    /// zero-setup automation contract (never-touched toggle ⇒ automation just works)
    /// is preserved.
    /// </summary>
    public bool AutomationSuppressedByDisable { get; set; }

    /// <summary>
    /// The user explicitly flipped the master switch (main window, overlay, config,
    /// welcome, /daedalus toggle, IPC). Disable always stops the rotation — including
    /// automation-driven combat — until the user re-enables. Never set
    /// <see cref="Enabled"/> directly from UI/IPC.
    /// </summary>
    public void SetEnabledByUser(bool enabled)
    {
        Enabled = enabled;
        AutomationSuppressedByDisable = !enabled;
    }

    /// <summary>Rotation runs when the user's master switch OR the external-combat IPC override is on.</summary>
    [Newtonsoft.Json.JsonIgnore]
    public bool EffectiveEnabled => Enabled || ExternalCombatOverride;

    /// <summary>Automation plugin currently holding the override ("Henchman", "AutoDuty", "Quest"); "" when none.</summary>
    [Newtonsoft.Json.JsonIgnore]
    public string ExternalCombatOverrideSource =>
        ExternalCombatOverrideState.Active ? ExternalCombatOverrideState.Source : "";

    public bool MainWindowVisible { get; set; } = true;

    /// <summary>
    /// Whether the Debug window is open — gates all per-frame debug-state syncing in the rotations.
    /// Backed by process-wide state for the same reason as <see cref="ExternalCombatOverride"/>:
    /// rotations run on a snapshot COPY of this object, so an instance flag set by the window
    /// mid-duty never reached them — the Debug window read factory defaults ("Idle"/"None"/0)
    /// until the next zone or settings refresh happened to recapture the flag.
    /// </summary>
    [Newtonsoft.Json.JsonIgnore]
    public bool IsDebugWindowOpen
    {
        get => DebugWindowOpenState.IsOpen;
        set => DebugWindowOpenState.IsOpen = value;
    }

    /// <summary>
    /// When true, pressing Escape will not close the Daedalus main window.
    /// </summary>
    public bool PreventEscapeClose { get; set; } = false;

    /// <summary>
    /// Pin a "Daedalus" tab to the edge of the screen that pops the main window's controls out while pointed
    /// at (click it to keep them out). Off by default — it is a trial, and it changes where the main window
    /// lives. The ordinary window still opens with /daedalus.
    /// </summary>
    public bool EdgeDockEnabled { get; set; } = false;

    /// <summary>
    /// The v0.1.100 "Right edge" setting, replaced by <see cref="EdgeDockMainEdge"/>. Kept only so a saved
    /// true is carried over once at load (<see cref="MigrateEdgeDock"/>), then cleared.
    /// </summary>
    public bool EdgeDockRightSide { get; set; } = false;

    /// <summary>Which screen edge the edge dock's Daedalus tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockMainEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Which screen edge the edge dock's Occult tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockOccultEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Where along its edge the Daedalus tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockMainAlong { get; set; } = 0.5f;

    /// <summary>Where along its edge the Occult tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockOccultAlong { get; set; } = 0.5f;

    /// <summary>
    /// Add a "Party" tab to the edge dock that pops out the Party Coordination window, while the LAN
    /// coordinator is on.
    /// </summary>
    public bool EdgeDockPartyTab { get; set; } = false;

    /// <summary>Which screen edge the edge dock's Party tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockPartyEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Where along its edge the Party tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockPartyAlong { get; set; } = 0.5f;

    /// <summary>Add a "Crucible" tab to the edge dock while on a Crucible board, popping out the Crucible window.</summary>
    public bool EdgeDockCrucibleTab { get; set; } = false;

    /// <summary>Which screen edge the edge dock's Crucible tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockCrucibleEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Where along its edge the Crucible tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockCrucibleAlong { get; set; } = 0.5f;

    /// <summary>Add a "Eureka" tab to the edge dock while in Eureka: the readout, Magia Board, level guard and Logos toggles.</summary>
    public bool EdgeDockEurekaTab { get; set; } = true;

    /// <summary>Which screen edge the edge dock's Eureka tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockEurekaEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Where along its edge the Eureka tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockEurekaAlong { get; set; } = 0.5f;

    /// <summary>Add a "Parser" tab to the edge dock that pops out the Parser (the DPS meter).</summary>
    public bool EdgeDockParserTab { get; set; } = false;

    /// <summary>Which screen edge the edge dock's Parser tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockParserEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Where along its edge the Parser tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockParserAlong { get; set; } = 0.5f;

    /// <summary>
    /// Add a "Control" tab to the edge dock that pops out the Control window's quick toggles (auto movement,
    /// manual targeting, the tank options). On by default: it only shows once the edge dock itself is on.
    /// </summary>
    public bool EdgeDockControlTab { get; set; } = true;

    /// <summary>Which screen edge the edge dock's Control tab is pinned to. Dragging the tab changes it.</summary>
    public Daedalus.Windows.Dock.DockEdge EdgeDockControlEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Where along its edge the Control tab sits: its centre as a fraction of the edge (0.5 = the middle).</summary>
    public float EdgeDockControlAlong { get; set; } = 0.5f;

    /// <summary>Every tab back to the left edge, in the middle.</summary>
    public void ResetEdgeDockPlacement()
    {
        EdgeDockMainEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockOccultEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockPartyEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockCrucibleEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockEurekaEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockParserEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockControlEdge = Daedalus.Windows.Dock.DockEdge.Left;
        EdgeDockMainAlong = 0.5f;
        EdgeDockOccultAlong = 0.5f;
        EdgeDockPartyAlong = 0.5f;
        EdgeDockCrucibleAlong = 0.5f;
        EdgeDockEurekaAlong = 0.5f;
        EdgeDockParserAlong = 0.5f;
        EdgeDockControlAlong = 0.5f;
    }

    /// <summary>Carries the old Right edge setting over to <see cref="EdgeDockMainEdge"/>. True if it changed anything.</summary>
    public bool MigrateEdgeDock()
    {
        if (!EdgeDockRightSide)
            return false;

        EdgeDockMainEdge = Daedalus.Windows.Dock.DockEdge.Right;
        EdgeDockRightSide = false;
        return true;
    }

    /// <summary>
    /// Add an "Occult" tab to the edge dock while in Occult Crescent, popping out the Occult HUD. While it is
    /// on, the floating HUD no longer opens by itself on zone-in.
    /// </summary>
    public bool EdgeDockOccultTab { get; set; } = false;

    /// <summary>
    /// When true, Daedalus windows remain visible during in-game cutscenes.
    /// Default false (windows hide during cutscenes).
    /// </summary>
    public bool ShowDuringCutscenes { get; set; } = false;

    // Community
    public bool HasSeenWelcome { get; set; } = false;

    /// <summary>
    /// Optional language override. When set, uses this language instead of the game client language.
    /// Valid values: "en", "ja", "de", "fr", "zh", "tw", "ko", "es", "pt", "ru"
    /// Empty string or null means use game client language.
    /// </summary>
    public string LanguageOverride { get; set; } = string.Empty;

    /// <summary>
    /// When true, automatically applies dungeon/raid/trial tuning based on the current zone.
    /// Does not modify saved settings; rotations use a runtime overlay snapshot.
    /// </summary>
    public bool EnableAutoDutyConfig { get; set; } = true;

    /// <summary>
    /// Master kill-switch for all vNav-driven auto movement (positional reposition to flank/rear,
    /// burst melee approach, etc.). When false, no job will path the character around. Movement is
    /// also automatically suppressed when solo (no party), regardless of this flag. Default true.
    /// </summary>
    public bool EnableAutoMovement { get; set; } = true;

    /// <summary>
    /// For all melee jobs: when hugging the target, step straight back out to the outer melee edge
    /// ("max melee"). Pure range-keeping — not the run-around-the-mob positional dance — so unlike
    /// positional/burst movement it also runs solo (gated only by <see cref="EnableAutoMovement"/>).
    /// Default true.
    /// </summary>
    public bool MaintainMaxMelee { get; set; } = true;

    /// <summary>
    /// Global navigation / vNav tuning (vNav Flex grace band, solo lock, debug rings, tank stubs),
    /// surfaced in the Nav Control window. Not per-job.
    /// </summary>
    public NavConfig Nav { get; set; } = new();

    /// <summary>
    /// Which plugin handles boss mechanics. Defaults to <see cref="Config.BossHandling.BossMod"/>
    /// so every existing install keeps the behaviour it already has.
    /// <para>
    /// This gates the IPC, not just a label: with Minerva selected Daedalus stops calling BossMod
    /// entirely — including the AI-movement preset it otherwise manages — because two mechanics
    /// engines steering one character undo each other.
    /// </para>
    /// </summary>
    public Config.BossHandling BossHandling { get; set; } = Config.BossHandling.BossMod;

    /// <summary>
    /// Which plugin Daedalus polls for "is something moving the character right now". Follows
    /// <see cref="BossHandling"/> by default; see <see cref="Config.MovementPolling"/>.
    /// </summary>
    public Config.MovementPolling MovementPolling { get; set; } = Config.MovementPolling.MechanicsEngine;

    /// <summary>
    /// The currently active configuration preset.
    /// Set to Custom when user modifies individual settings after applying a preset.
    /// </summary>
    public ConfigurationPreset ActivePreset { get; set; } = ConfigurationPreset.Custom;

    // General behavior
    /// <summary>
    /// How long to wait after movement stops before casting (in seconds).
    /// Higher values = more conservative (safer), lower = more aggressive (faster DPS).
    /// Valid range: 0.0 to 2.0 seconds.
    /// </summary>
    private float _movementTolerance = 0.1f;
    public float MovementTolerance
    {
        get => _movementTolerance;
        set => _movementTolerance = Math.Clamp(value, 0.0f, 2.0f);
    }

    /// <summary>
    /// When true, Daedalus will start executing the rotation when auto-attack is active
    /// on the target, even before the InCombat flag is set.
    /// </summary>
    public bool EnableOnAutoAttack { get; set; } = false;

    /// <summary>
    /// When true, treat the rotation as in-combat while any party member or Trust ally
    /// is fighting, even before the local player has the InCombat flag.
    /// Pair with Tank Assist targeting for automatic assist on the pull.
    /// </summary>
    public bool EnableOnPartyInCombat { get; set; } = true;

    /// <summary>
    /// How long, at most, to hold actions after being raised while the post-raise invulnerability is
    /// still up, in seconds.
    /// <para>
    /// Transcendent makes the character immune for 10s <b>until it acts</b>. A character raised into a
    /// mechanic used to attack on the very next frame, which spent that immunity instantly and let the
    /// AoE kill it where it stood. Holding actions keeps the immunity while Minerva/BossMod walk the
    /// character clear — movement does not break it, and only Daedalus waits.
    /// </para>
    /// <para>
    /// Only an upper bound. The hold ends as soon as the character reads clear — still, unsteered, on
    /// safe ground — and the buff ending releases it too, so this caps the case where neither happens.
    /// 0 disables the hold entirely.
    /// </para>
    /// </summary>
    public float ReviveHoldSeconds { get; set; } = 10f;

    /// <summary>
    /// How long, at least, to wait after standing up before attacking, in seconds — however clear things
    /// look. Time for the dodge to start and for a healer to act while the character is still immune.
    /// Never longer than <see cref="ReviveHoldSeconds"/>.
    /// </summary>
    public float ReviveHoldMinSeconds { get; set; } = 2f;

    /// <summary>
    /// Suppress the forced auto-face setting while a nearby enemy is casting a look-away/gaze action
    /// (<see cref="Daedalus.Data.FFXIVConstants.GazeCastActionIds"/>), so the bot's casts don't turn the
    /// character into the gaze. Default true. (Gaze action list is curated/seeded as encountered.)
    /// </summary>
    public bool EnableLookAwaySafety { get; set; } = true;

    // Master category toggles
    public bool EnableHealing { get; set; } = true;
    public bool EnableDamage { get; set; } = true;
    public bool EnableDoT { get; set; } = true;

    // Nested configuration groups
    public HealingConfig Healing { get; set; } = new();
    public TimelineConfig Timeline { get; set; } = new();
    public DamageConfig Damage { get; set; } = new();
    public DotConfig Dot { get; set; } = new();
    public DefensiveConfig Defensive { get; set; } = new();
    public BuffConfig Buffs { get; set; } = new();
    public ResurrectionConfig Resurrection { get; set; } = new();
    public TargetingConfig Targeting { get; set; } = new();
    public RaidConfig Raid { get; set; } = new();
    public RoleActionConfig RoleActions { get; set; } = new();
    public DebugConfig Debug { get; set; } = new();
    public CalibrationConfig Calibration { get; set; } = new();
    public AnalyticsConfig Analytics { get; set; } = new();
    public FFlogsConfig FFLogs { get; set; } = new();
    public TrainingConfig Training { get; set; } = new();
    public OverlayConfig Overlay { get; set; } = new();
    public ParserConfig Parser { get; set; } = new();
    public ActionFeedConfig ActionFeed { get; set; } = new();
    public DrawHelperConfig DrawHelper { get; set; } = new();
    public InputConfig Input { get; set; } = new();

    // Job-specific configuration - Healers
    public HealerSharedConfig HealerShared { get; set; } = new();
    public ScholarConfig Scholar { get; set; } = new();

    /// <summary>Farm mode (kill mobs at spots until X of an item is in the bag). See docs/farm-mode.md.</summary>
    public FarmConfig Farm { get; set; } = new();
    public AstrologianConfig Astrologian { get; set; } = new();
    public SageConfig Sage { get; set; } = new();

    // Party coordination (multi-Daedalus IPC)
    public PartyCoordinationConfig PartyCoordination { get; set; } = new();

    // Consumable automation (combat tinctures)
    public ConsumablesConfig Consumables { get; set; } = new();

    // Occult Crescent phantom actions
    public PhantomConfig Occult { get; set; } = new();

    // Variant dungeon duty actions
    public VariantConfig Variant { get; set; } = new();

    // Bozja Lost Actions
    public BozjaConfig Bozja { get; set; } = new();

    // Eureka: Logos Actions, the Magia Board, the elemental level guard
    public EurekaConfig Eureka { get; set; } = new();

    // Role-specific configuration - Tanks
    public TankConfig Tank { get; set; } = new();

    // Job-specific configuration - Melee DPS
    public MeleeSharedConfig MeleeShared { get; set; } = new();
    public DragoonConfig Dragoon { get; set; } = new();
    public NinjaConfig Ninja { get; set; } = new();
    public SamuraiConfig Samurai { get; set; } = new();
    public MonkConfig Monk { get; set; } = new();
    public ReaperConfig Reaper { get; set; } = new();

    /// <summary>Beastmaster (Artemis) — limited job, Lv50 cap, no role actions.</summary>
    public BeastmasterConfig Beastmaster { get; set; } = new();
    public ViperConfig Viper { get; set; } = new();

    // Job-specific configuration - Ranged Physical DPS
    public RangedSharedConfig RangedShared { get; set; } = new();
    public MachinistConfig Machinist { get; set; } = new();
    public BardConfig Bard { get; set; } = new();
    public DancerConfig Dancer { get; set; } = new();

    // Job-specific configuration - Casters
    public CasterSharedConfig CasterShared { get; set; } = new();
    public BlackMageConfig BlackMage { get; set; } = new();

    /// <summary>Blue Mage (Proteus) settings — role dropdown, mimicry, kit toggles.</summary>
    public BlueMageConfig BlueMage { get; set; } = new();
    public SummonerConfig Summoner { get; set; } = new();
    public RedMageConfig RedMage { get; set; } = new();
    public PictomancerConfig Pictomancer { get; set; } = new();

    /// <summary>
    /// Resets all configuration values to their defaults.
    /// Preserves Enabled state and window visibility settings.
    /// </summary>
    public void ResetToDefaults()
    {
        // Preserve runtime state
        var wasEnabled = Enabled;
        var mainVisible = MainWindowVisible;
        var analyticsVisible = Analytics.AnalyticsWindowVisible;
        var trainingVisible = Training.TrainingWindowVisible;
        var seenWelcome = HasSeenWelcome;
        var languageOverride = LanguageOverride;
        var preventEscapeClose = PreventEscapeClose;
        var showDuringCutscenes = ShowDuringCutscenes;
        var edgeDockEnabled = EdgeDockEnabled;
        var edgeDockMainEdge = EdgeDockMainEdge;
        var edgeDockOccultTab = EdgeDockOccultTab;
        var edgeDockOccultEdge = EdgeDockOccultEdge;
        var edgeDockMainAlong = EdgeDockMainAlong;
        var edgeDockOccultAlong = EdgeDockOccultAlong;
        var edgeDockPartyTab = EdgeDockPartyTab;
        var edgeDockPartyEdge = EdgeDockPartyEdge;
        var edgeDockPartyAlong = EdgeDockPartyAlong;
        var edgeDockCrucibleTab = EdgeDockCrucibleTab;
        var edgeDockCrucibleEdge = EdgeDockCrucibleEdge;
        var edgeDockCrucibleAlong = EdgeDockCrucibleAlong;
        var edgeDockEurekaTab = EdgeDockEurekaTab;
        var edgeDockEurekaEdge = EdgeDockEurekaEdge;
        var edgeDockEurekaAlong = EdgeDockEurekaAlong;
        var edgeDockParserTab = EdgeDockParserTab;
        var edgeDockParserEdge = EdgeDockParserEdge;
        var edgeDockParserAlong = EdgeDockParserAlong;
        var edgeDockControlTab = EdgeDockControlTab;
        var edgeDockControlEdge = EdgeDockControlEdge;
        var edgeDockControlAlong = EdgeDockControlAlong;

        // Reset general behavior
        EnableOnAutoAttack = false;
        EnableOnPartyInCombat = true;
        ReviveHoldSeconds = 10f;
        ReviveHoldMinSeconds = 2f;
        MovementTolerance = 0.1f;

        // Reset master toggles
        EnableHealing = true;
        EnableDamage = true;
        EnableDoT = true;

        // Reset all nested configs to fresh instances
        Healing = new HealingConfig();
        Timeline = new TimelineConfig();
        Damage = new DamageConfig();
        Dot = new DotConfig();
        Defensive = new DefensiveConfig();
        Buffs = new BuffConfig();
        Resurrection = new ResurrectionConfig();
        Targeting = new TargetingConfig();
        Nav = new NavConfig();
        RoleActions = new RoleActionConfig();
        Debug = new DebugConfig();
        Calibration = new CalibrationConfig();
        Analytics = new AnalyticsConfig();
        FFLogs = new FFlogsConfig();
        Training = new TrainingConfig();
        Overlay = new OverlayConfig();
        ActionFeed = new ActionFeedConfig();
        DrawHelper = new DrawHelperConfig();
        HealerShared = new HealerSharedConfig();
        Scholar = new ScholarConfig();
        Astrologian = new AstrologianConfig();
        Sage = new SageConfig();
        Tank = new TankConfig();
        PartyCoordination = new PartyCoordinationConfig();

        // Reset DPS configs
        MeleeShared = new MeleeSharedConfig();
        Dragoon = new DragoonConfig();
        Ninja = new NinjaConfig();
        Samurai = new SamuraiConfig();
        Monk = new MonkConfig();
        Reaper = new ReaperConfig();
        Viper = new ViperConfig();
        RangedShared = new RangedSharedConfig();
        Machinist = new MachinistConfig();
        Bard = new BardConfig();
        Dancer = new DancerConfig();
        CasterShared = new CasterSharedConfig();
        BlackMage = new BlackMageConfig();
        Summoner = new SummonerConfig();
        RedMage = new RedMageConfig();
        Pictomancer = new PictomancerConfig();

        // Reset preset to Custom so the UI does not show a stale preset name
        ActivePreset = ConfigurationPreset.Custom;

        // Restore preserved values
        Enabled = wasEnabled;
        MainWindowVisible = mainVisible;
        Analytics.AnalyticsWindowVisible = analyticsVisible;
        Training.TrainingWindowVisible = trainingVisible;
        HasSeenWelcome = seenWelcome;
        LanguageOverride = languageOverride;
        PreventEscapeClose = preventEscapeClose;
        ShowDuringCutscenes = showDuringCutscenes;
        EdgeDockEnabled = edgeDockEnabled;
        EdgeDockMainEdge = edgeDockMainEdge;
        EdgeDockOccultTab = edgeDockOccultTab;
        EdgeDockOccultEdge = edgeDockOccultEdge;
        EdgeDockMainAlong = edgeDockMainAlong;
        EdgeDockOccultAlong = edgeDockOccultAlong;
        EdgeDockPartyTab = edgeDockPartyTab;
        EdgeDockPartyEdge = edgeDockPartyEdge;
        EdgeDockPartyAlong = edgeDockPartyAlong;
        EdgeDockCrucibleTab = edgeDockCrucibleTab;
        EdgeDockCrucibleEdge = edgeDockCrucibleEdge;
        EdgeDockCrucibleAlong = edgeDockCrucibleAlong;
        EdgeDockEurekaTab = edgeDockEurekaTab;
        EdgeDockEurekaEdge = edgeDockEurekaEdge;
        EdgeDockEurekaAlong = edgeDockEurekaAlong;
        EdgeDockParserTab = edgeDockParserTab;
        EdgeDockParserEdge = edgeDockParserEdge;
        EdgeDockParserAlong = edgeDockParserAlong;
        EdgeDockControlTab = edgeDockControlTab;
        EdgeDockControlEdge = edgeDockControlEdge;
        EdgeDockControlAlong = edgeDockControlAlong;
    }
}

/// <summary>
/// Process-wide holder for the transient external-automation combat override. See
/// <see cref="Configuration.ExternalCombatOverride"/> for why this must not be instance state.
/// Framework-thread access only (IPC callbacks and bridge polls both run there).
/// </summary>
internal static class ExternalCombatOverrideState
{
    internal static bool Active;

    /// <summary>Which automation plugin currently holds the override ("Henchman", "AutoDuty", "Quest"); "" when none.</summary>
    internal static string Source = "";
}

/// <summary>
/// Process-wide holder for the Debug window open flag. See
/// <see cref="Configuration.IsDebugWindowOpen"/> for why this must not be instance state.
/// Framework-thread access only (window OnOpen/OnClose and rotation frames both run there).
/// </summary>
internal static class DebugWindowOpenState
{
    internal static bool IsOpen;
}

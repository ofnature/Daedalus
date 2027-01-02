using System;
using Dalamud.Configuration;
using Daedalus.Config;
using Daedalus.Config.DPS;
using Daedalus.Services.Targeting;

namespace Daedalus;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 7;

    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Combat override held by automation plugins: Questionable through the RSR-compat
    /// <c>RotationSolverReborn.ChangeOperatingMode</c> IPC, Henchman through <c>Henchman.IsBusy</c>,
    /// AutoDuty through <c>AutoDuty.IsStopped</c>, Theseus through <c>Theseus.IsBusy</c>. Never persisted.
    /// Static-backed because rotations read a copy of this object
    /// (<see cref="Services.Content.DutyConfigurationService.RotationConfiguration"/>) that only refreshes on zone or settings change.
    /// </summary>
    [Newtonsoft.Json.JsonIgnore]
    public bool ExternalCombatOverride
    {
        get => ExternalCombatOverrideState.Active && !AutomationSuppressedByDisable;
        set => ExternalCombatOverrideState.Active = value;
    }

    /// <summary>
    /// Set when the user turns the master switch off; automation may not drive combat until it is back on.
    /// Persisted, because Questionable releases and retakes the override for every mob.
    /// </summary>
    public bool AutomationSuppressedByDisable { get; set; }

    /// <summary>Use for every user toggle (UI, command, IPC) instead of setting <see cref="Enabled"/>.</summary>
    public void SetEnabledByUser(bool enabled)
    {
        Enabled = enabled;
        AutomationSuppressedByDisable = !enabled;
    }

    [Newtonsoft.Json.JsonIgnore]
    public bool EffectiveEnabled => Enabled || ExternalCombatOverride;

    /// <summary>"Henchman", "AutoDuty", "Quest", or "" when none.</summary>
    [Newtonsoft.Json.JsonIgnore]
    public string ExternalCombatOverrideSource =>
        ExternalCombatOverrideState.Active ? ExternalCombatOverrideState.Source : "";

    public bool MainWindowVisible { get; set; } = true;

    /// <summary>
    /// Gates per-frame debug-state syncing in the rotations. Static-backed for the same reason as
    /// <see cref="ExternalCombatOverride"/>: rotations read a copy of this object.
    /// </summary>
    [Newtonsoft.Json.JsonIgnore]
    public bool IsDebugWindowOpen
    {
        get => DebugWindowOpenState.IsOpen;
        set => DebugWindowOpenState.IsOpen = value;
    }

    public bool PreventEscapeClose { get; set; } = false;

    /// <summary>Pins a Daedalus tab to a screen edge that pops out the main window's controls.</summary>
    public bool EdgeDockEnabled { get; set; } = false;

    /// <summary>Replaced by <see cref="EdgeDockMainEdge"/>; read once by <see cref="MigrateEdgeDock"/>, then cleared.</summary>
    public bool EdgeDockRightSide { get; set; } = false;

    public Daedalus.Windows.Dock.DockEdge EdgeDockMainEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    public Daedalus.Windows.Dock.DockEdge EdgeDockOccultEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    /// <summary>Tab centre as a fraction of the edge length; the other *Along values work the same way.</summary>
    public float EdgeDockMainAlong { get; set; } = 0.5f;

    public float EdgeDockOccultAlong { get; set; } = 0.5f;

    /// <summary>Shown only while the LAN coordinator is on.</summary>
    public bool EdgeDockPartyTab { get; set; } = false;

    public Daedalus.Windows.Dock.DockEdge EdgeDockPartyEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    public float EdgeDockPartyAlong { get; set; } = 0.5f;

    /// <summary>Shown only on a Crucible board.</summary>
    public bool EdgeDockCrucibleTab { get; set; } = false;

    public Daedalus.Windows.Dock.DockEdge EdgeDockCrucibleEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    public float EdgeDockCrucibleAlong { get; set; } = 0.5f;

    /// <summary>Shown only in Eureka.</summary>
    public bool EdgeDockEurekaTab { get; set; } = true;

    public Daedalus.Windows.Dock.DockEdge EdgeDockEurekaEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    public float EdgeDockEurekaAlong { get; set; } = 0.5f;

    public bool EdgeDockParserTab { get; set; } = false;

    public Daedalus.Windows.Dock.DockEdge EdgeDockParserEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    public float EdgeDockParserAlong { get; set; } = 0.5f;

    /// <summary>Only shown while <see cref="EdgeDockEnabled"/> is on.</summary>
    public bool EdgeDockControlTab { get; set; } = true;

    public Daedalus.Windows.Dock.DockEdge EdgeDockControlEdge { get; set; } = Daedalus.Windows.Dock.DockEdge.Left;

    public float EdgeDockControlAlong { get; set; } = 0.5f;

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

    /// <summary>True if it changed anything.</summary>
    public bool MigrateEdgeDock()
    {
        if (!EdgeDockRightSide)
            return false;

        EdgeDockMainEdge = Daedalus.Windows.Dock.DockEdge.Right;
        EdgeDockRightSide = false;
        return true;
    }

    /// <summary>Shown only in Occult Crescent; while on, the floating Occult HUD does not open on zone-in.</summary>
    public bool EdgeDockOccultTab { get; set; } = false;

    public bool ShowDuringCutscenes { get; set; } = false;

    public bool HasSeenWelcome { get; set; } = false;

    /// <summary>"en", "ja", "de", "fr", "zh", "tw", "ko", "es", "pt" or "ru"; empty uses the client language.</summary>
    public string LanguageOverride { get; set; } = string.Empty;

    /// <summary>Applies dungeon, raid and trial tuning per zone onto the rotation's copy; saved settings are untouched.</summary>
    public bool EnableAutoDutyConfig { get; set; } = true;

    /// <summary>Kill switch for all vNav auto movement. Positional movement is also off when solo.</summary>
    public bool EnableAutoMovement { get; set; } = true;

    /// <summary>Melee jobs step back out to max melee when hugging the target; runs solo too, gated only by <see cref="EnableAutoMovement"/>.</summary>
    public bool MaintainMaxMelee { get; set; } = true;

    public NavConfig Nav { get; set; } = new();

    /// <summary>With Minerva selected Daedalus makes no BossMod calls at all, including the AI movement preset.</summary>
    public Config.BossHandling BossHandling { get; set; } = Config.BossHandling.BossMod;

    /// <summary>Which plugin is polled for whether something is moving the character; see <see cref="Config.MovementPolling"/>.</summary>
    public Config.MovementPolling MovementPolling { get; set; } = Config.MovementPolling.MechanicsEngine;

    /// <summary>Set to Custom when a setting is changed after applying a preset.</summary>
    public ConfigurationPreset ActivePreset { get; set; } = ConfigurationPreset.Custom;

    /// <summary>Seconds to wait after movement stops before casting.</summary>
    private float _movementTolerance = 0.1f;
    public float MovementTolerance
    {
        get => _movementTolerance;
        set => _movementTolerance = Math.Clamp(value, 0.0f, 2.0f);
    }

    /// <summary>Starts the rotation once auto-attack is on, before the InCombat flag is set.</summary>
    public bool EnableOnAutoAttack { get; set; } = false;

    /// <summary>Counts as in combat while any party member or Trust ally is fighting.</summary>
    public bool EnableOnPartyInCombat { get; set; } = true;

    /// <summary>
    /// Upper bound, in seconds, on holding actions after a raise. Transcendent keeps the character
    /// immune for 10 s until it acts, and movement does not break it. The hold also ends when the
    /// character is still, unsteered and on safe ground, or when the buff drops. 0 disables it.
    /// </summary>
    public float ReviveHoldSeconds { get; set; } = 10f;

    /// <summary>Seconds to wait after a raise however clear things look; capped by <see cref="ReviveHoldSeconds"/>.</summary>
    public float ReviveHoldMinSeconds { get; set; } = 2f;

    /// <summary>Suppresses forced auto-face while a nearby enemy casts one of <see cref="Daedalus.Data.FFXIVConstants.GazeCastActionIds"/>.</summary>
    public bool EnableLookAwaySafety { get; set; } = true;

    public bool EnableHealing { get; set; } = true;
    public bool EnableDamage { get; set; } = true;
    public bool EnableDoT { get; set; } = true;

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

    public HealerSharedConfig HealerShared { get; set; } = new();
    public ScholarConfig Scholar { get; set; } = new();

    public FarmConfig Farm { get; set; } = new();
    public AstrologianConfig Astrologian { get; set; } = new();
    public SageConfig Sage { get; set; } = new();

    public PartyCoordinationConfig PartyCoordination { get; set; } = new();

    public ConsumablesConfig Consumables { get; set; } = new();

    /// <summary>Occult Crescent phantom actions.</summary>
    public PhantomConfig Occult { get; set; } = new();

    public VariantConfig Variant { get; set; } = new();

    public BozjaConfig Bozja { get; set; } = new();

    public EurekaConfig Eureka { get; set; } = new();

    public TankConfig Tank { get; set; } = new();

    public MeleeSharedConfig MeleeShared { get; set; } = new();
    public DragoonConfig Dragoon { get; set; } = new();
    public NinjaConfig Ninja { get; set; } = new();
    public SamuraiConfig Samurai { get; set; } = new();
    public MonkConfig Monk { get; set; } = new();
    public ReaperConfig Reaper { get; set; } = new();

    public BeastmasterConfig Beastmaster { get; set; } = new();
    public ViperConfig Viper { get; set; } = new();

    public RangedSharedConfig RangedShared { get; set; } = new();
    public MachinistConfig Machinist { get; set; } = new();
    public BardConfig Bard { get; set; } = new();
    public DancerConfig Dancer { get; set; } = new();

    public CasterSharedConfig CasterShared { get; set; } = new();
    public BlackMageConfig BlackMage { get; set; } = new();

    public BlueMageConfig BlueMage { get; set; } = new();
    public SummonerConfig Summoner { get; set; } = new();
    public RedMageConfig RedMage { get; set; } = new();
    public PictomancerConfig Pictomancer { get; set; } = new();

    /// <summary>Keeps the master switch, window visibility, language and edge dock layout.</summary>
    public void ResetToDefaults()
    {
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

        EnableOnAutoAttack = false;
        EnableOnPartyInCombat = true;
        ReviveHoldSeconds = 10f;
        ReviveHoldMinSeconds = 2f;
        MovementTolerance = 0.1f;

        EnableHealing = true;
        EnableDamage = true;
        EnableDoT = true;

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

        ActivePreset = ConfigurationPreset.Custom;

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

/// <summary>Backing for <see cref="Configuration.ExternalCombatOverride"/>. Framework thread only.</summary>
internal static class ExternalCombatOverrideState
{
    internal static bool Active;

    /// <summary>"Henchman", "AutoDuty", "Quest", or "" when none.</summary>
    internal static string Source = "";
}

/// <summary>Backing for <see cref="Configuration.IsDebugWindowOpen"/>. Framework thread only.</summary>
internal static class DebugWindowOpenState
{
    internal static bool IsOpen;
}

using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Daedalus.Config;
using Daedalus.Localization;
using Daedalus.Services.Content;
using Daedalus.Services.Plugins;
using Daedalus.Services.Targeting;
using Daedalus.Windows.Common;

namespace Daedalus.Windows.Config.Shared;

/// <summary>
/// Renders the General settings section including targeting, resurrection, and privacy.
/// </summary>
public sealed class GeneralSection
{
    private readonly Configuration config;
    private readonly Action save;
    private readonly IDutyContentService? dutyContentService;
    private readonly PluginStatusService? pluginStatusService;

    private string[] GetStrategyNames() =>
    [
        Loc.T(LocalizedStrings.Targeting.StrategyLowestHp, "Lowest HP"),
        Loc.T(LocalizedStrings.Targeting.StrategyHighestHp, "Highest HP"),
        Loc.T(LocalizedStrings.Targeting.StrategyNearest, "Nearest"),
        Loc.T(LocalizedStrings.Targeting.StrategyTankAssist, "Tank Assist"),
        Loc.T(LocalizedStrings.Targeting.StrategyCurrentTarget, "Current Target"),
        Loc.T(LocalizedStrings.Targeting.StrategyFocusTarget, "Focus Target")
    ];

    private string[] GetStrategyDescriptions() =>
    [
        Loc.T(LocalizedStrings.Targeting.StrategyDescLowestHp, "Target enemy with lowest HP (finish off weak enemies)"),
        Loc.T(LocalizedStrings.Targeting.StrategyDescHighestHp, "Target enemy with highest HP (for cleave/AoE)"),
        Loc.T(LocalizedStrings.Targeting.StrategyDescNearest, "Target closest enemy"),
        Loc.T(LocalizedStrings.Targeting.StrategyDescTankAssist, "Attack what the party tank is targeting"),
        Loc.T(LocalizedStrings.Targeting.StrategyDescCurrentTarget, "Use your current hard target if valid"),
        Loc.T(LocalizedStrings.Targeting.StrategyDescFocusTarget, "Use your focus target if valid")
    ];

    private string[] GetRaiseModeNames() =>
    [
        Loc.T(LocalizedStrings.Resurrection.RaiseModeFirst, "Raise First"),
        Loc.T(LocalizedStrings.Resurrection.RaiseModeBalanced, "Balanced"),
        Loc.T(LocalizedStrings.Resurrection.RaiseModeHealFirst, "Heal First")
    ];

    private string[] GetSurecastModes() =>
    [
        Loc.T(LocalizedStrings.RoleActions.SurecastModeManual, "Manual Only"),
        Loc.T(LocalizedStrings.RoleActions.SurecastModeAuto, "Use on Cooldown")
    ];

    public GeneralSection(
        Configuration config,
        Action save,
        IDutyContentService? dutyContentService = null,
        PluginStatusService? pluginStatusService = null)
    {
        this.config = config;
        this.save = save;
        this.dutyContentService = dutyContentService;
        this.pluginStatusService = pluginStatusService;
    }

    public void DrawGeneral()
    {
        DrawBossHandlingSection();
        DrawPluginsSection();
        DrawAutoDutySection();
        DrawCombatBehaviorSection();
        DrawModifierKeysSection();
        DrawResurrectionSection();
        DrawParserSection();
        DrawFarmSection();
        DrawLanguageSection();
    }

    /// <summary>
    /// Which plugin handles boss mechanics. One engine drives — see the type's own note on why
    /// this is a choice rather than two toggles.
    /// </summary>
    private static readonly string[] MovementPollingLabels =
    [
        "Same as mechanics engine",
        "BossMod Reborn AI",
        "Minerva",
        "vnavmesh only (no engine)",
    ];

    /// <summary>
    /// Which plugin is polled for "something is moving the character". Written before save — save is
    /// what hands the value to the rotations' config copy.
    /// </summary>
    private static readonly string[] NavmeshPluginLabels = ["Auto (Ariadne first)", "Ariadne", "vnavmesh"];

    /// <summary>Which navmesh plugin Daedalus's own movement goes through. Set before save.</summary>
    private void DrawNavmeshPlugin()
    {
        ConfigUIHelpers.Spacing();
        var index = (int)config.Nav.NavmeshPlugin;
        if (index < 0 || index >= NavmeshPluginLabels.Length)
            index = 0;
        ImGui.SetNextItemWidth(220);
        if (ImGui.Combo("Navmesh plugin", ref index, NavmeshPluginLabels, NavmeshPluginLabels.Length))
        {
            config.Nav.NavmeshPlugin = (Daedalus.Config.NavmeshPlugin)index;
            save();
        }
        ImGui.TextDisabled(
            $"The plugin Daedalus's own movement goes through (walk-ins, positional hops, raise walks). In use: "
            + $"{Daedalus.Services.Positional.Navigation.VNavService.ActivePlugin}. Pick the same one as Minerva's "
            + "\"Navmesh plugin\": Ariadne and vnavmesh both take over movement, and two plugins each driving a "
            + "different one leave a walk \"running\" while the character stands still. Unloading the one you "
            + "don't use is the cleanest fix.");
    }

    private void DrawMovementPolling()
    {
        ConfigUIHelpers.Spacing();
        var index = (int)config.MovementPolling;
        if (index < 0 || index >= MovementPollingLabels.Length)
            index = 0;
        ImGui.SetNextItemWidth(220);
        if (ImGui.Combo("Movement polled from", ref index, MovementPollingLabels, MovementPollingLabels.Length))
        {
            config.MovementPolling = (Daedalus.Config.MovementPolling)index;
            save();
        }
        ImGui.TextDisabled(
            "The plugin Daedalus asks \"is something moving the character right now?\" While it says yes, "
            + "Daedalus's own movement (walk-ins, positional hops) stands down and dashes wait. Normally the "
            + "same plugin as the mechanics engine.");

        var engineIsMinerva = config.BossHandling == Daedalus.Config.BossHandling.Minerva;
        var mismatch = config.MovementPolling switch
        {
            Daedalus.Config.MovementPolling.BossMod => engineIsMinerva,
            Daedalus.Config.MovementPolling.Minerva => !engineIsMinerva,
            _ => false,
        };
        if (mismatch)
            ConfigUIHelpers.WarningText(
                "This is a different plugin from the mechanics engine. Only do this if that plugin really is "
                + "the one moving the character; two plugins steering one character fight each other.");
    }

    private void DrawBossHandlingSection()
    {
        if (!ConfigUIHelpers.SectionHeader("Boss handling", "BossHandling", false))
            return;

        ConfigUIHelpers.BeginIndent();

        var handling = config.BossHandling;
        if (ConfigUIHelpers.EnumCombo("Mechanics engine", ref handling,
                "Which plugin Daedalus asks about telegraphs, safe spots and whether it can stand "
                + "still long enough to cast.", save))
        {
            config.BossHandling = handling;
        }

        ConfigUIHelpers.Spacing();
        switch (config.BossHandling)
        {
            case Daedalus.Config.BossHandling.BossMod:
                ImGui.TextDisabled(
                    "BossMod Reborn drives. Daedalus yields movement to its AI, manages its "
                    + "movement preset, and asks it whether a position is safe.");
                break;

            case Daedalus.Config.BossHandling.Minerva:
                ImGui.TextDisabled(
                    "Minerva drives, and does its own dodging. Daedalus stops calling BossMod "
                    + "entirely — including the AI preset it otherwise creates and manages — and "
                    + "asks Minerva per action instead of holding the rotation for a whole fight.");
                ConfigUIHelpers.Spacing();
                ImGui.TextDisabled(
                    "Minerva answers \"can I stand here and cast for N seconds\" directly, so hard "
                    + "casts and raises are gated on that rather than on a pathfinder's leeway.");
                break;
        }

        DrawMovementPolling();
        DrawNavmeshPlugin();

        // BossMod Reborn's AI preset is managed only while it is the engine: under Minerva the service is handed
        // an inactive engine and does nothing, so showing the toggle there would offer a switch wired to nothing.
        if (config.BossHandling == Daedalus.Config.BossHandling.BossMod)
        {
            ConfigUIHelpers.Spacing();

            var autoBmr = config.Nav.AutoManageBmrAi;
            if (ConfigUIHelpers.ToggleCheckbox("Auto-Manage BMR AI by role (groups — experimental)", ref autoBmr,
                    "Creates and activates a BossMod Reborn autorotation preset named \"Daedalus\" (movement modules "
                    + "only — Daedalus keeps the rotation): melee and tanks hug the target with the live next-GCD "
                    + "positional, backline holds its range off the tank. Unticking releases the preset and touches "
                    + "NOTHING else. You still enable BMR AI yourself (/bmrai). Off by default.", save))
            {
                config.Nav.AutoManageBmrAi = autoBmr;
            }

            if (config.Nav.AutoManageBmrAi)
            {
                config.Nav.BmrRangedStandDistance = ConfigUIHelpers.FloatSlider(
                    "Ranged Stand Distance (yalms)", config.Nav.BmrRangedStandDistance, 8f, 24f, "%.0f",
                    "How far healers, ranged and casters stand from the target. 15y is inside cast range but out "
                    + "of most melee and AoE. Melee always hug (2.6y).", save);

                config.Nav.BmrRangedMinDistance = ConfigUIHelpers.FloatSlider(
                    "Ranged Min Distance (yalms)", config.Nav.BmrRangedMinDistance, 0f,
                    Daedalus.Services.Positional.Navigation.BmrAiConfigPolicy.MaxRangedMinDistance, "%.0f",
                    "How far healers, ranged and casters keep OFF the target's hitbox. Without a floor BMR's band "
                    + "starts at the hitbox, so a caster pushed under the boss stays there and micro-adjusts "
                    + "instead of casting. Melee always keep none. Default 1y.", save);
            }
        }

        // How Daedalus's own movement gets out of the way of whichever engine drives. Both follow the choice
        // above rather than naming an engine, which is why they live here and not in the nav panel.
        ConfigUIHelpers.Spacing();

        var yieldMovement = config.Nav.YieldToBmrMovement;
        if (ConfigUIHelpers.ToggleCheckbox("Yield movement to the boss engine", ref yieldMovement,
                "Pause Daedalus pathing while the engine above is dodging or danger zones are up, and for a "
                + "short cooldown after they clear. Both engines steer by input injection and defer to vNav "
                + "whenever a path runs — without this the two fight and stutter the screen. Does nothing when "
                + "the selected engine isn't loaded. Leave ON.", save))
        {
            config.Nav.YieldToBmrMovement = yieldMovement;
        }

        var holdWhileCasting = config.Nav.HoldBmrMovementWhileCasting;
        if (ConfigUIHelpers.ToggleCheckbox("Hold movement while casting", ref holdWhileCasting,
                "While a cast bar is up and no mechanic lands before it finishes, the engine's movement is held "
                + "so its micro-steps don't cancel the cast — BossMod Reborn's AI is paused, or Minerva is asked "
                + "to hold — then released the instant the cast ends or danger approaches (dodging always wins). "
                + "All jobs with cast bars. Leave ON.", save))
        {
            config.Nav.HoldBmrMovementWhileCasting = holdWhileCasting;
        }

        ConfigUIHelpers.Spacing();
        ImGui.TextDisabled(
            "Only one may drive. Two mechanics engines steering the same character undo each "
            + "other frame by frame — one walks out of a zone, the other walks back in.");

        ConfigUIHelpers.EndIndent();
    }

    /// <summary>
    /// Companion-plugin checklist (Questionable-style): required plugins (vnavmesh, BossMod)
    /// with load state and version, then the optional drivers/companions. Rows hover to a
    /// what-is-this-for tooltip; a summary line flags missing required plugins.
    /// </summary>
    private void DrawPluginsSection()
    {
        if (pluginStatusService == null)
            return;

        if (ConfigUIHelpers.SectionHeader("Plugins", "Plugins", false))
        {
            ConfigUIHelpers.BeginIndent();

            var statuses = pluginStatusService.GetStatuses();

            ConfigUIHelpers.SectionLabel("Required:");
            foreach (var entry in statuses.Where(e => e.Required))
                DrawPluginRow(entry);

            ConfigUIHelpers.Spacing();
            ConfigUIHelpers.SectionLabel("Optional integrations:");
            foreach (var entry in statuses.Where(e => !e.Required))
                DrawPluginRow(entry);

            ConfigUIHelpers.Spacing();
            if (pluginStatusService.AllRequiredLoaded)
                ImGui.TextColored(DaedalusTheme.StatusGreen, "All required plugins are installed.");
            else
                ImGui.TextColored(DaedalusTheme.StatusRed,
                    "Missing required plugins — movement and mechanic safety are degraded.");

            ConfigUIHelpers.EndIndent();
        }
    }

    private static void DrawPluginRow(PluginStatusEntry entry)
    {
        var (icon, color, state) = entry switch
        {
            { Loaded: true } => (FontAwesomeIcon.Check, DaedalusTheme.StatusGreen, ""),
            { Installed: true } => (FontAwesomeIcon.ExclamationCircle, DaedalusTheme.StatusYellow, "  (installed, not enabled)"),
            _ => (FontAwesomeIcon.Times, DaedalusTheme.StatusRed, "  (not installed)"),
        };

        DaedalusTheme.StatusIcon(icon, color);
        ImGui.SameLine(0f, 6f);
        var version = entry.Loaded && entry.Version.Length > 0 ? $" v{entry.Version}" : "";
        ImGui.TextUnformatted($"{entry.DisplayName}{version}{state}");
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip(entry.Purpose);
    }

    private void DrawFarmSection()
    {
        if (ConfigUIHelpers.SectionHeader("Farm", "Farm", false))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                "Show Farm button on main window",
                () => config.Farm.ShowFarmButton, v => config.Farm.ShowFarmButton = v,
                "Adds a Farm button to the main window — kill selected mobs around your chosen spots until a target amount of an item is in your bag. Requires vnavmesh.",
                save);

            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawParserSection()
    {
        if (ConfigUIHelpers.SectionHeader(Loc.T(LocalizedStrings.Parser.Section, "Parser"), "Parser", false))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                Loc.T(LocalizedStrings.Parser.EnableParser, "Enable parser"),
                () => config.Parser.Enabled, v => config.Parser.Enabled = v,
                Loc.T(LocalizedStrings.Parser.EnableParserDesc, "Tracks damage from everyone in range — party members, Trust allies, pets — and shows DPS in the Parser window."),
                save);

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(
                Loc.T(LocalizedStrings.Parser.Borderless, "Borderless mode"),
                () => config.Parser.BorderlessMode, v => config.Parser.BorderlessMode = v,
                Loc.T(LocalizedStrings.Parser.BorderlessDesc, "Compact semi-transparent overlay: no title bar, bars only. Position and data are shared with the normal window."),
                save);

            if (config.Parser.BorderlessMode)
            {
                ConfigUIHelpers.BeginIndent();

                ConfigUIHelpers.Toggle(
                    Loc.T(LocalizedStrings.Parser.ClickThrough, "Click-through"),
                    () => config.Parser.ClickThrough, v => config.Parser.ClickThrough = v,
                    Loc.T(LocalizedStrings.Parser.ClickThroughDesc, "Mouse clicks pass through the borderless parser to the game. Disable to reposition the window."),
                    save);

                ConfigUIHelpers.EndIndent();
            }

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(
                Loc.T(LocalizedStrings.Parser.HideOutOfCombat, "Hide out of combat"),
                () => config.Parser.HideOutOfCombat, v => config.Parser.HideOutOfCombat = v,
                Loc.T(LocalizedStrings.Parser.HideOutOfCombatDesc, "Only show the parser while a fight is running. Applies to both the normal window and borderless mode."),
                save);

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(
                Loc.T(LocalizedStrings.Parser.ShareOverNetwork, "Share my DPS over IPC/LAN"),
                () => config.Parser.ShareOverNetwork, v => config.Parser.ShareOverNetwork = v,
                Loc.T(LocalizedStrings.Parser.ShareOverNetworkDesc, "Broadcasts this toon's exact parse to your other Daedalus toons and merges theirs — self-reported rows show a green dot. Requires the LAN coordinator (Party Coordination settings)."),
                save);

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(
                "Estimate shared DoT ticks",
                () => config.Parser.EstimateSharedDotTicks, v => config.Parser.EstimateSharedDotTicks = v,
                "The game merges every DoT on a target into one tick — with several casters DoTing (Trust allies) the owner is ambiguous. On: split it across casters by relative DoT potency (ACT-style estimate). Off: that damage only shows in the footer's \"+N DoT?\" counter.",
                save);

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(
                Loc.T(LocalizedStrings.Parser.ScrambleNames, "Scramble names"),
                () => config.Parser.ScrambleNames, v => config.Parser.ScrambleNames = v,
                Loc.T(LocalizedStrings.Parser.ScrambleNamesDesc, "Replaces character names with mythological aliases — stream and screenshot safe, display only."),
                save);

            ConfigUIHelpers.Spacing();

            config.Parser.FightHistoryCount = ConfigUIHelpers.IntSlider(
                Loc.T(LocalizedStrings.Parser.FightHistory, "Fight history"),
                config.Parser.FightHistoryCount, 1, 25,
                Loc.T(LocalizedStrings.Parser.FightHistoryDesc, "How many ended fights stay available in the parser's fight dropdown."),
                save, v => config.Parser.FightHistoryCount = v);

            ConfigUIHelpers.EndIndent();
        }
    }

    public void DrawDisplay()
    {
        DrawWindowBehaviorSection();
        DrawCoachingSummarySection();
    }

    public void DrawTargeting()
    {
        DrawTargetingSection();
    }

    public void DrawRoleActions()
    {
        DrawRoleActionsSection();
    }

    private void DrawTargetingSection()
    {
        ConfigUIHelpers.BeginIndent();

        var strategyNames = this.GetStrategyNames();
        var strategyDescriptions = this.GetStrategyDescriptions();
        var currentStrategy = (int)this.config.Targeting.EnemyStrategy;
        ImGui.SetNextItemWidth(200);
        if (ImGui.Combo(Loc.T(LocalizedStrings.Targeting.EnemyStrategy, "Enemy Strategy"), ref currentStrategy, strategyNames, strategyNames.Length))
        {
            this.config.Targeting.EnemyStrategy = (EnemyTargetingStrategy)currentStrategy;
            this.save();
        }
        ImGui.TextDisabled(strategyDescriptions[currentStrategy]);

        ConfigUIHelpers.Spacing();

        // Only show tank assist fallback when tank assist is selected
        if (this.config.Targeting.EnemyStrategy == EnemyTargetingStrategy.TankAssist)
        {
            ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.Targeting.FallbackToLowestHp, "Fallback to Lowest HP"), () => this.config.Targeting.UseTankAssistFallback, v => this.config.Targeting.UseTankAssistFallback = v,
                Loc.T(LocalizedStrings.Targeting.FallbackToLowestHpDesc, "If no tank target found, use Lowest HP instead."), this.save);
        }

        ConfigUIHelpers.Spacing();

        // Safety toggles — protect against gaze mechanics and unintentional target retargeting.
        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.PauseWhenNoTarget, "Pause damage when no target"),
            () => this.config.Targeting.PauseWhenNoTarget,
            v => this.config.Targeting.PauseWhenNoTarget = v,
            Loc.T(LocalizedStrings.Targeting.PauseWhenNoTargetDesc,
                "Stop attacking when you drop your target. Lets you look away for gaze mechanics or disengage without Daedalus picking a new enemy."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.DotTtkCheck, "Skip DoTs on dying enemies"),
            () => this.config.Targeting.EnableDotTimeToKillCheck,
            v => this.config.Targeting.EnableDotTimeToKillCheck = v,
            Loc.T(LocalizedStrings.Targeting.DotTtkCheckDesc,
                "Don't apply a DoT to an enemy that is about to die — the damage-over-time never ticks enough to beat just casting a normal spell. Fresh pulls are never skipped (their time-to-kill is unknown)."),
            this.save);
        if (this.config.Targeting.EnableDotTimeToKillCheck)
        {
            ConfigUIHelpers.FloatSlider(
                Loc.T(LocalizedStrings.Targeting.DotTtkThreshold, "Dying threshold (seconds)"),
                this.config.Targeting.DotTimeToKillThresholdSeconds,
                0f, 30f, "%.0fs",
                Loc.T(LocalizedStrings.Targeting.DotTtkThresholdDesc,
                    "Enemies estimated to die within this many seconds don't get DoTs."),
                this.save,
                v => this.config.Targeting.DotTimeToKillThresholdSeconds = v);
        }

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.SuppressDamageOnForcedMovement, "Pause damage during forced movement"),
            () => this.config.Targeting.SuppressDamageOnForcedMovement,
            v => this.config.Targeting.SuppressDamageOnForcedMovement = v,
            Loc.T(LocalizedStrings.Targeting.SuppressDamageOnForcedMovementDesc,
                "Stop firing damage actions while a Forced March or Confusion debuff is active. Prevents cast-time GCDs from failing repeatedly while your character moves involuntarily."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.PauseAllOnStandStillPunisher, "Pause everything during Pyretic"),
            () => this.config.Targeting.PauseAllOnStandStillPunisher,
            v => this.config.Targeting.PauseAllOnStandStillPunisher = v,
            Loc.T(LocalizedStrings.Targeting.PauseAllOnStandStillPunisherDesc,
                "Halt the entire rotation — including healing, mitigation, and oGCDs — while a Pyretic-style 'any action kills you' debuff is active. Resumes automatically the frame it falls off."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.PauseOnPlayerChannel, "Pause when player is channeling"),
            () => this.config.Targeting.PauseOnPlayerChannel,
            v => this.config.Targeting.PauseOnPlayerChannel = v,
            Loc.T(LocalizedStrings.Targeting.PauseOnPlayerChannelDesc,
                "Halt the entire rotation while you are holding a channel or stance that any other action would cancel: Passage of Arms, Flamethrower, Meditate, Collective Unconscious, Improvisation. Resumes the instant the buff drops."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.StrictCurrentTargetStrategy, "Strict explicit-target mode"),
            () => this.config.Targeting.StrictCurrentTargetStrategy,
            v => this.config.Targeting.StrictCurrentTargetStrategy = v,
            Loc.T(LocalizedStrings.Targeting.StrictCurrentTargetStrategyDesc,
                "When using Current Target or Focus Target strategy, never fall back to another enemy if yours is gone."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.SafeGapCloser, "Safe gap closers"),
            () => this.config.Targeting.SafeGapCloser,
            v => this.config.Targeting.SafeGapCloser = v,
            Loc.T(LocalizedStrings.Targeting.SafeGapCloserDesc,
                "Only use gap closers on your explicitly selected target, and block them when you are moving away from the target (spread markers, ground AoE at the end point)."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.InvulnerabilityFiltering, "Skip invulnerable enemies"),
            () => this.config.Targeting.EnableInvulnerabilityFiltering,
            v => this.config.Targeting.EnableInvulnerabilityFiltering = v,
            Loc.T(LocalizedStrings.Targeting.InvulnerabilityFilteringDesc,
                "Auto-targeting ignores enemies with invulnerability effects (boss phase transitions, immune adds, invulnerable objects). Prevents wasting actions on targets that take no damage."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.IncludeHostilesWithoutPersonalCombatFlag,
                "Include mobs fighting your alliance"),
            () => this.config.Targeting.IncludeHostilesWithoutPersonalCombatFlag,
            v => this.config.Targeting.IncludeHostilesWithoutPersonalCombatFlag = v,
            Loc.T(LocalizedStrings.Targeting.IncludeHostilesWithoutPersonalCombatFlagDesc,
                "In alliance raids another party often tags a mob first, and it has no combat flag for your toons until one of them hits it. Turn this on to also attack mobs fighting any member of your alliance, not just your own party. It never includes a stranger's fight in open-world zones such as Bozja, and only applies while your group is in combat."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.AvoidSplashOnIdleEnemies,
                "Keep area attacks off unpulled mobs"),
            () => this.config.Targeting.AvoidSplashOnIdleEnemies,
            v => this.config.Targeting.AvoidSplashOnIdleEnemies = v,
            Loc.T(LocalizedStrings.Targeting.AvoidSplashOnIdleEnemiesDesc,
                "An area attack is not used while it would also hit a mob that is in no fight at all; the single-target attacks are used until it is clear. For zones where mobs stand close together, such as Eureka, where a stray hit brings another mob onto your healer or caster. Mobs someone else is already fighting do not count, so FATEs and critical encounters keep their area attacks. On by default; turn it off for mob farming, where pulling more is the point."),
            this.save);

        ConfigUIHelpers.Toggle(
            Loc.T(LocalizedStrings.Targeting.RetargetUnreachableTarget,
                "Switch off unreachable targets"),
            () => this.config.Targeting.RetargetUnreachableTarget,
            v => this.config.Targeting.RetargetUnreachableTarget = v,
            Loc.T(LocalizedStrings.Targeting.RetargetUnreachableTargetDesc,
                "If your followed target is alive but out of reach — e.g. a boss split into an elevated 'upper' part melee can't hit and a grounded 'lower' part — and another enemy is in range, switch to the reachable one instead of standing idle. Only fires when a reachable enemy actually exists, so chasing a single far target is never interrupted."),
            this.save);

        ConfigUIHelpers.Spacing();

        // Movement tolerance
        var moveTolerance = this.config.MovementTolerance * 1000f; // Convert to ms
        ImGui.SetNextItemWidth(200);
        if (ImGui.SliderFloat(Loc.T(LocalizedStrings.Targeting.MovementTolerance, "Movement Tolerance"), ref moveTolerance, 0f, 500f, "%.0f ms"))
        {
            this.config.MovementTolerance = moveTolerance / 1000f;
            this.save();
        }
        ImGui.TextDisabled(Loc.T(LocalizedStrings.Targeting.MovementToleranceDesc, "Delay after stopping before casting. Lower = faster, higher = safer."));

        ConfigUIHelpers.EndIndent();
    }

    private void DrawAutoDutySection()
    {
        if (ConfigUIHelpers.SectionHeader(Loc.T(LocalizedStrings.General.AutoDutyHeader, "Auto Duty Config")))
        {
            ConfigUIHelpers.BeginIndent();

            var autoDuty = config.EnableAutoDutyConfig;
            if (ImGui.Checkbox(Loc.T(LocalizedStrings.General.EnableAutoDutyConfig, "Auto-adjust for dungeon / trial / raid"), ref autoDuty))
            {
                config.EnableAutoDutyConfig = autoDuty;
                save();
            }

            ImGui.TextDisabled(Loc.T(LocalizedStrings.General.EnableAutoDutyConfigDesc,
                "Detects duty type from zone data and applies appropriate tuning at runtime. Your saved settings are not modified."));

            if (config.EnableAutoDutyConfig && dutyContentService != null)
            {
                var profile = dutyContentService.EffectiveProfile;
                var label = profile == EffectiveDutyProfile.None
                    ? Loc.TFormat(LocalizedStrings.General.AutoDutyDetectedNone, "Detected: {0} (no overlay)", dutyContentService.DutyLabel)
                    : Loc.TFormat(LocalizedStrings.General.AutoDutyDetectedProfile, "Detected: {0} → {1} profile", dutyContentService.DutyLabel, profile);
                ImGui.TextDisabled(label);
            }

            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawCombatBehaviorSection()
    {
        if (ConfigUIHelpers.SectionHeader(Loc.T(LocalizedStrings.General.CombatBehaviorHeader, "Combat Behavior")))
        {
            ConfigUIHelpers.BeginIndent();

            var enableOnAutoAttack = this.config.EnableOnAutoAttack;
            if (ImGui.Checkbox(Loc.T(LocalizedStrings.General.StartOnAutoAttack, "Start rotation on auto-attack"), ref enableOnAutoAttack))
            {
                this.config.EnableOnAutoAttack = enableOnAutoAttack;
                this.save();
            }
            ImGui.TextDisabled(Loc.T(LocalizedStrings.General.StartOnAutoAttackDesc, "When enabled, Daedalus starts executing the rotation as soon as auto-attack is active on a target, before the server sets the in-combat flag."));

            ConfigUIHelpers.Spacing();

            var enableOnPartyInCombat = this.config.EnableOnPartyInCombat;
            if (ImGui.Checkbox(Loc.T(LocalizedStrings.General.StartOnPartyInCombat, "Start rotation when group is in combat"), ref enableOnPartyInCombat))
            {
                this.config.EnableOnPartyInCombat = enableOnPartyInCombat;
                this.save();
            }
            ImGui.TextDisabled(Loc.T(LocalizedStrings.General.StartOnPartyInCombatDesc,
                "When enabled, Daedalus runs the rotation while any party member or Trust ally is fighting, even before you personally enter combat. Use Tank Assist targeting to automatically attack what your tank is hitting."));

            ConfigUIHelpers.Spacing();

            var reviveHold = this.config.ReviveHoldSeconds;
            if (ImGui.SliderFloat("Hold attacks after being raised", ref reviveHold, 0f, 10f, "%.1fs"))
            {
                this.config.ReviveHoldSeconds = reviveHold;
                this.save();
            }
            ImGui.TextDisabled(
                "After a raise you are immune to damage for 10s — until you act. Daedalus used to attack "
                + "on the first frame, spending that immunity instantly and dying to the same AoE. It now "
                + "holds off (and stops walking back to the boss) so your dodge plugin moves you clear "
                + "first; movement does not break the immunity. The rotation takes over again as soon as "
                + "you are clear — standing still, nothing steering you, safe ground — so this is only the "
                + "cap for when that never happens. 0 disables the hold.");

            var reviveHoldMin = this.config.ReviveHoldMinSeconds;
            if (ImGui.SliderFloat("Wait at least", ref reviveHoldMin, 0f, 10f, "%.1fs"))
            {
                this.config.ReviveHoldMinSeconds = reviveHoldMin;
                this.save();
            }
            ImGui.TextDisabled(
                "The shortest wait after standing up, however clear things look: time for the dodge to "
                + "start and for a healer to reach you while you are still immune. Never longer than the "
                + "cap above.");

            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawWindowBehaviorSection()
    {
        if (ConfigUIHelpers.SectionHeader(Loc.T(LocalizedStrings.Window.Section, "Window Behavior")))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.Window.PreventEscapeClose, "Prevent closing with Escape key"), () => this.config.PreventEscapeClose, v => this.config.PreventEscapeClose = v,
                Loc.T(LocalizedStrings.Window.PreventEscapeCloseDesc, "When enabled, pressing Escape will not close the Daedalus window."), this.save);

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle("Edge dock (trial)", () => this.config.EdgeDockEnabled, v => this.config.EdgeDockEnabled = v,
                "Pins a \"Daedalus\" tab to the edge of the screen. Point at it and the main window's controls pop "
                + "out beside it; click it to keep them out, click again to let them go. The ordinary window "
                + "still opens with /daedalus and can stay closed while you use the tab.", this.save);

            if (this.config.EdgeDockEnabled)
            {
                ConfigUIHelpers.BeginIndent();
                var mainEdge = this.config.EdgeDockMainEdge;
                if (ConfigUIHelpers.EnumCombo("Daedalus tab edge", ref mainEdge,
                        "Which edge of the screen the Daedalus tab sits on. You can also drag a tab: let go near any "
                        + "edge, anywhere along it, and it stays there.", () => { }))
                {
                    this.config.EdgeDockMainEdge = mainEdge;
                    this.save();
                }

                ConfigUIHelpers.Toggle("Occult Crescent tab", () => this.config.EdgeDockOccultTab, v => this.config.EdgeDockOccultTab = v,
                    "In Occult Crescent, adds an \"Occult\" tab that pops out the Occult HUD. On the same edge as the "
                    + "Daedalus tab it sits after it. While this is on, the floating HUD no longer opens by itself "
                    + "when you zone in.", this.save);

                if (this.config.EdgeDockOccultTab)
                {
                    ConfigUIHelpers.BeginIndent();
                    var occultEdge = this.config.EdgeDockOccultEdge;
                    if (ConfigUIHelpers.EnumCombo("Occult tab edge", ref occultEdge, null, () => { }))
                    {
                        this.config.EdgeDockOccultEdge = occultEdge;
                        this.save();
                    }

                    ConfigUIHelpers.EndIndent();
                }

                ConfigUIHelpers.Toggle("Party Coordination tab", () => this.config.EdgeDockPartyTab, v => this.config.EdgeDockPartyTab = v,
                    "Adds a \"Party\" tab that pops out the Party Coordination window, while the LAN coordinator is on. "
                    + "The ordinary window still opens from the main window.", this.save);

                if (this.config.EdgeDockPartyTab)
                {
                    ConfigUIHelpers.BeginIndent();
                    var partyEdge = this.config.EdgeDockPartyEdge;
                    if (ConfigUIHelpers.EnumCombo("Party tab edge", ref partyEdge, null, () => { }))
                    {
                        this.config.EdgeDockPartyEdge = partyEdge;
                        this.save();
                    }

                    ConfigUIHelpers.EndIndent();
                }

                ConfigUIHelpers.Toggle("Crucible tab", () => this.config.EdgeDockCrucibleTab, v => this.config.EdgeDockCrucibleTab = v,
                    "Adds a \"Crucible\" tab with the run controls: autopilot, runs to loop, end after this run, start and "
                    + "record. It shows on a board, with a board's screens open, at Lauda, or while a loop has runs left. While "
                    + "this is on, the Crucible and Crucible team windows no longer open by themselves (both still open from "
                    + "their commands).", this.save);

                if (this.config.EdgeDockCrucibleTab)
                {
                    ConfigUIHelpers.BeginIndent();
                    var crucibleEdge = this.config.EdgeDockCrucibleEdge;
                    if (ConfigUIHelpers.EnumCombo("Crucible tab edge", ref crucibleEdge, null, () => { }))
                    {
                        this.config.EdgeDockCrucibleEdge = crucibleEdge;
                        this.save();
                    }

                    ConfigUIHelpers.EndIndent();
                }

                ConfigUIHelpers.Toggle("Eureka tab", () => this.config.EdgeDockEurekaTab, v => this.config.EdgeDockEurekaTab = v,
                    "In Eureka, adds a \"Eureka\" tab: your elemental level and target, the Magia Board mode, the Farm level "
                    + "limit and the slotted Logos Actions. Everything else is in Settings ▸ Eureka.", this.save);

                if (this.config.EdgeDockEurekaTab)
                {
                    ConfigUIHelpers.BeginIndent();
                    var eurekaEdge = this.config.EdgeDockEurekaEdge;
                    if (ConfigUIHelpers.EnumCombo("Eureka tab edge", ref eurekaEdge, null, () => { }))
                    {
                        this.config.EdgeDockEurekaEdge = eurekaEdge;
                        this.save();
                    }

                    ConfigUIHelpers.EndIndent();
                }

                ConfigUIHelpers.Toggle("Parser tab", () => this.config.EdgeDockParserTab, v => this.config.EdgeDockParserTab = v,
                    "Adds a \"Parser\" tab that pops out the Parser (the DPS meter). Click the tab to pin it open. "
                    + "The ordinary window still opens from the main window.", this.save);

                if (this.config.EdgeDockParserTab)
                {
                    ConfigUIHelpers.BeginIndent();
                    var parserEdge = this.config.EdgeDockParserEdge;
                    if (ConfigUIHelpers.EnumCombo("Parser tab edge", ref parserEdge, null, () => { }))
                    {
                        this.config.EdgeDockParserEdge = parserEdge;
                        this.save();
                    }

                    ConfigUIHelpers.EndIndent();
                }

                ConfigUIHelpers.Toggle("Control tab", () => this.config.EdgeDockControlTab, v => this.config.EdgeDockControlTab = v,
                    "Adds a \"Control\" tab that pops out the Control window's quick toggles: auto movement, manual "
                    + "targeting and the tank options. The ordinary window still opens from the main window.", this.save);

                if (this.config.EdgeDockControlTab)
                {
                    ConfigUIHelpers.BeginIndent();
                    var controlEdge = this.config.EdgeDockControlEdge;
                    if (ConfigUIHelpers.EnumCombo("Control tab edge", ref controlEdge, null, () => { }))
                    {
                        this.config.EdgeDockControlEdge = controlEdge;
                        this.save();
                    }

                    ConfigUIHelpers.EndIndent();
                }

                if (ImGui.Button("Reset tab positions##edgedock"))
                {
                    this.config.ResetEdgeDockPlacement();
                    this.save();
                }

                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip("Put every tab back on the left edge, in the middle.");

                ConfigUIHelpers.EndIndent();
            }

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.Window.ShowDuringCutscenes, "Show window during cutscenes"), () => this.config.ShowDuringCutscenes, v => this.config.ShowDuringCutscenes = v,
                Loc.T(LocalizedStrings.Window.ShowDuringCutsceneDesc, "When enabled, Daedalus windows stay visible during in-game cutscenes."), this.save);

            ConfigUIHelpers.Spacing();

            ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.Overlay.ShowMechanicsForecast, "Show mechanic forecast in overlay"), () => this.config.Overlay.ShowMechanicsForecast, v => this.config.Overlay.ShowMechanicsForecast = v,
                Loc.T(LocalizedStrings.Overlay.ShowMechanicsForecastDesc, "Displays upcoming fight mechanics (raidwides, tank busters, phases) with countdown timers in the overlay. Only visible when a fight timeline is loaded."), this.save);

            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawCoachingSummarySection()
    {
        if (ConfigUIHelpers.SectionHeader(
            Loc.T(LocalizedStrings.FightSummary.WindowTitle, "Coaching Summary"), "CoachingSummary"))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(
                Loc.T(LocalizedStrings.FightSummary.ShowOnCombatEnd, "Show coaching summary after combat"),
                () => config.Analytics.ShowSummaryOnCombatEnd,
                v => config.Analytics.ShowSummaryOnCombatEnd = v,
                null, save);

            ConfigUIHelpers.Spacing();

            config.Analytics.SummaryMinimumDurationSeconds = ConfigUIHelpers.IntSlider(
                Loc.T(LocalizedStrings.FightSummary.MinDuration, "Minimum Fight Duration (s)"),
                config.Analytics.SummaryMinimumDurationSeconds, 30, 300,
                null, save, v => config.Analytics.SummaryMinimumDurationSeconds = v);

            ConfigUIHelpers.Spacing();

            config.Analytics.SummaryPopupDelaySeconds = ConfigUIHelpers.FloatSlider(
                Loc.T(LocalizedStrings.FightSummary.PopupDelay, "Popup Delay (s)"),
                config.Analytics.SummaryPopupDelaySeconds, 0f, 10f, "%.1f",
                null, save, v => config.Analytics.SummaryPopupDelaySeconds = v);

            ConfigUIHelpers.Spacing();

            config.Analytics.MaxStoredSummaries = ConfigUIHelpers.IntSlider(
                Loc.T(LocalizedStrings.FightSummary.MaxStored, "Max Stored Summaries"),
                config.Analytics.MaxStoredSummaries, 5, 25,
                null, save, v => config.Analytics.MaxStoredSummaries = v);

            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawResurrectionSection()
    {
        if (ConfigUIHelpers.SectionHeader(Loc.T(LocalizedStrings.Resurrection.Section, "Resurrection")))
        {
            ConfigUIHelpers.BeginIndent();

            ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.Resurrection.EnableRaise, "Enable Raise"), () => this.config.Resurrection.EnableRaise, v => this.config.Resurrection.EnableRaise = v,
                Loc.T(LocalizedStrings.Resurrection.EnableRaiseDesc, "Automatically resurrect dead party members."), this.save);

            ConfigUIHelpers.Toggle(
                "Raise alliance members",
                () => this.config.Resurrection.RaiseAllianceMembers,
                v => this.config.Resurrection.RaiseAllianceMembers = v,
                "In alliance raids, also raise dead players OUTSIDE your own party when nobody in your party needs a raise (raise spells can target any alliance member). Instanced duties only.",
                this.save);

            ConfigUIHelpers.BeginDisabledGroup(!this.config.Resurrection.EnableRaise);

            // Raise Execution Mode
            var raiseModeNames = this.GetRaiseModeNames();
            var currentMode = (int)this.config.Resurrection.RaiseMode;
            ImGui.SetNextItemWidth(150);
            if (ImGui.Combo(Loc.T(LocalizedStrings.Resurrection.RaisePriority, "Raise Priority"), ref currentMode, raiseModeNames, raiseModeNames.Length))
            {
                this.config.Resurrection.RaiseMode = (RaiseExecutionMode)currentMode;
                this.save();
            }
            var modeDesc = this.config.Resurrection.RaiseMode switch
            {
                RaiseExecutionMode.RaiseFirst => Loc.T(LocalizedStrings.Resurrection.RaiseModeDescFirst, "Prioritize raising over other actions"),
                RaiseExecutionMode.Balanced => Loc.T(LocalizedStrings.Resurrection.RaiseModeDescBalanced, "Raise in weave windows, don't interrupt healing"),
                RaiseExecutionMode.HealFirst => Loc.T(LocalizedStrings.Resurrection.RaiseModeDescHealFirst, "Only raise when party HP is stable"),
                _ => ""
            };
            ImGui.TextDisabled(modeDesc);

            ConfigUIHelpers.Spacing();
            ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.Resurrection.AllowHardcast, "Allow Hardcast Raise"), () => this.config.Resurrection.AllowHardcastRaise, v => this.config.Resurrection.AllowHardcastRaise = v,
                Loc.T(LocalizedStrings.Resurrection.AllowHardcastDesc, "Cast Raise without Swiftcast (8s cast). Use with caution."), this.save);

            this.config.Resurrection.RaiseMpThreshold = ConfigUIHelpers.ThresholdSlider(
                Loc.T(LocalizedStrings.Resurrection.MinMpForRaise, "Min MP for Raise"),
                this.config.Resurrection.RaiseMpThreshold, 10f, 50f,
                Loc.T(LocalizedStrings.Resurrection.MinMpForRaiseDesc, "Minimum MP percentage before attempting to raise."),
                this.save, v => this.config.Resurrection.RaiseMpThreshold = v);

            ConfigUIHelpers.EndDisabledGroup();
            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawLanguageSection()
    {
        if (ConfigUIHelpers.SectionHeader(Loc.T(LocalizedStrings.Language.Section, "Language")))
        {
            ConfigUIHelpers.BeginIndent();

            // Available languages with display names
            // Show native name + English name for clarity
            var displayNames = new[]
            {
                Loc.T(LocalizedStrings.Language.Auto, "Auto (Game Client)"),
                "English",
                "日本語 (Japanese)",
                "简体中文 (Chinese)",
                "한국어 (Korean)",
                "Deutsch (German)",
                "Français (French)",
                "Español (Spanish)",
                "Português (Portuguese)",
                "Русский (Russian)",
            };
            var languageCodes = new[] { "", "en", "ja", "zh", "ko", "de", "fr", "es", "pt", "ru" };

            // Find current selection index
            var currentOverride = this.config.LanguageOverride ?? "";
            var selectedIndex = currentOverride switch
            {
                "" => 0,
                "en" => 1,
                "ja" => 2,
                "zh" => 3,
                "ko" => 4,
                "de" => 5,
                "fr" => 6,
                "es" => 7,
                "pt" => 8,
                "ru" => 9,
                _ => 0,
            };

            ImGui.SetNextItemWidth(200);
            if (ImGui.Combo(
                Loc.T(LocalizedStrings.Language.Select, "Language"),
                ref selectedIndex,
                displayNames,
                displayNames.Length))
            {
                var chosen = languageCodes[selectedIndex];
                this.config.LanguageOverride = chosen;
                this.save();

                // Apply language change immediately using the chosen code directly.
                // When Auto ("") is selected, fall back to ReloadLanguage so it can
                // determine the effective language from the game client.
                if (!string.IsNullOrEmpty(chosen))
                    DaedalusLocalization.Instance?.SetLanguage(chosen);
                else
                    DaedalusLocalization.Instance?.ReloadLanguage();
            }

            ImGui.TextDisabled(Loc.T(
                LocalizedStrings.Language.SelectDesc,
                "Select your preferred language. Auto uses the game client language."));

            ConfigUIHelpers.EndIndent();
        }
    }

    private void DrawRoleActionsSection()
    {
        ConfigUIHelpers.BeginIndent();

        // Esuna
        ConfigUIHelpers.SectionLabel(Loc.T(LocalizedStrings.RoleActions.EsunaSection, "Esuna (Cleanse):"));

        ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.RoleActions.EnableEsuna, "Enable Esuna"), () => this.config.RoleActions.EnableEsuna, v => this.config.RoleActions.EnableEsuna = v,
            Loc.T(LocalizedStrings.RoleActions.EnableEsunaDesc, "Automatically cleanse dispellable debuffs from party."), this.save);

        ConfigUIHelpers.BeginDisabledGroup(!this.config.RoleActions.EnableEsuna);

        var priorityThreshold = this.config.RoleActions.EsunaPriorityThreshold;
        ImGui.SetNextItemWidth(200);
        if (ImGui.SliderInt(Loc.T(LocalizedStrings.RoleActions.EsunaPriorityThreshold, "Priority Threshold"), ref priorityThreshold, 0, 3))
        {
            this.config.RoleActions.EsunaPriorityThreshold = priorityThreshold;
            this.save();
        }

        var priorityDesc = priorityThreshold switch
        {
            0 => Loc.T(LocalizedStrings.RoleActions.EsunaPriorityLethal, "Lethal only (Doom, Throttle)"),
            1 => Loc.T(LocalizedStrings.RoleActions.EsunaPriorityHigh, "High+ (also Vulnerability Up)"),
            2 => Loc.T(LocalizedStrings.RoleActions.EsunaPriorityMedium, "Medium+ (also Paralysis, Silence)"),
            3 => Loc.T(LocalizedStrings.RoleActions.EsunaPriorityAll, "All dispellable debuffs"),
            _ => "Unknown"
        };
        ImGui.TextDisabled(priorityDesc);

        ConfigUIHelpers.EndDisabledGroup();

        ConfigUIHelpers.Spacing();

        // Surecast
        ConfigUIHelpers.SectionLabel(Loc.T(LocalizedStrings.RoleActions.SurecastSection, "Surecast (Knockback Immunity):"));

        ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.RoleActions.EnableSurecast, "Enable Surecast"), () => this.config.RoleActions.EnableSurecast, v => this.config.RoleActions.EnableSurecast = v,
            Loc.T(LocalizedStrings.RoleActions.EnableSurecastDesc, "6s immunity to knockback/draw-in. 120s cooldown."), this.save);

        ConfigUIHelpers.BeginDisabledGroup(!this.config.RoleActions.EnableSurecast);

        var surecastModes = this.GetSurecastModes();
        var surecastMode = this.config.RoleActions.SurecastMode;
        ImGui.SetNextItemWidth(200);
        if (ImGui.Combo(Loc.T(LocalizedStrings.RoleActions.SurecastMode, "Surecast Mode"), ref surecastMode, surecastModes, surecastModes.Length))
        {
            this.config.RoleActions.SurecastMode = surecastMode;
            this.save();
        }
        ImGui.TextDisabled(Loc.T(LocalizedStrings.RoleActions.SurecastModeDesc, "Knockbacks are content-specific. Manual recommended."));

        ConfigUIHelpers.EndDisabledGroup();

        ConfigUIHelpers.Spacing();

        // Rescue
        ConfigUIHelpers.SectionLabel(Loc.T(LocalizedStrings.RoleActions.RescueSection, "Rescue (Pull Party Member):"));

        ConfigUIHelpers.Toggle(Loc.T(LocalizedStrings.RoleActions.EnableRescue, "Enable Rescue"), () => this.config.RoleActions.EnableRescue, v => this.config.RoleActions.EnableRescue = v, null, this.save);

        if (this.config.RoleActions.EnableRescue)
        {
            ConfigUIHelpers.DangerText(Loc.T(LocalizedStrings.RoleActions.RescueWarning, "WARNING: Rescue can kill party members if misused!"));
        }
        ImGui.TextDisabled(Loc.T(LocalizedStrings.RoleActions.EnableRescueDesc, "Pulls party member to your position. Manual use only."));

        ConfigUIHelpers.EndIndent();
    }

    private void DrawModifierKeysSection()
    {
        if (!ConfigUIHelpers.SectionHeader(Loc.T("ui.config.modifier_keys.header", "Modifier Key Overrides")))
            return;

        ConfigUIHelpers.BeginIndent();

        ConfigUIHelpers.Toggle(
            Loc.T("ui.config.modifier_keys.enable", "Enable modifier-key overrides"),
            () => this.config.Input.EnableModifierOverrides,
            v => this.config.Input.EnableModifierOverrides = v,
            Loc.T("ui.config.modifier_keys.enable_desc",
                "Hold the burst key to dump cooldowns and gauge spenders immediately, ignoring burst pooling. Hold the conservative key to force pooling on. Default off because Shift and Ctrl are commonly held in chat or for game keybinds; an accidental override would dump cooldowns at the wrong moment."),
            this.save);

        if (!this.config.Input.EnableModifierOverrides)
        {
            ConfigUIHelpers.EndIndent();
            return;
        }

        var modifierNames = new[] { "None", "Shift", "Control", "Alt" };

        var burstKey = (int)this.config.Input.BurstOverrideKey;
        ImGui.SetNextItemWidth(160);
        if (ImGui.Combo(Loc.T("ui.config.modifier_keys.burst", "Burst override key"), ref burstKey, modifierNames, modifierNames.Length))
        {
            this.config.Input.BurstOverrideKey = (Daedalus.Config.ModifierKey)burstKey;
            this.save();
        }
        ImGui.TextDisabled(Loc.T("ui.config.modifier_keys.burst_desc",
            "While held: bypass burst pooling and phase-transition holds, fire cooldowns ASAP."));

        ConfigUIHelpers.Spacing();

        var conservativeKey = (int)this.config.Input.ConservativeOverrideKey;
        ImGui.SetNextItemWidth(160);
        if (ImGui.Combo(Loc.T("ui.config.modifier_keys.conservative", "Conservative override key"), ref conservativeKey, modifierNames, modifierNames.Length))
        {
            this.config.Input.ConservativeOverrideKey = (Daedalus.Config.ModifierKey)conservativeKey;
            this.save();
        }
        ImGui.TextDisabled(Loc.T("ui.config.modifier_keys.conservative_desc",
            "While held: force burst pooling on. Cooldowns and gauge spenders hold even when no imminent burst is detected."));

        if (this.config.Input.BurstOverrideKey != Daedalus.Config.ModifierKey.None
            && this.config.Input.BurstOverrideKey == this.config.Input.ConservativeOverrideKey)
        {
            ConfigUIHelpers.Spacing();
            ConfigUIHelpers.DangerText(Loc.T("ui.config.modifier_keys.same_key_warning",
                "Both keys are bound to the same modifier. Holding it cancels the override (treated as no override)."));
        }

        ConfigUIHelpers.EndIndent();
    }
}

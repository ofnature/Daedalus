using System.Collections.Generic;

namespace Daedalus.Config;

public sealed class DebugConfig
{
    public int ActionHistorySize { get; set; } = 100;

    /// <summary>Log each heal, oGCD and defensive decision (target, HP%, spell, reason) to the Dalamud log.</summary>
    public bool EnableVerboseLogging { get; set; } = false;

    /// <summary>
    /// Mirror the Debug Log tab to <c>daedalus-debug.log</c> in the plugin config directory (curated events only).
    /// </summary>
    public bool EnableDebugLogFile { get; set; } = true;

    /// <summary>
    /// Dump raw combat packets ([ActorControl] / [ScreenLog] fly-text lines) to the Debug Log and Dalamud log,
    /// for re-deriving packet layouts after a patch. Noisy.
    /// </summary>
    public bool DumpRawCombatPackets { get; set; } = false;

    /// <summary>Debug window section name to visible.</summary>
    public Dictionary<string, bool> DebugSectionVisibility { get; set; } = new()
    {
        // Overview tab
        ["GcdPlanning"] = true,
        ["QuickStats"] = true,

        // Healing tab
        ["SpellStatus"] = true,
        ["SpellSelection"] = true,
        ["HpPrediction"] = true,
        ["AoEHealing"] = true,
        ["RecentHeals"] = true,
        ["Kardia"] = true,
        ["ShadowHp"] = true,

        // Damage tab
        ["DpsRotationState"] = true,

        // Mitigation tab
        ["MitigationState"] = true,

        // Overheal tab
        ["OverhealSummary"] = true,
        ["OverhealBySpell"] = true,
        ["OverhealByTarget"] = true,
        ["OverhealTimeline"] = true,
        ["OverhealControls"] = true,

        // Actions tab
        ["GcdDetails"] = true,
        ["SpellUsage"] = true,
        ["ActionHistory"] = true,

        // Performance tab
        ["Statistics"] = true,
        ["Downtime"] = true,
    };
}

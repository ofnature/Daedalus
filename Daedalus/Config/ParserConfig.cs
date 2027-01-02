namespace Daedalus.Config;

/// <summary>Built-in DPS parser settings (Parser window and DpsMeterService).</summary>
public sealed class ParserConfig
{
    /// <summary>Off: no damage events are accumulated.</summary>
    public bool Enabled { get; set; } = true;

    /// <summary>No title bar, semi-transparent, compact rows.</summary>
    public bool BorderlessMode { get; set; } = false;

    /// <summary>In borderless mode, clicks pass through to the game.</summary>
    public bool ClickThrough { get; set; } = false;

    /// <summary>Hide the window while no encounter is running.</summary>
    public bool HideOutOfCombat { get; set; } = false;

    /// <summary>
    /// The game merges every DoT on a target into one tick. On: split it across casters by relative tick
    /// potency. Off: the damage shows only in the footer's "+N DoT?" counter.
    /// </summary>
    public bool EstimateSharedDotTicks { get; set; } = true;

    /// <summary>
    /// Broadcast this toon's parse over IPC/LAN (about every 2s in combat) and take other Daedalus toons' reports
    /// as authoritative. Needs the LAN coordinator.
    /// </summary>
    public bool ShareOverNetwork { get; set; } = true;

    /// <summary>Replace character names with mythological aliases.</summary>
    public bool ScrambleNames { get; set; } = false;

    /// <summary>Ended fights kept in the history dropdown.</summary>
    public int FightHistoryCount { get; set; } = 10;

    /// <summary>Whether the parser reopens on the healing tab.</summary>
    public bool ShowHealingTab { get; set; } = false;

    /// <summary>Headline raw healing instead of effective healing. Overheal % shows either way.</summary>
    public bool ShowRawHealing { get; set; } = false;
}

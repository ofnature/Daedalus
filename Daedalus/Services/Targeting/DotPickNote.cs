namespace Daedalus.Services.Targeting;

/// <summary>Debug-log line for a DoT aimed at a mob not attacking our side, the only DoT pick that can pull.</summary>
public static class DotPickNote
{
    /// <param name="itsTarget">What the mob is targeting: "nothing", "a player outside the party", …</param>
    public static string Describe(string name, ulong id, string via, bool ownCombatFlag, bool isHardTarget, string itsTarget)
        => $"DoT on a mob not attacking our side: {name} [{id:X}] via {via} — "
           + $"its combat flag {(ownCombatFlag ? "on" : "off")}, "
           + $"my hard target {(isHardTarget ? "yes" : "no")}, "
           + $"it targets {itsTarget}";
}

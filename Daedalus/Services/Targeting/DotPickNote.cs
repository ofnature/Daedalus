namespace Daedalus.Services.Targeting;

/// <summary>
/// The debug-log line for a DoT aimed at a mob that is not attacking our side — the only kind of DoT pick
/// that can pull something. Written so a report of "the healers dot random mobs" can be settled from the
/// healer's own log: which mob (by id, names repeat), which rule chose it, and what let it through.
/// </summary>
public static class DotPickNote
{
    /// <param name="name">The mob's name.</param>
    /// <param name="id">Its game object id.</param>
    /// <param name="via">The rule that chose it: a strategy name, or "explicit target".</param>
    /// <param name="ownCombatFlag">The mob carries its own in-combat flag.</param>
    /// <param name="isHardTarget">It is this character's hard target.</param>
    /// <param name="itsTarget">What the mob is targeting: "nothing", "a player outside the party", …</param>
    public static string Describe(string name, ulong id, string via, bool ownCombatFlag, bool isHardTarget, string itsTarget)
        => $"DoT on a mob not attacking our side: {name} [{id:X}] via {via} — "
           + $"its combat flag {(ownCombatFlag ? "on" : "off")}, "
           + $"my hard target {(isHardTarget ? "yes" : "no")}, "
           + $"it targets {itsTarget}";
}

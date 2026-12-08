using System;

namespace Daedalus.Services.Targeting;

/// <summary>
/// Keeps area attacks off mobs that are in no fight at all.
///
/// <para>
/// Where mobs stand close together, an area attack on the pack you are fighting clips the one standing next
/// to it, and it comes for whoever cast. Eureka Pagos, 2026-11-28: over two hours a Lord of Crowns (20 yalms
/// around the Astrologian herself), Gravity, Outburst, Ruin IV, Pom Muse and Mog of the Ages were each the
/// first thing to touch a mob that then joined the fight, and one such add split the party and wiped it.
/// </para>
///
/// <para>
/// Only <i>idle</i> mobs are protected: no combat flag of their own and no target. A mob a stranger is
/// fighting is already in a fight, so clipping it pulls nothing — FATEs and critical encounters keep their
/// area attacks. On by default (<c>Targeting.AvoidSplashOnIdleEnemies</c>); mob farming, where pulling
/// more is the point, turns it off.
/// </para>
/// </summary>
internal static class IdleSplashPolicy
{
    /// <summary>
    /// Is this mob in no fight at all? The player's own hard target is never idle — attacking it is
    /// deliberate, pulled or not — and neither is a striking dummy, which never fights back.
    /// </summary>
    internal static bool IsIdle(bool ownCombatFlag, bool hasTarget, bool isHardTarget, bool isTrainingDummy)
        => !ownCombatFlag && !hasTarget && !isHardTarget && !isTrainingDummy;

    /// <summary>
    /// How many enemies an area attack may be credited with. One that would clip an idle mob is worth a
    /// single target at most, so every "enough enemies for the area attack?" check falls back to the
    /// single-target line, while "is anything here at all?" checks still see the enemy.
    /// </summary>
    internal static int Credit(int hits, bool wouldClipIdle)
        => wouldClipIdle ? Math.Min(hits, 1) : hits;

    /// <summary>The debug-log line for a held area attack.</summary>
    internal static string Describe(string name, ulong id)
        => $"Area attack held: it would hit {name} [{id:X}], which is in no fight";
}

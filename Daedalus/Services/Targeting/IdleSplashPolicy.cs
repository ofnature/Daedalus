using System;

namespace Daedalus.Services.Targeting;

/// <summary>Keeps area attacks off idle mobs (no combat flag and no target). A stranger's mob is already fighting, so clipping it pulls nothing.
/// On by default (<c>Targeting.AvoidSplashOnIdleEnemies</c>); mob farming turns it off.</summary>
internal static class IdleSplashPolicy
{
    /// <summary>The player's hard target is never idle, and neither is a striking dummy.</summary>
    internal static bool IsIdle(bool ownCombatFlag, bool hasTarget, bool isHardTarget, bool isTrainingDummy)
        => !ownCombatFlag && !hasTarget && !isHardTarget && !isTrainingDummy;

    /// <summary>An attack that would clip an idle mob counts as one target at most, so area thresholds fall back to single target.</summary>
    internal static int Credit(int hits, bool wouldClipIdle)
        => wouldClipIdle ? Math.Min(hits, 1) : hits;

    /// <summary>The debug-log line for a held area attack.</summary>
    internal static string Describe(string name, ulong id)
        => $"Area attack held: it would hit {name} [{id:X}], which is in no fight";
}

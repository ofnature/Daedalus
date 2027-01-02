namespace Daedalus.Config;

/// <summary>
/// Which plugin is asked whether something else is moving the character. Daedalus's own movement stands
/// down while it is, and the gap-closer guard checks it before a dash. Separate from
/// <see cref="BossHandling"/> for setups where the mover is not the plugin reading the mechanics.
/// </summary>
public enum MovementPolling
{
    /// <summary>Whatever the mechanics engine is.</summary>
    MechanicsEngine = 0,

    /// <summary>BossMod Reborn's AI (<c>BossMod.AI.IsNavigating</c>), whatever the mechanics engine.</summary>
    BossMod = 1,

    /// <summary>Minerva (<c>Minerva.IsSteering</c>), whatever the mechanics engine.</summary>
    Minerva = 2,

    /// <summary>Only vnavmesh paths count as movement, so a stale steering flag cannot hold Daedalus's own movement.</summary>
    VnavmeshOnly = 3,
}

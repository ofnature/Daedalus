using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Common.Helpers;

public static class TankTargetingHelper
{
    /// <summary>
    /// <see cref="EnemyTargetingStrategy.CurrentTarget"/> when <see cref="TankConfig.IgnoreAddsWithCoTank"/> is on
    /// and a co-tank is present, so the tank ignores loose adds; otherwise the configured strategy.
    /// </summary>
    public static EnemyTargetingStrategy ResolveEnemyStrategy(
        TankConfig tank,
        EnemyTargetingStrategy configured,
        bool hasCoTank)
        => tank.IgnoreAddsWithCoTank && hasCoTank
            ? EnemyTargetingStrategy.CurrentTarget
            : configured;

    /// <summary>
    /// 3y reach plus both hitbox radii plus 0.5y slack, as the nav code models it. A target outside this
    /// goes to the gap-close and ranged branch instead of combo GCDs that fail range at dispatch.
    /// </summary>
    public static bool IsWithinMeleeReach(IGameObject player, IGameObject target)
    {
        var reach = 3f + player.HitboxRadius + target.HitboxRadius + 0.5f;
        return Vector3.DistanceSquared(player.Position, target.Position) <= reach * reach;
    }
}

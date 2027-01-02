using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace Daedalus.Rotation.ApolloCore.Helpers;

public static class DistanceHelper
{
    /// <summary>Range in yalms, center to center.</summary>
    public static bool IsInRange(Vector3 from, Vector3 to, float range)
        => Vector3.DistanceSquared(from, to) <= range * range;

    /// <summary>
    /// Target-circle AoE hit test: the circle extends radius (yalms) from the anchor's center and
    /// hits anything whose own hitbox touches it. The anchor's hitbox does not enlarge it (as RSR).
    /// </summary>
    public static bool IsWithinTargetCircleAoE(
        Vector3 anchorCenter, Vector3 candidate, float radius, float candidateHitboxRadius)
    {
        var effectiveRange = radius + candidateHitboxRadius;
        return Vector3.DistanceSquared(anchorCenter, candidate) <= effectiveRange * effectiveRange;
    }

    /// <summary>Range in yalms, center to center; hitboxes are not counted.</summary>
    public static bool IsInRange(IGameObject from, IGameObject to, float range)
        => IsInRange(from.Position, to.Position, range);

    public static float DistanceSquared(Vector3 from, Vector3 to)
        => Vector3.DistanceSquared(from, to);

    /// <summary>
    /// The game's own range and line-of-sight check, which counts both hitboxes.
    /// Result 0 is in range with LoS; 565 is in range but facing the wrong way.
    /// </summary>
    public static unsafe bool IsActionInRange(uint actionId, IGameObject player, IGameObject target)
    {
        try
        {
            var playerStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)player.Address;
            var targetStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)target.Address;
            if (playerStruct == null || targetStruct == null) return false;
            var result = ActionManager.GetActionInRangeOrLoS(actionId, playerStruct, targetStruct);
            return result is 0 or 565;
        }
        catch
        {
            return false;
        }
    }
}

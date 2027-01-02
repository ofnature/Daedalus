using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Shared formatting for combat target display in the debug window.
/// </summary>
public static class TargetingDebugHelper
{
    public static string FormatTargetInfo(IBattleChara? currentTarget, ITargetingService targetingService)
        => currentTarget?.Name?.TextValue
           ?? targetingService.GetUserEnemyTarget()?.Name?.TextValue
           ?? "None";

    public static IBattleChara? ResolveCombatTarget(
        IBattleChara? currentTarget,
        ITargetingService targetingService,
        IPlayerCharacter player)
        => currentTarget
           ?? targetingService.GetUserEnemyTarget()
           ?? targetingService.FindNearbyEnemy(25f, player);

    public static float GetHorizontalEdgeDistance(IGameObject from, IGameObject to)
    {
        var dx = from.Position.X - to.Position.X;
        var dz = from.Position.Z - to.Position.Z;
        return MathF.Max(0f, MathF.Sqrt(dx * dx + dz * dz) - from.HitboxRadius - to.HitboxRadius);
    }

    public static string FormatTargetDistance(IPlayerCharacter? player, IBattleChara? target)
    {
        if (player == null || target == null)
            return "None";

        var edgeDistance = GetHorizontalEdgeDistance(player, target);
        var meleeRange = PositionalMovementConstants.MeleeActionRangeYalms;
        return edgeDistance <= meleeRange
            ? $"{edgeDistance:F1}y edge (in melee)"
            : $"{edgeDistance:F1}y edge (melee {meleeRange:F1}y)";
    }
}

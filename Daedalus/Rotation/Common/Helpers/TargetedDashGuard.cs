using System.Numerics;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Safety guard for dashes aimed at a target (Phantom Kick). The navmesh answers whether there is floor at
/// the target, BossMod (<c>Hints.IsDashSafe</c>) whether the whole fixed-length dash crosses a telegraph.
/// A missing source does not block.
/// </summary>
public static class TargetedDashGuard
{
    /// <summary>Phantom Kick's dash length; BMR models it as a fixed 15y along the target direction.</summary>
    public const float PhantomKickDashYalms = 15f;

    /// <summary>Floor this far below the player at the landing point is a pit, not a step down.</summary>
    public const float MaxLandingDropYalms = 3.0f;

    /// <summary>Below this separation there is no travel worth checking.</summary>
    private const float MinTravelYalms = 0.1f;

    public static bool IsTargetedDashSafe(
        Vector3 playerPosition,
        Vector3 targetPosition,
        float dashYalms,
        IVNavService? vNav,
        IBossModSafetyService? bossModSafety)
    {
        var toTarget = targetPosition - playerPosition;
        toTarget.Y = 0f;
        var horizontal = toTarget.Length();
        if (horizontal < MinTravelYalms)
            return true;

        if (vNav is { IsAvailable: true, IsNavReady: true })
        {
            if (!vNav.TryGetFloorPoint(targetPosition, out var floor))
                return false;

            if (playerPosition.Y - floor.Y > MaxLandingDropYalms)
                return false;
        }

        if (bossModSafety is null)
            return true;

        var landing = playerPosition + toTarget / horizontal * dashYalms;
        if (!bossModSafety.IsSegmentSafe(playerPosition, landing))
            return false;

        return bossModSafety.QueryPositionSafety(targetPosition)
            is not (PositionSafety.Unsafe or PositionSafety.Imminent);
    }
}

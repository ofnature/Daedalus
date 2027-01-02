using Daedalus.Data;
using Daedalus.Services.Action;
using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.Common.RoleActionHelpers;

/// <summary>Level and cooldown gates for role actions; trigger logic stays in the rotation.</summary>
public static class RoleActionGates
{
    /// <summary>
    /// Automatic True North only goes in the last weave slot (GCD remaining at or below this, seconds),
    /// so a charge is not spent while the player can still walk to the positional. RSR's 0.63s clip
    /// guard plus one oGCD animation lock.
    /// </summary>
    public const float TrueNorthLastWeaveRemain = 1.35f;

    public static bool SwiftcastReady(IRotationContext ctx)
    {
        if (!ActionAvailability.MeetsLevelAndLearned(ctx.Player.Level, ctx.ActionService, RoleActions.Swiftcast)) return false;
        if (!ctx.ActionService.IsActionReady(RoleActions.Swiftcast.ActionId)) return false;
        return true;
    }

    /// <summary>IsActionReady already accounts for True North's charges.</summary>
    public static bool TrueNorthReady(IRotationContext ctx)
    {
        if (!ActionAvailability.MeetsLevelAndLearned(ctx.Player.Level, ctx.ActionService, RoleActions.TrueNorth)) return false;
        if (!ctx.ActionService.IsActionReady(RoleActions.TrueNorth.ActionId)) return false;
        return true;
    }
}

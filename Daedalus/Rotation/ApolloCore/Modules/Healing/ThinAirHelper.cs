using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Context;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.ApolloCore.Modules.Healing;

internal static class ThinAirHelper
{
    public static bool ShouldWaitForThinAir(IApolloContext context)
    {
        var config = context.Configuration;
        var player = context.Player;

        // IsActionReady reads true for an unlearned action (Thin Air is a level 58 quest unlock).
        if (!config.Buffs.EnableThinAir
            || !ActionAvailability.MeetsLevelAndLearned(player.Level, context.ActionService, WHMActions.ThinAir))
            return false;

        if (context.HasThinAir)
            return false;

        if (!context.ActionService.IsActionReady(WHMActions.ThinAir.ActionId))
            return false;

        return true;
    }
}

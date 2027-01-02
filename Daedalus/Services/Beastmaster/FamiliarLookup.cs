using System.Linq;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Beastmaster;

/// <summary>
/// The Beastmaster's summoned familiar, read from the world, so the rotation and the Debug window agree on whether a
/// beast is out.
/// </summary>
public static class FamiliarLookup
{
    /// <summary>One with Nature, granted by a summon; Tempered Release and Borrow both require it.</summary>
    public const uint OneWithNatureStatusId = 4601;

    /// <summary>An owned pet in the object table, like a Scholar's fairy.</summary>
    public static IBattleNpc? Find(IObjectTable objectTable, IPlayerCharacter player)
        => objectTable
            .OfType<IBattleNpc>()
            .FirstOrDefault(npc => npc.OwnerId == player.EntityId && npc.BattleNpcKind == BattleNpcSubKind.Pet);

    public static bool HasOneWithNature(IPlayerCharacter player)
    {
        if (player.StatusList is null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status != null && status.StatusId == OneWithNatureStatusId)
                return true;
        }

        return false;
    }
}

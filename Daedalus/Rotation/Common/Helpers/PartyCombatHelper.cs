using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Detects whether allies are in combat so the rotation can assist before the local player has aggro.
/// </summary>
internal static class PartyCombatHelper
{
    /// <summary>
    /// How near an ally in combat must be for their fight to count as ours; covers a large arena, not a zone.
    /// </summary>
    public const float PartyCombatRadiusYalms = 50f;

    /// <summary>
    /// True when a party member (or Trust ally) other than the player, within the radius, has <see cref="StatusFlags.InCombat"/>.
    /// </summary>
    public static bool IsAnyGroupMemberInCombat(
        IPlayerCharacter player,
        IPartyList partyList,
        IObjectTable objectTable)
    {
        if (partyList.Length > 0)
        {
            foreach (var member in partyList)
            {
                if (member.EntityId == player.EntityId)
                    continue;

                if (objectTable.SearchByEntityId(member.EntityId) is not IBattleChara chara)
                    continue;

                if (chara.IsDead)
                    continue;

                if (!IsWithinPartyCombatRadius(player, chara))
                    continue;

                if ((chara.StatusFlags & StatusFlags.InCombat) != 0)
                    return true;
            }

            return false;
        }

        // PartyList is empty in Trust content.
        foreach (var obj in objectTable)
        {
            if (!BasePartyHelper.IsValidTrustNpc(obj, out var npc, includeDead: false))
                continue;

            if (!IsWithinPartyCombatRadius(player, npc!))
                continue;

            if ((npc!.StatusFlags & StatusFlags.InCombat) != 0)
                return true;
        }

        return false;
    }

    public static bool IsWithinPartyCombatRadius(IPlayerCharacter player, IBattleChara ally)
        => System.Numerics.Vector3.DistanceSquared(player.Position, ally.Position)
           <= PartyCombatRadiusYalms * PartyCombatRadiusYalms;
}

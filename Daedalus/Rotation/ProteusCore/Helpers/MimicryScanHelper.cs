using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.ProteusCore.Helpers;

/// <summary>
/// Finds an ally of the wanted role for Aetheric Mimicry: the party first (Trust NPCs included), then any
/// nearby player, since in an all-BLU party everyone reads as DPS. Null when none is in range.
/// </summary>
public static class MimicryScanHelper
{
    public static IBattleChara? FindArchetypeAlly(
        CasterPartyHelper partyHelper,
        IPartyList partyList,
        IObjectTable objectTable,
        IPlayerCharacter player,
        BluRole role,
        System.Collections.Generic.ISet<ulong>? excludedTargets = null)
    {
        IBattleChara? best = null;
        var bestDistSq = BLUActions.AethericMimicry.Range * BLUActions.AethericMimicry.Range;

        foreach (var member in partyHelper.GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId) continue;
            if (member.CurrentHp == 0) continue;
            if (excludedTargets?.Contains(member.GameObjectId) == true) continue;

            var jobId = TrustPartyRoleHelper.ResolveJobId(member, partyList);
            if (!MatchesRole(jobId, role)) continue;

            var distSq = System.Numerics.Vector3.DistanceSquared(player.Position, member.Position);
            if (distSq <= bestDistSq)
            {
                best = member;
                bestDistSq = distSq;
            }
        }

        if (best != null)
            return best;

        foreach (var obj in objectTable)
        {
            if (obj is not IPlayerCharacter pc) continue;
            if (pc.EntityId == player.EntityId) continue;
            if (pc.CurrentHp == 0) continue;
            if (excludedTargets?.Contains(pc.GameObjectId) == true) continue;
            if (!MatchesRole(pc.ClassJob.RowId, role)) continue;

            var distSq = System.Numerics.Vector3.DistanceSquared(player.Position, pc.Position);
            if (distSq <= bestDistSq)
            {
                best = pc;
                bestDistSq = distSq;
            }
        }

        return best;
    }

    internal static bool MatchesRole(uint jobId, BluRole role) => role switch
    {
        BluRole.Tank => JobRegistry.IsTank(jobId),
        BluRole.Healer => JobRegistry.IsHealer(jobId),
        // DPS = any combat job that is neither tank nor healer.
        _ => jobId != 0 && !JobRegistry.IsTank(jobId) && !JobRegistry.IsHealer(jobId),
    };
}

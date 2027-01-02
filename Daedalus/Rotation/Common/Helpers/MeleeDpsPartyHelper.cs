using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;

namespace Daedalus.Rotation.Common.Helpers;

public class MeleeDpsPartyHelper : BasePartyHelper
{
    public MeleeDpsPartyHelper(IObjectTable objectTable, IPartyList partyList)
        : base(objectTable, partyList)
    {
    }

    public float GetHpPercent(IBattleChara character)
    {
        return GetRawHpPercent(character);
    }

    /// <summary>Party members within <paramref name="range"/> on the horizontal plane.</summary>
    public int CountMembersInRange(IPlayerCharacter player, float range)
    {
        var count = 0;
        var rangeSquared = range * range;

        foreach (var member in GetAllPartyMembers(player))
        {
            var dx = player.Position.X - member.Position.X;
            var dz = player.Position.Z - member.Position.Z;
            var distSq = dx * dx + dz * dz;

            if (distSq <= rangeSquared)
                count++;
        }

        return count;
    }

    public int CountInjuredMembers(IPlayerCharacter player, float threshold = 0.80f)
    {
        var count = 0;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (GetHpPercent(member) < threshold)
                count++;
        }
        return count;
    }

    /// <summary>Other party member in range whose job comes first in <paramref name="priorityJobs"/>.</summary>
    public IBattleChara? FindBuffTarget(IPlayerCharacter player, uint[] priorityJobs, float range = 12f)
    {
        var rangeSquared = range * range;
        IBattleChara? bestTarget = null;
        var bestPriority = -1;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId)
                continue;

            var dx = player.Position.X - member.Position.X;
            var dz = player.Position.Z - member.Position.Z;
            var distSq = dx * dx + dz * dz;

            if (distSq > rangeSquared)
                continue;

            var priority = GetJobPriority(member, priorityJobs);
            if (priority > bestPriority)
            {
                bestPriority = priority;
                bestTarget = member;
            }
        }

        return bestTarget;
    }

    /// <summary>Higher is better; 0 for jobs not in the list.</summary>
    private static int GetJobPriority(IBattleChara member, uint[] priorityJobs)
    {
        if (member is not IPlayerCharacter pc)
            return 0;

        var jobId = pc.ClassJob.RowId;
        for (var i = 0; i < priorityJobs.Length; i++)
        {
            if (jobId == priorityJobs[i])
                return priorityJobs.Length - i;
        }

        return 0;
    }
}

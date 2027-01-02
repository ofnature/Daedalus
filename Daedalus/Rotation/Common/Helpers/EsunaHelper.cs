using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Services.Debuff;

namespace Daedalus.Rotation.Common.Helpers;

public static class EsunaHelper
{
    /// <summary>Picks by debuff priority tier, then by shortest remaining time.</summary>
    public static (IBattleChara? target, uint statusId, DebuffPriority priority) FindBestTarget(
        IPlayerCharacter player,
        IEnumerable<IBattleChara> partyMembers,
        IDebuffDetectionService debuffService)
    {
        IBattleChara? bestTarget = null;
        uint bestStatusId = 0;
        var bestPriority = DebuffPriority.None;
        float bestRemainingTime = float.MaxValue;

        foreach (var member in partyMembers)
        {
            if (member.IsDead)
                continue;

            if (!DistanceHelper.IsInRange(player, member, RoleActions.Esuna.Range))
                continue;

            var (statusId, priority, remainingTime) = debuffService.FindHighestPriorityDebuff(member);

            if (priority == DebuffPriority.None)
                continue;

            if (priority < bestPriority ||
                (priority == bestPriority && remainingTime < bestRemainingTime))
            {
                bestTarget = member;
                bestStatusId = statusId;
                bestPriority = priority;
                bestRemainingTime = remainingTime;
            }
        }

        return (bestTarget, bestStatusId, bestPriority);
    }
}

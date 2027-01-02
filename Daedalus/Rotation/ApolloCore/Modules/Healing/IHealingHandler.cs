using Daedalus.Rotation.ApolloCore.Context;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.ApolloCore.Modules.Healing;

public interface IHealingHandler
{
    HealingPriority Priority { get; }

    string Name { get; }

    void CollectCandidates(IApolloContext context, RotationScheduler scheduler, bool isMoving);
}

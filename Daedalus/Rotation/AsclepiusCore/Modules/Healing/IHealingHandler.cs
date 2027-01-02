using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AsclepiusCore.Modules.Healing;

/// <summary>A Sage healing handler; priorities are per queue, oGCD and GCD numbered separately.</summary>
public interface IHealingHandler
{
    int Priority { get; }
    string Name { get; }
    void CollectCandidates(IAsclepiusContext context, RotationScheduler scheduler, bool isMoving);
}

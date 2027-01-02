using Daedalus.Rotation.AstraeaCore.Context;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AstraeaCore.Modules.Healing;

public interface IHealingHandler
{
    int Priority { get; }
    string Name { get; }
    bool TryExecute(IAstraeaContext context, bool isMoving);

    void CollectCandidates(IAstraeaContext context, RotationScheduler scheduler, bool isMoving) { }
}

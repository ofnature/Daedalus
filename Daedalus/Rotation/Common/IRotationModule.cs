using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.Common;

public interface IRotationModule<TContext> where TContext : IRotationContext
{
    /// <summary>Lower runs first.</summary>
    int Priority { get; }

    string Name { get; }

    /// <summary>Returns true if an action was executed.</summary>
    bool TryExecute(TContext context, bool isMoving);

    /// <summary>Scheduler path: pushes candidates into the scheduler in place of <see cref="TryExecute"/>.</summary>
    void CollectCandidates(TContext context, RotationScheduler scheduler, bool isMoving) { }

    /// <summary>Called every frame.</summary>
    void UpdateDebugState(TContext context);
}

public interface IHealerRotationModule<TContext> : IRotationModule<TContext>
    where TContext : IHealerRotationContext
{
}

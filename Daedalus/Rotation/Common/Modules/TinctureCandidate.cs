using Daedalus.Rotation.Common;
using Daedalus.Services.Consumables;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>Pre-pull candidate that uses a combat tincture for the opener.</summary>
public sealed class TinctureCandidate : IPrePullCandidate
{
    private readonly ITinctureDispatcher _dispatcher;

    public TinctureCandidate(ITinctureDispatcher dispatcher)
    {
        _dispatcher = dispatcher;
    }

    public bool TryDispatch(uint jobId, IRotationContext context)
    {
        return _dispatcher.TryDispatch(jobId, context.InCombat, prePullPhase: true);
    }
}

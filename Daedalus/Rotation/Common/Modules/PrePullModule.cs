using System.Collections.Generic;
using Daedalus.Rotation.Common;
using Daedalus.Services.Pull;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>
/// Runs registered pre-pull candidates in registration order while a pull intent is set.
/// One instance per rotation, owned by BaseRotation.
/// </summary>
public sealed class PrePullModule
{
    private readonly IPullIntentService _pullIntent;
    private readonly List<IPrePullCandidate> _candidates = new();

    public PrePullModule(IPullIntentService pullIntent)
    {
        _pullIntent = pullIntent;
    }

    public void Register(IPrePullCandidate candidate) => _candidates.Add(candidate);

    /// <summary>True if a candidate fired; the caller then treats this frame's oGCD slot as spent.</summary>
    public bool TryDispatch(uint jobId, IRotationContext context)
    {
        if (_pullIntent.Current == PullIntent.None) return false;
        foreach (var c in _candidates)
            if (c.TryDispatch(jobId, context)) return true;
        return false;
    }
}

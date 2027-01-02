namespace Daedalus.Services.Action;

/// <summary>How the global GCD recast (group 57) changed since the previous frame.</summary>
internal enum GcdRecastTransition
{
    None,

    Ended,

    /// <summary>
    /// Restarted with no idle frame between: the game fired a queued GCD on the frame the previous recast ended.
    /// </summary>
    Restarted,
}

/// <summary>
/// Tracks whether the submitted GCD started its recast and is far enough along to release the submit guard for
/// the queue window. Both <see cref="GcdRecastTransition.Ended"/> and <see cref="GcdRecastTransition.Restarted"/>
/// start a new cycle; missing the restart leaves the release latch set and the next GCD cannot be queued.
/// </summary>
internal sealed class GcdRecastCycleTracker
{
    /// <summary>Share of the submitted GCD's recast that must have elapsed before the guard is released.</summary>
    public const float MinRecastCompletionRatio = 0.85f;

    // A restart needs elapsed to drop and remaining to jump, so Total/Elapsed jitter is not read as one.
    // ActionService uses the same signal to flush the deferred GCD log.
    private const float RestartElapsedDrop = 0.05f;
    private const float RestartRemainingJump = 0.3f;

    private bool _wasActive;
    private float _prevElapsed;
    private float _prevRemaining;
    private bool _releasedThisCycle;

    public bool RecastSeenSinceSubmit { get; private set; }

    /// <summary>Highest recast elapsed since the submit or the start of the cycle.</summary>
    public float PeakElapsed { get; private set; }

    public float PeakTotal { get; private set; }

    public bool HasCompletedSubmittedRecast
        => RecastSeenSinceSubmit
           && PeakTotal > 0f
           && PeakElapsed >= PeakTotal * MinRecastCompletionRatio;

    public void OnSubmit()
    {
        RecastSeenSinceSubmit = false;
        PeakElapsed = 0f;
        PeakTotal = 0f;
    }

    /// <summary>Feeds one frame of recast group 57 (0-indexed).</summary>
    /// <param name="releaseGuard">True on the one frame per cycle the submit guard should be released.</param>
    public GcdRecastTransition Observe(bool active, float elapsed, float total, bool submitPending, out bool releaseGuard)
    {
        releaseGuard = false;

        var remaining = active ? total - elapsed : 0f;
        var transition = GcdRecastTransition.None;
        if (_wasActive && !active)
            transition = GcdRecastTransition.Ended;
        else if (_wasActive && active
                 && elapsed < _prevElapsed - RestartElapsedDrop
                 && remaining > _prevRemaining + RestartRemainingJump)
            transition = GcdRecastTransition.Restarted;

        if (transition != GcdRecastTransition.None)
        {
            // The outgoing recast's peaks would pass the 85% check at once and release the guard at the cycle's start.
            _releasedThisCycle = false;
            PeakElapsed = 0f;
            PeakTotal = 0f;
            RecastSeenSinceSubmit = false;
        }

        if (active && submitPending)
        {
            // On a restart this is the queued GCD's own recast, so it counts as committed right away.
            RecastSeenSinceSubmit = true;
            if (elapsed > PeakElapsed)
                PeakElapsed = elapsed;
            if (total > PeakTotal)
                PeakTotal = total;
        }

        // Once per cycle: after a release and submit reset the peaks, the still-active outgoing recast
        // refills them and would re-release every frame.
        if (submitPending && active && !_releasedThisCycle && HasCompletedSubmittedRecast)
        {
            releaseGuard = true;
            _releasedThisCycle = true;
        }

        _wasActive = active;
        _prevElapsed = active ? elapsed : 0f;
        _prevRemaining = remaining;
        return transition;
    }
}

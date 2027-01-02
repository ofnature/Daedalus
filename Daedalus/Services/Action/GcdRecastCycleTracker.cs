namespace Daedalus.Services.Action;

/// <summary>How the global GCD recast (group 57) changed since the previous frame.</summary>
internal enum GcdRecastTransition
{
    /// <summary>Same cycle (still rolling, or still idle).</summary>
    None,

    /// <summary>The recast went from active to inactive: the GCD is idle.</summary>
    Ended,

    /// <summary>
    /// The recast restarted with no idle frame in between: elapsed snapped back and the remaining time
    /// jumped up. This happens when the game fires a queued GCD on the same frame the previous recast ends.
    /// </summary>
    Restarted,
}

/// <summary>
/// Per-frame bookkeeping for "did the submitted GCD start its recast, and is it far enough along to
/// release the submit guard for the queue window". Pure state, no game reads, so the frame sequences
/// that matter can be unit tested.
/// <para>
/// A new recast cycle starts on either an <see cref="GcdRecastTransition.Ended"/> or a
/// <see cref="GcdRecastTransition.Restarted"/> edge. Only treating "Ended" as a new cycle left the
/// once-per-cycle release latch set after a seamless restart. The guard was then never released for
/// that cycle, and when the recast finally ended the stale guard reported the GCD that had just landed
/// as "submitted but not cast" (field 2026-11-05: about one in three GCDs on Beastmaster, Paladin and
/// Ninja, and the next GCD could not be queued).
/// </para>
/// </summary>
internal sealed class GcdRecastCycleTracker
{
    /// <summary>Share of the submitted GCD's recast that must have elapsed before the guard is released.</summary>
    public const float MinRecastCompletionRatio = 0.85f;

    // Same "real new cycle" signal ActionService uses to flush the deferred GCD log: elapsed has to snap
    // back AND the remaining time has to jump up, so Total/Elapsed jitter is not read as a restart.
    private const float RestartElapsedDrop = 0.05f;
    private const float RestartRemainingJump = 0.3f;

    private bool _wasActive;
    private float _prevElapsed;
    private float _prevRemaining;
    private bool _releasedThisCycle;

    /// <summary>True once the recast was seen active while a submit was pending.</summary>
    public bool RecastSeenSinceSubmit { get; private set; }

    /// <summary>Highest recast elapsed seen since the submit (or since the current cycle began).</summary>
    public float PeakElapsed { get; private set; }

    /// <summary>Highest recast total seen since the submit (or since the current cycle began).</summary>
    public float PeakTotal { get; private set; }

    /// <summary>Whether the recast seen since the submit is far enough along to queue the next GCD.</summary>
    public bool HasCompletedSubmittedRecast
        => RecastSeenSinceSubmit
           && PeakTotal > 0f
           && PeakElapsed >= PeakTotal * MinRecastCompletionRatio;

    /// <summary>A GCD submit was accepted: start tracking its commit from scratch.</summary>
    public void OnSubmit()
    {
        RecastSeenSinceSubmit = false;
        PeakElapsed = 0f;
        PeakTotal = 0f;
    }

    /// <summary>
    /// Feed one frame of recast group 57.
    /// </summary>
    /// <param name="active">Whether the recast group is active.</param>
    /// <param name="elapsed">Recast elapsed (ignored when inactive).</param>
    /// <param name="total">Recast total (ignored when inactive).</param>
    /// <param name="submitPending">Whether a GCD submit is currently latched.</param>
    /// <param name="releaseGuard">True on the one frame per cycle the submit guard should be released.</param>
    /// <returns>The transition seen this frame.</returns>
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
            // New cycle: re-arm the release latch and forget the outgoing recast's peaks, or they
            // would satisfy the 85% check straight away and release the guard at the cycle's start.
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

        // Release once per cycle. The latch matters: after a release + submit resets the peaks, the next
        // frame repopulates them from the still-active (~99% complete) outgoing recast, which would
        // otherwise re-satisfy the threshold and re-release every frame (the 17x Spinning Edge spam).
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

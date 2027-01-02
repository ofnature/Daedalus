using Daedalus.Services.Action;
using Xunit;

namespace Daedalus.Tests.Services.Action;

/// <summary>
/// Frame-by-frame tests for the GCD recast-cycle bookkeeping behind ActionService's submit guard.
/// Regression for the false "submitted but not cast" warnings (Beastmaster axe chain, field 2026-11-05):
/// when the game fired the queued GCD on the same frame the previous recast ended, recast group 57 never
/// read inactive, the release latch was never re-armed, and the guard stayed latched through the whole
/// recast until the stale guard reported the GCD that had just landed as dropped.
/// </summary>
public sealed class GcdRecastCycleTrackerTests
{
    private const float Frame = 1f / 60f;
    private const float Gcd = 2.5f;

    /// <summary>Tiny driver standing in for ActionService: owns the submit guard flag.</summary>
    private sealed class Driver
    {
        public readonly GcdRecastCycleTracker Tracker = new();
        public bool SubmitPending;
        public int Releases;

        public void Submit()
        {
            SubmitPending = true;
            Tracker.OnSubmit();
        }

        public GcdRecastTransition Frame(bool active, float elapsed = 0f, float total = Gcd)
        {
            var t = Tracker.Observe(active, elapsed, total, SubmitPending, out var release);
            if (release)
            {
                SubmitPending = false;
                Releases++;
            }
            return t;
        }

        /// <summary>Rolls an active recast from <paramref name="from"/> up to (not including) <paramref name="to"/>.</summary>
        public void Roll(float from, float to, float total = Gcd)
        {
            for (var e = from; e < to; e += GcdRecastCycleTrackerTests.Frame)
                Frame(active: true, e, total);
        }
    }

    /// <summary>Submit from idle, roll the first GCD to its queue window, and queue the next GCD.</summary>
    private static Driver FirstCycleWithNextGcdQueued()
    {
        var d = new Driver();
        d.Frame(active: false);
        d.Submit();
        d.Roll(0f, 2.2f);
        Assert.Equal(1, d.Releases);       // released at ~85% for the queue window
        Assert.False(d.SubmitPending);
        d.Submit();                         // next GCD queued at ~0.3s remaining
        d.Roll(2.2f, Gcd - 0.005f);
        return d;
    }

    [Fact]
    public void SeamlessRestart_IsReportedAsRestarted()
    {
        var d = new Driver();
        d.Frame(active: true, 2.48f);
        d.Frame(active: true, 2.495f);

        Assert.Equal(GcdRecastTransition.Restarted, d.Frame(active: true, 0.01f));
    }

    [Fact]
    public void SeamlessRestart_ReleasesGuardForTheNextQueueWindow()
    {
        var d = FirstCycleWithNextGcdQueued();

        // The queued GCD fires on the same frame the old recast ends: no inactive frame in between.
        Assert.Equal(GcdRecastTransition.Restarted, d.Frame(active: true, 0.01f));
        d.Roll(0.01f + Frame, Gcd - 0.005f);

        // The bug: the guard stayed latched for this whole recast and was reported as dropped at its end.
        Assert.Equal(2, d.Releases);
        Assert.False(d.SubmitPending);
    }

    [Fact]
    public void SeamlessRestart_CountsTheQueuedGcdAsCommittedButNotYetComplete()
    {
        var d = FirstCycleWithNextGcdQueued();

        d.Frame(active: true, 0.01f);

        // The new recast is the queued GCD's own, so it is seen — but the outgoing recast's ~100% peaks
        // must be gone, or the guard would release at the very start of the cycle (double-submit spam).
        Assert.True(d.Tracker.RecastSeenSinceSubmit);
        Assert.False(d.Tracker.HasCompletedSubmittedRecast);
        Assert.True(d.SubmitPending);
        Assert.Equal(0.01f, d.Tracker.PeakElapsed);
    }

    [Fact]
    public void SeamlessRestart_ReleaseWaitsUntil85PercentOfTheNewRecast()
    {
        var d = FirstCycleWithNextGcdQueued();
        d.Frame(active: true, 0.01f);

        d.Roll(0.01f + Frame, Gcd * GcdRecastCycleTrackerTests.MinRatio - Frame);
        Assert.Equal(1, d.Releases);

        d.Roll(Gcd * MinRatio, Gcd * MinRatio + 2 * Frame);
        Assert.Equal(2, d.Releases);
    }

    [Fact]
    public void IdleFrameRollover_StillStartsANewCycle()
    {
        var d = FirstCycleWithNextGcdQueued();

        Assert.Equal(GcdRecastTransition.Ended, d.Frame(active: false));
        Assert.False(d.Tracker.RecastSeenSinceSubmit);
        Assert.Equal(GcdRecastTransition.None, d.Frame(active: true, 0.01f));
        d.Roll(0.01f + Frame, Gcd - 0.005f);

        Assert.Equal(2, d.Releases);
    }

    [Fact]
    public void ElapsedJitter_IsNotARestart_AndDoesNotReleaseTwice()
    {
        var d = new Driver();
        d.Frame(active: false);
        d.Submit();
        d.Roll(0f, 2.2f);
        Assert.Equal(1, d.Releases);
        d.Submit();

        // Elapsed steps back a little without the remaining time jumping: jitter, not a new GCD.
        Assert.Equal(GcdRecastTransition.None, d.Frame(active: true, 2.13f));
        d.Roll(2.13f + Frame, Gcd - 0.005f);

        Assert.Equal(1, d.Releases);
        Assert.True(d.SubmitPending);
    }

    [Fact]
    public void QueueSubmitInTheOutgoingRecast_DoesNotReReleaseEveryFrame()
    {
        var d = new Driver();
        d.Frame(active: false);
        d.Submit();
        d.Roll(0f, 2.2f);
        d.Submit();

        // The outgoing recast is ~90-100% done and now repopulates the peaks; the per-cycle latch must hold.
        d.Roll(2.2f, Gcd - 0.005f);

        Assert.Equal(1, d.Releases);
        Assert.True(d.SubmitPending);
        Assert.True(d.Tracker.HasCompletedSubmittedRecast);
    }

    [Fact]
    public void FirstActivationFromIdle_IsNotARestart()
    {
        var d = new Driver();
        d.Frame(active: false);
        d.Submit();

        Assert.Equal(GcdRecastTransition.None, d.Frame(active: true, 0.01f));
        Assert.True(d.Tracker.RecastSeenSinceSubmit);
    }

    [Fact]
    public void SeamlessRestart_IntoALongerCastRecast_IsDetected()
    {
        var d = FirstCycleWithNextGcdQueued();

        // Instant GCD (2.5s) straight into a cast GCD with a 2.8s recast.
        Assert.Equal(GcdRecastTransition.Restarted, d.Frame(active: true, 0.01f, total: 2.8f));
        d.Roll(0.01f + Frame, 2.8f - 0.005f, total: 2.8f);

        Assert.Equal(2, d.Releases);
    }

    [Fact]
    public void SeamlessRestart_WithNoSubmitPending_LeavesNothingSeen()
    {
        var d = new Driver();
        d.Frame(active: true, 2.49f);

        Assert.Equal(GcdRecastTransition.Restarted, d.Frame(active: true, 0.01f));
        Assert.False(d.Tracker.RecastSeenSinceSubmit);
        Assert.Equal(0f, d.Tracker.PeakTotal);
    }

    private const float MinRatio = GcdRecastCycleTracker.MinRecastCompletionRatio;
}

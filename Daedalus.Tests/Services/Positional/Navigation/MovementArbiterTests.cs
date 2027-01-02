using System;
using System.Numerics;
using Moq;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Tests.Services.Positional.Navigation;

public class MovementArbiterTests
{
    private readonly Mock<IVNavService> _inner = new();
    private readonly Mock<IBossModSafetyService> _bossMod = new();
    private bool _yieldEnabled = true;
    private DateTime _now = new(2026, 7, 5, 12, 0, 0, DateTimeKind.Utc);

    private static readonly Vector3 DestA = new(10f, 0f, 10f);
    private static readonly Vector3 DestB = new(20f, 0f, 20f);

    public MovementArbiterTests()
    {
        // Calm defaults: BMR loaded, no danger, vNav idle, submissions succeed.
        _bossMod.Setup(x => x.IsAvailable).Returns(true);
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(0);
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
        _bossMod.Setup(x => x.NextDamageInSeconds).Returns(float.MaxValue);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);
        _bossMod.Setup(x => x.BmrNaviTarget).Returns((Vector3?)null);

        _inner.Setup(x => x.IsPathRunning).Returns(false);
        _inner.Setup(x => x.IsPathfindInProgress).Returns(false);
        _inner.Setup(x => x.PathfindAndMoveTo(It.IsAny<Vector3>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Queued);
        _inner.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Queued);
    }

    private MovementArbiter CreateArbiter()
        => new(_inner.Object, _bossMod.Object, () => _yieldEnabled, () => _now);

    private void Advance(double seconds) => _now = _now.AddSeconds(seconds);

    [Fact]
    public void Submit_WhenBmrUnavailable_DelegatesQueued()
    {
        _bossMod.Setup(x => x.IsAvailable).Returns(false);
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        var result = arbiter.PathfindAndMoveCloseTo(DestA, 0.35f);

        Assert.Equal(VNavMoveResult.Queued, result);
        _inner.Verify(x => x.PathfindAndMoveCloseTo(DestA, 0.35f, false), Times.Once);
    }

    [Fact]
    public void BeginFrame_DangerWithOwnedRunningPath_StopsExactlyOnce()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();

        _inner.Verify(x => x.Stop(), Times.Once);
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        Assert.Equal(MovementSuppression.BmrDanger, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void Submit_ZonesFarFromActivation_DoesNotSuppress()
    {
        // Zones appear at cast start, 5-7s before activation on trash, so only an imminent activation or BMR
        // steering suppresses.
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(2);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(5.3f);

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
    }

    [Fact]
    public void Steering_StickyAcrossNavigatingFlicker_KeepsSuppressing()
    {
        var arbiter = CreateArbiter();

        // BMR re-steering every 0.3s (the follow micro-adjust flicker) never leaves a gap for a walk-in.
        for (var i = 0; i < 6; i++)
        {
            _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
            arbiter.BeginFrame();
            _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
            Advance(0.3);
            arbiter.BeginFrame();
            Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
            Assert.Equal(MovementSuppression.BmrNavigating, arbiter.Snapshot.Suppression);
        }

        // Cast-hold stays short: 0.3s after a nav frame casters are still held, past 0.75s they aren't.
        Advance(0.5);
        arbiter.BeginFrame();
        Assert.False(arbiter.IsExternalMovementActive);
    }

    // BMR follows nobody, so after a dodge Daedalus walks back in.

    [Fact]
    public void WalkIn_BmrQuietPastSettle_GrantedInsideStickyWindow()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);

        // 1.1s after BMR's last nav frame: inside the 3s sticky, but BMR has stopped.
        Advance(1.1);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
    }

    [Fact]
    public void WalkIn_BmrQuietUnderSettle_Denied()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);

        Advance(0.8);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        Assert.Equal(MovementSuppression.BmrNavigating, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void WalkIn_GrantedInsideSticky_IsNotStoppedByTheStickyAlone()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
        Advance(1.1);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        Advance(0.3);
        arbiter.BeginFrame();
        _inner.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void WalkIn_BmrSteersAgain_StopsThePathAndBacksOff()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
        Advance(1.1);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        // The next dodge starts 0.5s into the walk: the path yields at once and the backoff doubles.
        Advance(0.5);
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        _inner.Verify(x => x.Stop(), Times.Once);
        _inner.Setup(x => x.IsPathRunning).Returns(false);
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);

        Advance(1.1); // past the 1s settle, inside the escalated 1.5s
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));

        Advance(0.5); // 1.6s quiet
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void WalkIn_FlickeringReSteer_EscalatesOncePerGrant()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        // Two raw onsets inside the 2s trigger escalate once (0.75 to 1.5), not twice (to 3.0).
        foreach (var _ in new[] { 1, 2 })
        {
            Advance(0.4);
            _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
            arbiter.BeginFrame();
            Advance(0.1);
            _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
            arbiter.BeginFrame();
        }

        Advance(1.6);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void WalkIn_ZoneAboutToLandInsideTheSticky_Denied()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
        Advance(1.1);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        Assert.Equal(MovementSuppression.BmrDanger, arbiter.Snapshot.Suppression);
    }

    [Theory]
    [InlineData("navigating")]
    [InlineData("zoneActivation")]
    [InlineData("nextDamage")]
    public void Submit_EachDangerSignal_IndependentlySuppresses(string signal)
    {
        switch (signal)
        {
            case "navigating":
                _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
                break;
            case "zoneActivation":
                _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.4f);
                break;
            case "nextDamage":
                _bossMod.Setup(x => x.NextDamageInSeconds).Returns(1.4f);
                break;
        }

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        _inner.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void BeginFrame_DangerWithForeignPath_NeverStops()
    {
        // A path is running that the arbiter did not grant (AutoDuty, manual, /vnav).
        _inner.Setup(x => x.IsPathRunning).Returns(true);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        _inner.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void Submit_AfterDangerClears_WaitsOutRegrabCooldown()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();

        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);
        Advance(0.4); // inside the 0.75s cooldown
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        Assert.Equal(MovementSuppression.RegrabCooldown, arbiter.Snapshot.Suppression);

        Advance(0.5); // now 0.9s past danger
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
    }

    [Fact]
    public void Submit_WithinRepathInterval_SuppressedThenAllowed()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        // Path finished instantly (vNav idle) so only the interval rule applies.
        Advance(0.2);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));

        Advance(0.15); // 0.35s since grant
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void Submit_OwnedPathWithinCommitmentWindow_CannotBeReplaced()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        Advance(0.4); // past repath interval (0.3) but inside commitment (0.5)
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
        Assert.Equal(MovementSuppression.PathCommitment, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void Submit_OwnedPathNearDuplicateDestination_Suppressed()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        Advance(0.6); // past both interval and commitment
        arbiter.BeginFrame();

        // 0.5y from the running goal is below the 0.75y delta, so the current path stays.
        var nearDuplicate = DestA + new Vector3(0.5f, 0f, 0f);
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(nearDuplicate, 0.35f));
        Assert.Equal(MovementSuppression.DestinationDelta, arbiter.Snapshot.Suppression);

        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void Stop_AlwaysDelegatesAndClearsOwnership()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(1);
        arbiter.BeginFrame();

        // Stop passes through even under danger.
        arbiter.Stop();
        _inner.Verify(x => x.Stop(), Times.Once);

        // Ownership cleared: a later foreign path is not stopped on danger.
        _inner.Invocations.Clear();
        _inner.Setup(x => x.IsPathRunning).Returns(true);
        arbiter.BeginFrame();
        _inner.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void Submit_YieldDisabled_IgnoresDangerButKeepsRateLimits()
    {
        _yieldEnabled = false;
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(5);
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        // Churn protection still applies without BMR yield.
        Advance(0.1);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
        Assert.Equal(MovementSuppression.RepathInterval, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void IsExternalMovementActive_OnlyWhenBmrActuallySteering()
    {
        var arbiter = CreateArbiter();

        // Danger without a nav target (an unavoidable raidwide) does not flag external movement, which holds
        // caster hard-casts.
        _bossMod.Setup(x => x.NextDamageInSeconds).Returns(1.0f);
        arbiter.BeginFrame();
        Assert.False(arbiter.IsExternalMovementActive);

        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        Assert.True(arbiter.IsExternalMovementActive);
    }

    [Fact]
    public void Regrab_GrantInterruptedByDanger_DoublesCooldown()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        // Danger onset 1s after the grant, inside the 2s backoff trigger: the cooldown escalates to 1.5s.
        Advance(1.0);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();

        // Danger clears; the base cooldown (0.75s) would re-grab, the escalated one still holds.
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);
        Advance(1.0); // 1.0s of calm: past 0.75 base, inside escalated 1.5
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
        Assert.Equal(MovementSuppression.RegrabCooldown, arbiter.Snapshot.Suppression);

        Advance(0.6); // 1.6s of calm: past the escalated 1.5s
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void Regrab_BackoffResetsAfterSustainedCalm()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        // Escalate once (grant interrupted).
        Advance(1.0);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);

        // 5s+ of continuous calm resets the backoff to base.
        Advance(5.5);
        arbiter.BeginFrame();

        // New danger episode, then calm: a grab at 0.9s means the cooldown is 0.75 again.
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);
        Advance(0.9);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void ArcIntent_DuringStickySteeeringOnly_Granted()
    {
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        // BMR steering without real danger: arcs run, BMR keeps range and Daedalus owns the angle.
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));

        // Range-keeping still yields fully.
        Advance(0.4); // clear the repath interval from the arc grant
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
        Assert.Equal(MovementSuppression.BmrNavigating, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void ArcIntent_SteeringWithZonesLive_Denied()
    {
        // BMR steering while forbidden zones exist is a dodge, so the steering-only carve-out does not apply.
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(2);
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Suppressed,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        Assert.Equal(MovementSuppression.BmrNavigating, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void OwnedArcPath_SteeringWithZonesLive_StoppedForTheDodge()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(1);
        arbiter.BeginFrame();

        _inner.Verify(x => x.Stop(), Times.Once);
    }

    [Fact]
    public void OwnedArcPath_SteeringOnlyNoZones_KeepsRunning()
    {
        // Steering without zones (follow or range adjust) never stops a 0.4s arc hop.
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();

        _inner.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void ArcIntent_RealDangerImminent_Denied()
    {
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.Equal(VNavMoveResult.Suppressed,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        Assert.Equal(MovementSuppression.BmrDanger, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void ArcIntent_RealDangerRegrabCooldown_Denied()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);

        Advance(0.4); // inside the 0.75s regrab after REAL danger
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        Assert.Equal(MovementSuppression.RegrabCooldown, arbiter.Snapshot.Suppression);

        Advance(0.5);
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
    }

    [Fact]
    public void ArcIntent_SteeringDrivenRegrab_NotDenied()
    {
        // Steering refreshes the general danger clock every frame, so the arc regrab keys off the real-danger
        // clock.
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Advance(1.0);
        arbiter.BeginFrame(); // still steering → _lastDangerUtc = now

        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
    }

    [Fact]
    public void ArcIntent_ChurnRulesStillApply()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));

        Advance(0.2); // inside the 0.3s repath interval
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Suppressed,
            arbiter.PathfindAndMoveCloseTo(DestB, 0.35f, MovementIntent.PositionalArc));
        Assert.Equal(MovementSuppression.RepathInterval, arbiter.Snapshot.Suppression);
    }

    [Fact]
    public void BeginFrame_SteeringOnly_DoesNotStopArcIntentPath()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();

        // A mid-hop arc survives steering-only danger.
        _inner.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void BeginFrame_RealDanger_StopsArcIntentPath()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued,
            arbiter.PathfindAndMoveCloseTo(DestA, 0.35f, MovementIntent.PositionalArc));
        _inner.Setup(x => x.IsPathRunning).Returns(true);

        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);
        arbiter.BeginFrame();

        _inner.Verify(x => x.Stop(), Times.Once);
    }

    [Fact]
    public void DestinationMemory_NearDuplicateAfterCompletion_Denied()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        // The path completed at once: ownership cleared, but the grant is remembered.
        Advance(0.35); // past the repath interval, inside the 1s memory
        arbiter.BeginFrame();
        var nearDuplicate = DestA + new Vector3(0.2f, 0f, 0f); // 0.1-0.2y creep
        Assert.Equal(VNavMoveResult.Suppressed, arbiter.PathfindAndMoveCloseTo(nearDuplicate, 0.35f));
        Assert.Equal(MovementSuppression.DestinationDelta, arbiter.Snapshot.Suppression);

        // A real correction (the mob moved) passes at once.
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestB, 0.35f));
    }

    [Fact]
    public void DestinationMemory_ExpiresAfterWindow()
    {
        var arbiter = CreateArbiter();
        arbiter.BeginFrame();
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(DestA, 0.35f));

        Advance(1.1); // memory window (1.0s) expired
        arbiter.BeginFrame();
        var nearDuplicate = DestA + new Vector3(0.2f, 0f, 0f);
        Assert.Equal(VNavMoveResult.Queued, arbiter.PathfindAndMoveCloseTo(nearDuplicate, 0.35f));
    }

    [Fact]
    public void PassThroughReads_DelegateToInner()
    {
        _inner.Setup(x => x.IsAvailable).Returns(true);
        _inner.Setup(x => x.IsNavReady).Returns(true);
        _inner.Setup(x => x.IsPathRunning).Returns(true);
        _inner.Setup(x => x.IsPathfindInProgress).Returns(true);
        _inner.Setup(x => x.SnapToFloor(DestA)).Returns(DestB);

        var arbiter = CreateArbiter();

        Assert.True(arbiter.IsAvailable);
        Assert.True(arbiter.IsNavReady);
        Assert.True(arbiter.IsPathRunning);
        Assert.True(arbiter.IsPathfindInProgress);
        Assert.Equal(DestB, arbiter.SnapToFloor(DestA));
    }

    // The cast-hold signal is sticky: a cast queued in a one-frame navigating flicker is dropped as "Cannot use yet."
    [Fact]
    public void CastHold_BridgesNavigatingFlicker()
    {
        var arbiter = CreateArbiter();
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(true);
        arbiter.BeginFrame();
        Assert.True(arbiter.IsExternalMovementActive);

        // The raw signal drops for a flicker frame 0.4s later, inside the 0.75s cast-hold sticky.
        _bossMod.Setup(x => x.IsBmrNavigating).Returns(false);
        Advance(0.4);
        arbiter.BeginFrame();
        Assert.True(arbiter.IsExternalMovementActive);

        // 1.0s after the last real navigating frame: sticky expired, casters may hard-cast again.
        Advance(0.6);
        arbiter.BeginFrame();
        Assert.False(arbiter.IsExternalMovementActive);
    }

    [Fact]
    public void CastHold_ZoneActivationImminent_HoldsBeforeSteeringStarts()
    {
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(1);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(1.0f);

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.True(arbiter.IsExternalMovementActive);
    }

    [Fact]
    public void CastHold_ZoneActivationFar_DoesNotHold()
    {
        // Zones appear at cast start, 5-7s out.
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(2);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(5.3f);

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.False(arbiter.IsExternalMovementActive);
    }

    [Fact]
    public void CastHold_RaidwideDamageOnly_DoesNotHold()
    {
        // NextDamageIn also fires on raidwides nobody dodges.
        _bossMod.Setup(x => x.NextDamageInSeconds).Returns(1.0f);

        var arbiter = CreateArbiter();
        arbiter.BeginFrame();

        Assert.False(arbiter.IsExternalMovementActive);
    }
}

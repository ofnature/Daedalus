using System.Numerics;
using Moq;
using Daedalus.Data;
using Daedalus.Services.Action;
using Daedalus.Services.Positional;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Tests.Services.Positional.Navigation;

public class PositionalMovementServiceTests
{
    private readonly Mock<IMovementArbiter> _vNav = new();
    private readonly Mock<IBossModSafetyService> _bossMod = new();
    private readonly Mock<IActionService> _action = new();
    private readonly TestAnticipationProvider _anticipation = new();

    public PositionalMovementServiceTests()
    {
        _bossMod.Setup(x => x.ShouldAbortMovement()).Returns(false);
        _bossMod.Setup(x => x.QueryPositionSafety(It.IsAny<Vector3>(), It.IsAny<float>()))
            .Returns(PositionSafety.Safe);
        _bossMod.Setup(x => x.IsSegmentSafe(It.IsAny<Vector3>(), It.IsAny<Vector3>())).Returns(true);

        _action.Setup(x => x.GcdRemaining).Returns(2.0f);
        _action.Setup(x => x.IsCasting).Returns(false);
        _action.Setup(x => x.AnimationLockRemaining).Returns(0f);

        _vNav.Setup(x => x.IsPathRunning).Returns(false);
        _vNav.Setup(x => x.IsPathfindInProgress).Returns(false);
        _vNav.Setup(x => x.SnapToFloor(It.IsAny<Vector3>())).Returns<Vector3>(v => v);
        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Queued);
        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Queued);
    }

    [Fact]
    public void Update_BeginUpdateSnapshotCalledEachTick()
    {
        var service = CreateService();
        _anticipation.Next = null;

        service.Update(CreateRequest());

        _bossMod.Verify(x => x.BeginUpdateSnapshot(), Times.Once);
    }

    [Fact]
    public void Update_WhenAnticipatedAndSafe_QueuesVNavMove()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        service.Update(CreateRequest());

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), MovementIntent.PositionalArc, false), Times.Once);
    }

    [Fact]
    public void Update_WhenUnsafe_SkipsWithoutStalling()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _bossMod.Setup(x => x.QueryPositionSafety(It.IsAny<Vector3>(), It.IsAny<float>()))
            .Returns(PositionSafety.Unsafe);

        service.Update(CreateRequest());

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhenGcdBudgetExhausted_SkipsMove()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.GcdRemaining).Returns(0.10005f);

        service.Update(CreateRequest());

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("would clip GCD", service.State.SkipReason);
    }

    [Fact]
    public void Update_WhenGcdReady_QueuesPositionalMove()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.GcdRemaining).Returns(0f);

        service.Update(CreateRequest());

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), MovementIntent.PositionalArc, false), Times.Once);
    }

    [Fact]
    public void Update_WhenAnimationLockHigh_AllowsMoveForInstantCastJob()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.AnimationLockRemaining).Returns(0.45f);

        service.Update(CreateRequest(allowMovementDuringActionLock: true));

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), MovementIntent.PositionalArc, false), Times.Once);
    }

    [Fact]
    public void Update_WhenNotInCombat_DoesNotStopUserVNavPath()
    {
        var service = CreateService();
        _vNav.Setup(x => x.IsPathRunning).Returns(true);

        service.Update(CreateRequest() with { InCombat = false });

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void Update_WhenLeavingCombat_StopsOwnedVNavPath()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        service.Update(CreateRequest());
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        service.Update(CreateRequest() with { InCombat = false });

        _vNav.Verify(x => x.Stop(), Times.Once);
        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
    }

    [Fact]
    public void Update_WhenTelegraphAppears_AbortsRunningPath()
    {
        var service = CreateService();
        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        _bossMod.Setup(x => x.ShouldAbortMovement()).Returns(true);

        service.Update(CreateRequest());

        Assert.Equal(PositionalMovementPhase.Aborted, service.State.Phase);
        _vNav.Verify(x => x.Stop(), Times.Once);
    }

    [Fact]
    public void Update_WhenAlreadyAtRear_SkipsMove()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        service.Update(CreateRequest(anticipationContext: ctx));

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("already at positional", service.State.SkipReason);
    }

    // With a boundary bias above 0, being in the right arc is not enough: the player drifts back
    // to the biased anchor so the next flank/rear swap stays a short hop.

    private const float TenDegreesRadians = 10f * System.MathF.PI / 180f;

    [Fact]
    public void Update_InArcButOffAnchor_DriftsBackToAnchor()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        // Target faces +Z; (0,0,-5) is the rear arc center, about 3y off the anchor at 145 degrees.
        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), MovementIntent.PositionalArc, false), Times.Once);
    }

    [Fact]
    public void Update_InArcAtAnchor_IdlesWithoutMoving()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        // The anchor: boundary 135 degrees plus 10 of bias on the 5y stand ring (hitbox 2 + offset 3).
        var anchorAngle = (135f + 10f) * System.MathF.PI / 180f;
        var anchor = new Vector3(System.MathF.Sin(anchorAngle) * 5f, 0f, System.MathF.Cos(anchorAngle) * 5f);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = anchor,
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("at anchor", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_OffAnchorButCampingOff_NoDriftChurn()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        // With bias 0, being in the arc is enough.
        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("already at positional", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_DriftBlockedWhenItWouldClipGcd()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.GcdRemaining).Returns(0.10005f); // sliver of budget → any move clips

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("at anchor", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_DriftDestinationRespectsSafetyVeto()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _bossMod.Setup(x => x.QueryPositionSafety(It.IsAny<Vector3>(), It.IsAny<float>()))
            .Returns(PositionSafety.Unsafe);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_InFlightArcPathHeldThroughClipGate_NoMidHopStop()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        // A new drift would clip the GCD now, but a running path is kept to completion.
        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        _action.Setup(x => x.GcdRemaining).Returns(0.10005f);
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.Stop(), Times.Never);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Once);
    }

    [Fact]
    public void Update_RunningHopHeldWhenTargetTurnsSlightly()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var request = CreateRequest();
        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        // A 0.15 rad turn moves the destination about 0.75y on the 5y ring, inside the 1.0y hold tolerance.
        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        var turned = request with
        {
            Target = new PositionalMovementTarget(Vector3.Zero, 2f, 0.15f, false),
        };
        service.Update(turned);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.Stop(), Times.Never);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Once);
    }

    [Fact]
    public void Update_DriftRetriggerHasCooldown_NoAnchorChasing()
    {
        var service = CreateService();
        var now = new DateTime(2026, 7, 20, 12, 0, 0, DateTimeKind.Utc);
        service.UtcNow = () => now;
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };

        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        // 1s later the drift is still on cooldown.
        now = now.AddSeconds(1);
        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("at anchor", service.State.SkipReason);

        now = now.AddSeconds(2);
        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Exactly(2));
    }

    // AllowMovementDuringActionLock covers animation lock only, never a cast bar.

    [Fact]
    public void Update_WhileCasting_NeverQueuesMovement()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.IsCasting).Returns(true);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx, allowMovementDuringActionLock: true) with
        {
            PlayerPosition = new Vector3(0f, 0f, -5f),
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("casting", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_CastStartMidHop_StopsOwnedPath()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var request = CreateRequest();
        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        // A cast starting mid-hop stops the path, or moving would cancel the cast.
        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        _action.Setup(x => x.IsCasting).Returns(true);
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("casting", service.State.SkipReason);
        _vNav.Verify(x => x.Stop(), Times.Once);
    }

    // A hazarded anchor falls back to the mirror-side anchor, then the arc center.

    [Fact]
    public void Update_PrimaryAnchorHazarded_FallsBackToMirrorAnchor()
    {
        Vector3? queued = null;
        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()))
            .Callback<Vector3, float, MovementIntent, bool>((d, _, _, _) => queued = d)
            .Returns(VNavMoveResult.Queued);

        // The hazard covers the +X half, which holds the player-side anchor.
        _bossMod.Setup(x => x.QueryPositionSafety(It.Is<Vector3>(v => v.X > 0.5f), It.IsAny<float>()))
            .Returns(PositionSafety.Unsafe);

        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var request = CreateRequest() with
        {
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        // The mirror-side anchor is at -145 degrees, X < 0.
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        Assert.NotNull(queued);
        Assert.True(queued!.Value.X < 0f, $"expected mirror-side (X<0) destination, got {queued}");
    }

    [Fact]
    public void Update_AllArcSpotsHazarded_SkipsWithReason()
    {
        _bossMod.Setup(x => x.QueryPositionSafety(It.IsAny<Vector3>(), It.IsAny<float>()))
            .Returns(PositionSafety.Unsafe);

        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var request = CreateRequest() with
        {
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Contains("arc spots hazarded", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_ParkedOnMirrorAnchor_CountsAsAtAnchor()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        // Parked on the mirror anchor (-145 degrees on the 5y ring), which counts as home.
        var mirrorAngle = -(135f + 10f) * System.MathF.PI / 180f;
        var mirror = new Vector3(System.MathF.Sin(mirrorAngle) * 5f, 0f, System.MathF.Cos(mirrorAngle) * 5f);

        var ctx = BaseAnticipationContext with { IsAtRear = true };
        var request = CreateRequest(anticipationContext: ctx) with
        {
            PlayerPosition = mirror,
            PositionalBoundaryBiasRadians = TenDegreesRadians,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("at anchor", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void AnchorGeometry_FlankRearSwapIsAShortHop()
    {
        // With 10 degrees of bias the two anchors sit 20 degrees apart: 2 * 5 * sin(10) = 1.74y.
        var common = new PositionalStandRequest(
            PlayerPosition: new Vector3(3.5f, 0f, -3.5f), // near the +X boundary
            PlayerHitboxRadius: 0.5f,
            TargetPosition: Vector3.Zero,
            TargetHitboxRadius: 2f,
            TargetRotationRadians: 0f,
            RequiredPositional: PositionalType.Rear,
            StandRadiusOffset: 3f,
            BoundaryBiasRadians: TenDegreesRadians);

        var rearAnchor = PositionalStandCalculator.Calculate(common);
        var flankAnchor = PositionalStandCalculator.Calculate(common with { RequiredPositional = PositionalType.Flank });

        var hop = Vector3.Distance(rearAnchor, flankAnchor);
        Assert.InRange(hop, 0.5f, 2.0f);
    }

    [Fact]
    public void Update_WhenMaintainAndHuggingTarget_DoesNotBackOff()
    {
        var service = CreateService();
        _anticipation.Next = null;

        // z=1 is inside the max-melee ring; maintenance only ever moves in.
        var request = CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 1f) };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhenMaintainButAlreadyAtMaxMelee_SkipsWithoutMoving()
    {
        var service = CreateService();
        _anticipation.Next = null;

        // The default z=5 is on the max-melee ring for a 2y-hitbox target.
        var request = CreateRequest() with { MaintainMaxMelee = true };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhenMaintainAndTooFar_QueuesApproach()
    {
        var service = CreateService();
        _anticipation.Next = null; // no positional arc — maintenance only

        // z=8 is past the 5.5 band edge and the 6.0 approach trigger.
        var request = CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 8f) };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), false), Times.Once);
    }

    [Fact]
    public void Update_WhenMaintainAndJustOutsideRing_LeavesInPlace()
    {
        var service = CreateService();
        _anticipation.Next = null;

        // z=5.3 is past the 5.0 ring but inside the vNav Flex band [4.5, 5.5].
        var request = CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 5.3f) };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhenMaintainDisabledAndHugging_DoesNotMove()
    {
        var service = CreateService();
        _anticipation.Next = null;

        var request = CreateRequest() with { MaintainMaxMelee = false, PlayerPosition = new Vector3(0f, 0f, 1f) };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhenPositionalDisabledButMaintainOnAndTooFar_StillApproaches()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        var request = CreateRequest() with
        {
            EnableMovement = false,
            MaintainMaxMelee = true,
            PlayerPosition = new Vector3(0f, 0f, 8f),
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), false), Times.Once);
    }

    [Fact]
    public void Update_WhenTargetChasesPlayer_SuppressesBackoff()
    {
        var service = CreateService();
        _anticipation.Next = null;

        var request = CreateRequest() with
        {
            MaintainMaxMelee = true,
            PlayerPosition = new Vector3(0f, 0f, 1f),
            MaxMeleeTarget = new PositionalMovementTarget(Vector3.Zero, 2f, 0f, false),
            MaxMeleeTargetFollowsPlayer = true,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhenTargetChasesPlayerButTooFar_StillApproaches()
    {
        var service = CreateService();
        _anticipation.Next = null;

        var request = CreateRequest() with
        {
            MaintainMaxMelee = true,
            PlayerPosition = new Vector3(0f, 0f, 8f),
            MaxMeleeTarget = new PositionalMovementTarget(Vector3.Zero, 2f, 0f, false),
            MaxMeleeTargetFollowsPlayer = true,
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), false), Times.Once);
    }

    [Fact]
    public void Update_MaintainAnchorsToCurrentTargetNotPositionalTarget()
    {
        var service = CreateService();
        _anticipation.Next = null;

        // The positional target is next to the player, but the max-melee target is on the ring.
        var request = CreateRequest() with
        {
            MaintainMaxMelee = true,
            Target = new PositionalMovementTarget(new Vector3(0f, 0f, 4.5f), 2f, 0f, false),
            MaxMeleeTarget = new PositionalMovementTarget(Vector3.Zero, 2f, 0f, false),
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_MaintainFollowsCurrentTargetWhenHugging_NoBackOff()
    {
        var service = CreateService();
        _anticipation.Next = null;

        var request = CreateRequest() with
        {
            MaintainMaxMelee = true,
            Target = new PositionalMovementTarget(Vector3.Zero, 2f, 0f, false),
            MaxMeleeTarget = new PositionalMovementTarget(new Vector3(0f, 0f, 4.5f), 2f, 0f, false),
        };
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void Update_WhileAsyncPathfinding_HoldsWithoutReissuingMove()
    {
        var service = CreateService();
        _anticipation.Next = null;

        service.Update(CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 8f) });
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        // vNav is still pathfinding: the path is not running yet, but the move must not be reissued.
        _vNav.Setup(x => x.IsPathRunning).Returns(false);
        _vNav.Setup(x => x.IsPathfindInProgress).Returns(true);
        service.Update(CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 8f) });

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Once);
    }

    [Fact]
    public void Update_WithLargerFlex_WidensGraceBandAndSuppresses()
    {
        var service = CreateService();
        _anticipation.Next = null;

        // z=6.5 is outside the band [4.5, 5.5] at flex 0.5 and inside [3.0, 7.0] at flex 2.0.
        var moved = CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 6.5f), VNavFlex = 0.5f };
        service.Update(moved);
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        var suppressed = CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 6.5f), VNavFlex = 2.0f };
        service.Update(suppressed);
        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
    }

    [Fact]
    public void Update_WhileApproachingAndInsideBand_HoldsPathInsteadOfStopping()
    {
        var service = CreateService();
        _anticipation.Next = null;

        service.Update(CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 8f) });
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);

        // Inside the band but short of the ring: the running path is kept.
        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        service.Update(CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 5.3f) });

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void Update_WhenArbiterSuppresses_SkipsWithoutStopChurn()
    {
        var service = CreateService();
        _anticipation.Next = null;

        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Suppressed);

        service.Update(CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 8f) });

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("movement yielded to BossMod", service.State.SkipReason);
        _vNav.Verify(x => x.Stop(), Times.Never);
    }

    [Fact]
    public void Update_AfterSuppressionLifts_ResumesApproach()
    {
        var service = CreateService();
        _anticipation.Next = null;
        var request = CreateRequest() with { MaintainMaxMelee = true, PlayerPosition = new Vector3(0f, 0f, 8f) };

        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Suppressed);
        service.Update(request);
        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);

        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Queued);
        service.Update(request);

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), false), Times.Exactly(2));
    }

    [Fact]
    public void Update_WhenMaxMeleePathRunning_ReplacesWithPositionalArc()
    {
        var service = CreateService();
        _action.Setup(x => x.GcdRemaining).Returns(0f);

        service.Update(CreateRequest() with
        {
            EnableMovement = false,
            MaintainMaxMelee = true,
            PlayerPosition = new Vector3(0f, 0f, 8f),
        });
        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        Assert.Equal("max melee maintenance", service.State.SkipReason);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), false), Times.Once);

        _vNav.Invocations.Clear();
        _vNav.Setup(x => x.IsPathRunning).Returns(true);
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);

        service.Update(CreateRequest());

        _vNav.Verify(x => x.Stop(), Times.Once);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), MovementIntent.PositionalArc, false), Times.Once);
        Assert.Equal(PositionalType.Rear, service.State.TargetZone);
    }

    [Fact]
    public void Update_ArcSuppressedByArbiter_SkipsWithYieldReason()
    {
        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()))
            .Returns(VNavMoveResult.Suppressed);

        service.Update(CreateRequest());

        Assert.Equal(PositionalMovementPhase.Skipped, service.State.Phase);
        Assert.Equal("movement yielded to BossMod", service.State.SkipReason);
    }

    [Fact]
    public void Update_ArcDestination_MatchesMaxMeleeRing()
    {
        // The arc ring must equal the max-melee ring (5.0y here), or each finished hop triggers a walk-in.
        Vector3? queued = null;
        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()))
            .Callback<Vector3, float, MovementIntent, bool>((d, _, _, _) => queued = d)
            .Returns(VNavMoveResult.Queued);

        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.GcdRemaining).Returns(0f);

        service.Update(CreateRequest());

        Assert.NotNull(queued);
        var maxMeleeRing = PositionalStandCalculator.MaxMeleeStandDistance(2f, 0.5f);
        Assert.Equal(maxMeleeRing, queued!.Value.Length(), 0.01f);
    }

    [Fact]
    public void Update_WithBoundaryBias_ArcDestinationNearBoundary()
    {
        // 10 degrees of bias with the player on +X puts the rear stand at 145 degrees off facing.
        Vector3? queued = null;
        _vNav.Setup(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<MovementIntent>(), It.IsAny<bool>()))
            .Callback<Vector3, float, MovementIntent, bool>((d, _, _, _) => queued = d)
            .Returns(VNavMoveResult.Queued);

        var service = CreateService();
        _anticipation.Next = new PositionalAnticipation(PositionalType.Rear, 7481, PositionalAnticipationReason.ComboSetup);
        _action.Setup(x => x.GcdRemaining).Returns(0f);

        service.Update(CreateRequest() with
        {
            PlayerPosition = new Vector3(5f, 0f, 0f),
            PositionalBoundaryBiasRadians = MathF.PI / 18f,
        });

        Assert.NotNull(queued);
        var angleDeg = MathF.Atan2(queued!.Value.X, queued.Value.Z) * 180f / MathF.PI;
        Assert.Equal(145f, angleDeg, 0.5f);
    }

    private sealed class TestAnticipationProvider : IPositionalAnticipationProvider
    {
        public PositionalAnticipation? Next { get; set; }

        public PositionalAnticipation? GetAnticipatedPositional(in PositionalAnticipationContext context) => Next;
    }

    // The clock is frozen because the drift cooldown reads UtcNow: with a live clock, two Update
    // calls could land past AnchorDriftMinIntervalSeconds under a loaded suite and queue an extra path.
    private PositionalMovementService CreateService()
        => new(_vNav.Object, _bossMod.Object) { UtcNow = () => FrozenNow };

    private static readonly DateTime FrozenNow = new(2026, 7, 20, 12, 0, 0, DateTimeKind.Utc);

    // Stand distance here: 2 + 0.5 + 3 - 0.5 = 5.0y.

    private void SetupGapCloser(uint charges = 1)
    {
        _anticipation.Next = null;
        _action.Setup(x => x.CanExecuteOgcd).Returns(true);
        _action.Setup(x => x.GetCurrentCharges(NINActions.Shukuchi.ActionId)).Returns(charges);
        _action.Setup(x => x.ExecuteGroundTargetedOgcd(NINActions.Shukuchi, It.IsAny<Vector3>()))
            .Returns(true);
    }

    private PositionalMovementUpdateRequest GapCloserRequest(float playerZ) =>
        CreateRequest() with
        {
            MaintainMaxMelee = true,
            PlayerPosition = new Vector3(0f, 0f, playerZ),
            ReturnGapCloser = NINActions.Shukuchi,
        };

    [Fact]
    public void MaxMelee_FarAndSafe_TeleportsInsteadOfWalking()
    {
        var service = CreateService();
        SetupGapCloser();

        service.Update(GapCloserRequest(playerZ: 22f)); // 17y past the ring, dest within 20y

        Assert.Equal(PositionalMovementPhase.Moving, service.State.Phase);
        _action.Verify(x => x.ExecuteGroundTargetedOgcd(NINActions.Shukuchi, It.IsAny<Vector3>()), Times.Once);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    [Fact]
    public void MaxMelee_ShortGap_WalksInsteadOfBurningACharge()
    {
        var service = CreateService();
        SetupGapCloser();

        service.Update(GapCloserRequest(playerZ: 7f)); // 2y past the ring — not worth a charge

        _action.Verify(x => x.ExecuteGroundTargetedOgcd(It.IsAny<Daedalus.Models.Action.ActionDefinition>(), It.IsAny<Vector3>()), Times.Never);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Once);
    }

    [Fact]
    public void MaxMelee_NoCharges_FallsBackToWalking()
    {
        var service = CreateService();
        SetupGapCloser(charges: 0);

        service.Update(GapCloserRequest(playerZ: 22f));

        _action.Verify(x => x.ExecuteGroundTargetedOgcd(It.IsAny<Daedalus.Models.Action.ActionDefinition>(), It.IsAny<Vector3>()), Times.Never);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Once);
    }

    [Fact]
    public void MaxMelee_UnsafeDestination_NeitherTeleportsNorWalks()
    {
        var service = CreateService();
        SetupGapCloser();
        _bossMod.Setup(x => x.QueryPositionSafety(It.IsAny<Vector3>(), It.IsAny<float>()))
            .Returns(PositionSafety.Unsafe);

        service.Update(GapCloserRequest(playerZ: 22f));

        _action.Verify(x => x.ExecuteGroundTargetedOgcd(It.IsAny<Daedalus.Models.Action.ActionDefinition>(), It.IsAny<Vector3>()), Times.Never);
        _vNav.Verify(x => x.PathfindAndMoveCloseTo(It.IsAny<Vector3>(), It.IsAny<float>(), It.IsAny<bool>()), Times.Never);
    }

    private PositionalMovementUpdateRequest CreateRequest(
        PositionalAnticipationContext? anticipationContext = null,
        bool allowMovementDuringActionLock = false)
    {
        return new PositionalMovementUpdateRequest(
            AnticipationProvider: _anticipation,
            AnticipationContext: anticipationContext ?? BaseAnticipationContext,
            PlayerPosition: new Vector3(0f, 0f, 5f),
            PlayerHitboxRadius: 0.5f,
            Target: new PositionalMovementTarget(
                Position: Vector3.Zero,
                HitboxRadius: 2f,
                RotationRadians: 0f,
                HasPositionalImmunity: false),
            ActionService: _action.Object,
            InCombat: true,
            AllowMovementDuringActionLock: allowMovementDuringActionLock,
            VNavFlex: 0.5f);
    }

    private static PositionalAnticipationContext BaseAnticipationContext => new(
        LastComboAction: SAMActions.Jinpu.ActionId,
        PlayerLevel: 100,
        HasTrueNorth: false,
        TargetHasPositionalImmunity: false,
        IsAtRear: false,
        IsAtFlank: false);
}

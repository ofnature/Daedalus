using System;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus;
using Daedalus.Rotation.Phantom;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>
/// Dashing toward the boss or rooting in place can undo a dodge. Both are answered from movement facts read
/// through BossHandlingRouter.
/// </summary>
public sealed class DodgeSteeringGuardTests
{
    private static GapCloserSafetyService Service(
        Func<bool>? steering, out Mock<IBattleNpc> target, bool safeGapCloser = true)
    {
        var config = new Configuration();
        config.Targeting.SafeGapCloser = safeGapCloser;
        config.Targeting.PauseWhenNoTarget = false;

        // The service resolves the target as IBattleNpc.
        target = new Mock<IBattleNpc>();
        var targets = new Mock<ITargetManager>();
        targets.SetupGet(t => t.Target).Returns(target.Object);

        return new GapCloserSafetyService(config, targets.Object) { ExternalSteering = steering };
    }

    private static GapCloserSafetyService ServiceOnGround(float secondsSafe, out Mock<IBattleNpc> target)
    {
        var service = Service(() => false, out target);
        service.SecondsSafeHere = () => secondsSafe;
        return service;
    }

    [Fact]
    public void SteeringADodge_HoldsTheGapCloser()
    {
        var service = Service(() => true, out var target);
        Assert.True(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    // A dash roots the character, so ground that expires before it ends holds it even while nothing steers.
    [Fact]
    public void GroundThatExpiresBeforeTheDashEnds_HoldsTheGapCloser()
    {
        var service = ServiceOnGround(0.4f, out var target);
        Assert.True(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
        Assert.Contains("roots", service.LastBlockReason);
    }

    [Fact]
    public void GroundThatOutlastsTheDash_LetsItThrough()
    {
        var service = ServiceOnGround(6f, out var target);
        Assert.False(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    // Ground that is safe to stand on says nothing about where the dash lands.
    [Fact]
    public void JustArrivedSomewhereSafe_StillWillNotDashIntoTheBoss()
    {
        var service = ServiceOnGround(6f, out var target);
        service.LandingSafe = (_, _) => false;
        Assert.True(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
        Assert.Contains("land", service.LastBlockReason ?? string.Empty);
    }

    [Fact]
    public void AClearLanding_LetsItThrough()
    {
        var service = ServiceOnGround(6f, out var target);
        service.LandingSafe = (_, _) => true;
        Assert.False(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    [Fact]
    public void TheLandingAskedAboutIsTheTargets()
    {
        var service = ServiceOnGround(6f, out var target);
        var player = new Mock<IPlayerCharacter>();
        player.SetupGet(p => p.Position).Returns(new System.Numerics.Vector3(1f, 0f, 2f));
        target.SetupGet(t => t.Position).Returns(new System.Numerics.Vector3(10f, 0f, 20f));
        (System.Numerics.Vector3 From, System.Numerics.Vector3 To)? asked = null;
        service.LandingSafe = (from, to) => { asked = (from, to); return true; };

        service.ShouldBlockGapCloser(target.Object, player.Object);

        Assert.Equal((new System.Numerics.Vector3(1f, 0f, 2f), new System.Numerics.Vector3(10f, 0f, 20f)), asked);
    }

    // The dash stops at the target's hitbox: a 3.5y boss and a 0.5y player land 4y short of the centre.
    [Fact]
    public void TheLandingIsAtTheTargetsHitbox()
    {
        var service = ServiceOnGround(6f, out var target);
        var player = new Mock<IPlayerCharacter>();
        player.SetupGet(p => p.Position).Returns(new System.Numerics.Vector3(0f, 0f, 14f));
        player.SetupGet(p => p.HitboxRadius).Returns(0.5f);
        target.SetupGet(t => t.Position).Returns(new System.Numerics.Vector3(0f, 0f, 0f));
        target.SetupGet(t => t.HitboxRadius).Returns(3.5f);
        System.Numerics.Vector3? asked = null;
        service.LandingSafe = (_, to) => { asked = to; return true; };

        service.ShouldBlockGapCloser(target.Object, player.Object);

        Assert.NotNull(asked);
        Assert.Equal(4f, asked!.Value.Z, 3);
        Assert.Equal(0f, asked.Value.X, 3);
    }

    [Fact]
    public void InsideTheHitbox_TheLandingIsWhereThePlayerStands()
        => Assert.Equal(new System.Numerics.Vector3(1f, 0f, 2f),
            GapCloserSafetyService.GapCloserLanding(new System.Numerics.Vector3(1f, 0f, 2f), new System.Numerics.Vector3(2f, 0f, 3f), 4f));

    [Fact]
    public void NoLandingCheckWired_ChangesNothing()
    {
        var service = ServiceOnGround(6f, out var target);
        Assert.False(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    [Fact]
    public void TheHoldSaysWhy()
    {
        var service = Service(() => true, out var target);
        service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object);
        Assert.Contains("steering", service.LastBlockReason ?? string.Empty);
    }

    // With no mechanics plugin wired, gap closers stay usable.
    [Fact]
    public void NoEngineWired_DoesNotHold()
    {
        var service = Service(null, out var target);
        Assert.False(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    [Fact]
    public void NotSteering_DoesNotHold()
    {
        var service = Service(() => false, out var target);
        Assert.False(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    [Fact]
    public void MasterToggleOff_NeverHolds()
    {
        var service = Service(() => true, out var target, safeGapCloser: false);
        Assert.False(service.ShouldBlockGapCloser(target.Object, new Mock<IPlayerCharacter>().Object));
    }

    // Occult Jump (49077) has no cast bar but roots for two seconds in the air.
    [Fact]
    public void OccultJump_RootsForTwoSeconds()
        => Assert.Equal(2.0f, PhantomBandRules.RootSeconds(49077));

    // A non-zero default would put every phantom action behind the stand-still gate.
    [Theory]
    [InlineData(49079u)]   // Lance, the other Dragoon damage action
    [InlineData(41595u)]   // Phantom Kick
    [InlineData(49086u)]   // Occult Missile
    [InlineData(0u)]
    public void EverythingElse_IsNotRooted(uint actionId)
        => Assert.Equal(0f, PhantomBandRules.RootSeconds(actionId));

    // A root is held like a cast: the stand-still window covers the GCD wait plus the lock.
    [Fact]
    public void TheStandCoversTheGcdWaitAndTheRoot()
    {
        var root = PhantomBandRules.RootSeconds(49077);
        Assert.Equal(1.4f + root, PhantomBandRules.StillSecondsForCast(1.4f, isGcd: true, castSeconds: root), 3);
    }
}

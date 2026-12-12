using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.AstraeaCore.Modules.Healing;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AstraeaCore.Modules.Healing;

/// <summary>
/// A placed Earthly Star is set off early when a mob that is in no fight comes near it.
/// <para>
/// Eureka Hydatos, 2026-12-12: the check made when the star is placed says nothing about the 20 seconds it
/// then sits there. Of 65 stars in one afternoon, three burst by themselves on a mob nobody was fighting,
/// one of them on a pack of three that went for the Astrologian.
/// </para>
/// </summary>
public class EarthlyStarTripwireTests
{
    private static readonly Vector3 Star = new(10f, 0f, 20f);

    private readonly EarthlyStarDetonationHandler _handler = new();

    [Theory]
    [InlineData(false, true, true)]    // close, not yet inside: burst now, while it still hits nothing new
    [InlineData(true, true, false)]    // already inside: bursting now is the pull, only sooner
    [InlineData(false, false, false)]  // nothing near: the star keeps for the party
    public void BurstsEarly_OnlyWhileTheMobIsStillOutside(bool insideReach, bool insideTripwire, bool expected)
        => Assert.Equal(expected,
            EarthlyStarDetonationHandler.ShouldBurstBeforeIdleMobArrives(insideReach, insideTripwire));

    [Fact]
    public void AnUnpulledMobNearTheStar_SetsItOff_WithAHealthyParty()
    {
        var (context, scheduler, _) = PlacedStar(idleInReach: false, idleInTripwire: true);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Single(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == ASTActions.StellarDetonation.ActionId);
    }

    [Fact]
    public void AnUnpulledMobAlreadyInsideTheStar_LeavesItAlone()
    {
        var (context, scheduler, _) = PlacedStar(idleInReach: true, idleInTripwire: true);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void NothingNearTheStar_LeavesItForTheParty()
    {
        var (context, scheduler, _) = PlacedStar(idleInReach: false, idleInTripwire: false);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectOgcdQueue());
    }

    /// <summary>The burst and the tripwire are both measured from where the star stands, not from the caster.</summary>
    [Fact]
    public void AsksAboutTheStarsOwnReachAndTheTripwireAroundIt()
    {
        var (context, scheduler, targeting) = PlacedStar(idleInReach: false, idleInTripwire: false);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            AreaSplash.Circle(20f), Star, 0UL, It.IsAny<IPlayerCharacter>()), Times.Once);
        targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            AreaSplash.Circle(28f), Star, 0UL, It.IsAny<IPlayerCharacter>()), Times.Once);
    }

    /// <summary>A hurt party sets a mature star off as before; the mobs around it are not asked about.</summary>
    [Fact]
    public void AHurtParty_StillDetonatesAMatureStar_WithoutAsking()
    {
        var (context, scheduler, targeting) = PlacedStar(
            idleInReach: false, idleInTripwire: false, mature: true, partyHurt: true);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Single(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == ASTActions.StellarDetonation.ActionId);
        targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            It.IsAny<AreaSplash>(), It.IsAny<Vector3>(), It.IsAny<ulong>(), It.IsAny<IPlayerCharacter>()),
            Times.Never);
    }

    private static (Daedalus.Rotation.AstraeaCore.Context.AstraeaContext Context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler Scheduler,
        Mock<ITargetingService> Targeting)
        PlacedStar(bool idleInReach, bool idleInTripwire, bool mature = false, bool partyHurt = false)
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        config.Astrologian.EarthlyStarDetonateThreshold = 0.85f;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.StellarDetonation.ActionId)).Returns(true);

        var star = AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: true, isStarMature: mature);
        star.Setup(x => x.StarPosition).Returns(Star);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.SplashWouldPullIdleEnemy(
                AreaSplash.Circle(20f), It.IsAny<Vector3>(), It.IsAny<ulong>(), It.IsAny<IPlayerCharacter>()))
            .Returns(idleInReach);
        targeting.Setup(x => x.SplashWouldPullIdleEnemy(
                AreaSplash.Circle(28f), It.IsAny<Vector3>(), It.IsAny<ulong>(), It.IsAny<IPlayerCharacter>()))
            .Returns(idleInTripwire);

        var context = AstraeaTestContext.Create(
            config: config,
            partyHelper: partyHurt
                ? AstraeaTestContext.CreatePartyWithInjured(healthyCount: 0, injuredCount: 4)
                : AstraeaTestContext.CreatePartyWithInjured(healthyCount: 4, injuredCount: 0),
            actionService: actionService,
            earthlyStarService: star,
            targetingService: targeting,
            level: 100,
            canExecuteOgcd: true);

        return (context, SchedulerFactory.CreateForTest(actionService), targeting);
    }
}

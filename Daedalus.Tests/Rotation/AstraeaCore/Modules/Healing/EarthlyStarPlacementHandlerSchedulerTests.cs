using System.Numerics;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.AstraeaCore.Modules.Healing;
using Daedalus.Services.Action;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AstraeaCore.Modules.Healing;

/// <summary>
/// The candidate needs GroundPosition set (TargetId 0) so the scheduler uses ExecuteGroundTargetedOgcd.
/// </summary>
public class EarthlyStarPlacementHandlerSchedulerTests
{
    private readonly EarthlyStarPlacementHandler _handler = new();

    [Fact]
    public void CollectCandidates_PartyLowHp_PushesGroundTargetedCandidate()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        config.Astrologian.StarPlacement = Daedalus.Config.EarthlyStarPlacementStrategy.OnSelf;
        config.Astrologian.EarthlyStarDetonateThreshold = 0.85f;

        var earthlyStarService = AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: false);
        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EarthlyStar.ActionId)).Returns(true);

        // Party at 60% HP, below the 85% threshold.
        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 0, injuredCount: 4);

        var context = AstraeaTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            earthlyStarService: earthlyStarService,
            level: 100,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        var queue = scheduler.InspectOgcdQueue();
        var starCandidate = Assert.Single(queue, c => c.Behavior.Action.ActionId == ASTActions.EarthlyStar.ActionId);

        Assert.NotNull(starCandidate.GroundPosition);
        Assert.Equal(0ul, starCandidate.TargetId);
    }

    [Fact]
    public void CollectCandidates_StarAlreadyPlaced_PushesNothing()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;

        var earthlyStarService = AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: true);
        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);

        var context = AstraeaTestContext.Create(
            config: config,
            actionService: actionService,
            earthlyStarService: earthlyStarService,
            level: 100,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == ASTActions.EarthlyStar.ActionId);
    }

    [Fact]
    public void CollectCandidates_ManualPlacementStrategy_PushesNothing()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        config.Astrologian.StarPlacement = Daedalus.Config.EarthlyStarPlacementStrategy.Manual;

        var earthlyStarService = AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: false);
        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EarthlyStar.ActionId)).Returns(true);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 0, injuredCount: 4);

        var context = AstraeaTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            earthlyStarService: earthlyStarService,
            level: 100,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == ASTActions.EarthlyStar.ActionId);
    }

    [Fact]
    public void CollectCandidates_PartyHealthy_NoRaidwide_PushesNothing()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        config.Astrologian.StarPlacement = Daedalus.Config.EarthlyStarPlacementStrategy.OnSelf;
        config.Astrologian.EarthlyStarDetonateThreshold = 0.50f; // Strict — party at 100% won't trigger.

        var earthlyStarService = AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: false);
        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EarthlyStar.ActionId)).Returns(true);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 4, injuredCount: 0);

        var context = AstraeaTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            earthlyStarService: earthlyStarService,
            level: 100,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == ASTActions.EarthlyStar.ActionId);
    }

    private static (Daedalus.Rotation.AstraeaCore.Context.AstraeaContext Context, Daedalus.Rotation.Common.Scheduling.RotationScheduler Scheduler)
        HurtPartyWithStarReady(bool idleMobInTheBurst)
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        config.Astrologian.StarPlacement = Daedalus.Config.EarthlyStarPlacementStrategy.OnSelf;
        config.Astrologian.EarthlyStarDetonateThreshold = 0.85f;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EarthlyStar.ActionId)).Returns(true);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.SplashWouldPullIdleEnemy(
                It.IsAny<Daedalus.Services.Targeting.AreaSplash>(), It.IsAny<Vector3>(), It.IsAny<ulong>(),
                It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()))
            .Returns(idleMobInTheBurst);

        var context = AstraeaTestContext.Create(
            config: config,
            partyHelper: AstraeaTestContext.CreatePartyWithInjured(healthyCount: 0, injuredCount: 4),
            actionService: actionService,
            earthlyStarService: AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: false),
            targetingService: targeting,
            level: 100,
            canExecuteOgcd: true);

        return (context, SchedulerFactory.CreateForTest(actionService));
    }

    // The star bursts over 20 yalms and can pull a mob standing behind the party.
    [Fact]
    public void CollectCandidates_BurstWouldHitAnUnpulledMob_PushesNothing()
    {
        var (context, scheduler) = HurtPartyWithStarReady(idleMobInTheBurst: true);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == ASTActions.EarthlyStar.ActionId);
        Assert.Equal("Held (would hit an unpulled mob)", context.Debug.EarthlyStarState);
    }

    [Fact]
    public void CollectCandidates_NoUnpulledMobInTheBurst_StillPlaces()
    {
        var (context, scheduler) = HurtPartyWithStarReady(idleMobInTheBurst: false);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Single(scheduler.InspectOgcdQueue(), c => c.Behavior.Action.ActionId == ASTActions.EarthlyStar.ActionId);
    }

    // The check covers the 20-yalm burst plus the tripwire, centred where the star will stand.
    [Fact]
    public void CollectCandidates_AsksAboutTheWholeBurstAtThePlacementPoint()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        config.Astrologian.StarPlacement = Daedalus.Config.EarthlyStarPlacementStrategy.OnSelf;
        config.Astrologian.EarthlyStarDetonateThreshold = 0.85f;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EarthlyStar.ActionId)).Returns(true);
        var targeting = MockBuilders.CreateMockTargetingService();

        var context = AstraeaTestContext.Create(
            config: config,
            partyHelper: AstraeaTestContext.CreatePartyWithInjured(healthyCount: 0, injuredCount: 4),
            actionService: actionService,
            earthlyStarService: AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: false),
            targetingService: targeting,
            level: 100,
            canExecuteOgcd: true);

        _handler.CollectCandidates(context, SchedulerFactory.CreateForTest(actionService), isMoving: false);

        targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            Daedalus.Services.Targeting.AreaSplash.Circle(28f), context.Player.Position, 0UL,
            It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()), Times.Once);
    }

    [Fact]
    public void CollectCandidates_StarAlreadyPlaced_NeverAsks()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EnableEarthlyStar = true;
        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var targeting = MockBuilders.CreateMockTargetingService();

        var context = AstraeaTestContext.Create(
            config: config,
            actionService: actionService,
            earthlyStarService: AstraeaTestContext.CreateMockEarthlyStarService(isStarPlaced: true),
            targetingService: targeting,
            level: 100,
            canExecuteOgcd: true);

        _handler.CollectCandidates(context, SchedulerFactory.CreateForTest(actionService), isMoving: false);

        targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            It.IsAny<Daedalus.Services.Targeting.AreaSplash>(), It.IsAny<Vector3>(), It.IsAny<ulong>(),
            It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()), Times.Never);
    }
}

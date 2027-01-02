using System;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.AresCore.Abilities;
using Daedalus.Rotation.AresCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Action;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.AresCore;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.Common.Helpers;

/// <summary>
/// A mob on a non-tank party member gets the tank's ranged GCD first. Tested through the Warrior context.
/// </summary>
public sealed class LooseEnemyPickupTests
{
    private const ulong LooseId = 222UL;

    private readonly LooseEnemyPickup _pickup = new();
    private DateTime _now = new(2026, 12, 8, 12, 0, 0, DateTimeKind.Utc);
    private float _askedRange;
    private int _asked;

    public LooseEnemyPickupTests()
    {
        _pickup.Clock = () => _now;
    }

    private static IBattleNpc Mob(ulong id = LooseId)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(id);
        return mock.Object;
    }

    // Reports one loose mob and honours the skip list like the real service.
    private Mock<ITargetingService> Targeting(IBattleNpc? loose)
    {
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindLooseEnemyOnAlly(
                It.IsAny<float>(), It.IsAny<IPlayerCharacter>(), It.IsAny<Func<ulong, bool>?>()))
            .Returns((float range, IPlayerCharacter _, Func<ulong, bool>? skip) =>
            {
                _asked++;
                _askedRange = range;
                return loose != null && skip?.Invoke(loose.GameObjectId) == true ? null : loose;
            });
        return targeting;
    }

    private static IAresContext Context(
        Mock<ITargetingService> targeting,
        byte level = 100,
        bool rangedReady = true,
        Action<Configuration>? configure = null)
    {
        var config = AresTestContext.CreateDefaultWarriorConfiguration();
        configure?.Invoke(config);
        return AresTestContext.CreateMock(
            level: level,
            config: config,
            actionService: MockBuilders.CreateMockActionService(
                isActionReady: id => rangedReady || id != WARActions.Tomahawk.ActionId),
            targetingService: targeting);
    }

    private IBattleNpc? Push(IAresContext context, RotationScheduler scheduler, bool hasCoTank = false,
        Action? onThrown = null)
        => _pickup.TryPush(context, scheduler, AresAbilities.Tomahawk, hasCoTank, onThrown);

    [Fact]
    public void QueuesTheRangedGcd_AtTheLooseMob()
    {
        var scheduler = SchedulerFactory.CreateForTest();

        var picked = Push(Context(Targeting(Mob())), scheduler);

        Assert.Equal(LooseId, picked?.GameObjectId);
        var queued = Assert.Single(scheduler.InspectGcdQueue());
        Assert.Equal(AresAbilities.Tomahawk, queued.Behavior);
        Assert.Equal(LooseId, queued.TargetId);
        Assert.Equal(LooseEnemyPickup.Priority, queued.Priority);
    }

    [Fact]
    public void LooksAsFarAsTheRangedGcdReaches()
    {
        Push(Context(Targeting(Mob())), SchedulerFactory.CreateForTest());

        Assert.Equal(20f, _askedRange);
    }

    [Fact]
    public void QueuesNothing_WhenNoMobIsLoose()
    {
        var scheduler = SchedulerFactory.CreateForTest();

        Assert.Null(Push(Context(Targeting(loose: null)), scheduler));
        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void ItIsOnByDefault()
        => Assert.True(new Configuration().Tank.PickUpLooseEnemies);

    [Fact]
    public void TurnedOff_ItNeverLooks()
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = Context(Targeting(Mob()), configure: c => c.Tank.PickUpLooseEnemies = false);

        Assert.Null(Push(context, scheduler));
        Assert.Empty(scheduler.InspectGcdQueue());
        Assert.Equal(0, _asked);
    }

    [Theory]
    [InlineData(true, true, false)]   // ignoring adds and a co-tank is here: theirs to take
    [InlineData(true, false, true)]   // ignoring adds but alone: nobody else will
    [InlineData(false, true, true)]   // a co-tank is here but we still grab adds
    public void IgnoreAddsWithCoTank_HandsLooseMobsToTheOtherTank(bool ignoreAdds, bool hasCoTank, bool picksUp)
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = Context(Targeting(Mob()), configure: c => c.Tank.IgnoreAddsWithCoTank = ignoreAdds);

        Push(context, scheduler, hasCoTank);

        Assert.Equal(picksUp, scheduler.InspectGcdQueue().Any());
    }

    [Fact]
    public void QueuesNothing_BelowTheRangedGcdLevel()
    {
        var scheduler = SchedulerFactory.CreateForTest();

        Push(Context(Targeting(Mob()), level: (byte)(WARActions.Tomahawk.MinLevel - 1)), scheduler);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void QueuesNothing_WhileTheRangedGcdIsNotReady()
    {
        var scheduler = SchedulerFactory.CreateForTest();

        Push(Context(Targeting(Mob()), rangedReady: false), scheduler);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    // A mob that cannot be turned (a fixate) waits out the retry time after one throw.
    [Fact]
    public void TheSameMob_IsNotThrownAtAgain_UntilTheRetryTimePasses()
    {
        var targeting = Targeting(Mob());
        var context = Context(targeting);
        var first = SchedulerFactory.CreateForTest();
        Push(context, first);
        Assert.Single(first.InspectGcdQueue()).OnDispatched!(context);

        _now += LooseEnemyPickup.RetryAfter - TimeSpan.FromMilliseconds(1);
        var tooSoon = SchedulerFactory.CreateForTest();
        Assert.Null(Push(context, tooSoon));
        Assert.Empty(tooSoon.InspectGcdQueue());

        _now += TimeSpan.FromMilliseconds(1);
        var again = SchedulerFactory.CreateForTest();
        Assert.NotNull(Push(context, again));
        Assert.Single(again.InspectGcdQueue());
    }

    // The wait starts when the throw goes out; a queued throw can lose the GCD.
    [Fact]
    public void AThrowThatWasNeverDispatched_StartsNoWait()
    {
        var context = Context(Targeting(Mob()));
        Push(context, SchedulerFactory.CreateForTest());

        var next = SchedulerFactory.CreateForTest();
        Push(context, next);

        Assert.Single(next.InspectGcdQueue());
    }

    [Fact]
    public void TheModulesCallback_RunsWhenTheThrowGoesOut()
    {
        var context = Context(Targeting(Mob()));
        var scheduler = SchedulerFactory.CreateForTest();
        var thrown = 0;
        Push(context, scheduler, onThrown: () => thrown++);
        Assert.Equal(0, thrown);

        Assert.Single(scheduler.InspectGcdQueue()).OnDispatched!(context);

        Assert.Equal(1, thrown);
    }

    [Fact]
    public void TheLogLine_NamesTheActionTheMobAndWhoItWasOn()
        => Assert.Equal(
            "Loose mob pickup: Tomahawk at Clipper [DE], which was on Golf Victor",
            LooseEnemyPickup.Describe("Tomahawk", "Clipper", 222UL, "Golf Victor"));

    [Fact]
    public void TheLogLine_SurvivesMissingNames()
        => Assert.Equal(
            "Loose mob pickup: Tomahawk at ? [DE], which was on an ally",
            LooseEnemyPickup.Describe("Tomahawk", null, 222UL, null));
}

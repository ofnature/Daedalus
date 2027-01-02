using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.CalliopeCore.Abilities;
using Daedalus.Rotation.CalliopeCore.Modules;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.CalliopeCore.Modules;

/// <summary>
/// Below Iron Jaws (Lv56) the hardcast is the refresh, within
/// <see cref="DamageModule.HardcastDotRefreshSeconds"/> of expiry; from 56 Iron Jaws refreshes.
/// </summary>
public class CalliopeDotRefreshTests
{
    [Fact]
    public void Sub56_DotsExpiring_RefreshesEarly()
    {
        var (context, scheduler) = Setup(level: 49, dotRemaining: 2f);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.Windbite);
    }

    [Fact]
    public void Sub56_DotsHealthy_NoRefreshChurn()
    {
        var (context, scheduler) = Setup(level: 49, dotRemaining: 20f);

        var gcds = CollectGcds(context, scheduler);
        Assert.DoesNotContain(gcds, c =>
            c.Behavior == CalliopeAbilities.Windbite || c.Behavior == CalliopeAbilities.VenomousBite);
    }

    [Fact]
    public void Sub56_DotMissing_StillApplies()
    {
        var (context, scheduler) = Setup(level: 49, dotRemaining: 0f, dotsPresent: false);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.Windbite);
    }

    [Fact]
    public void Sub56_OnlyCausticExpiring_RefreshesVenomousBiteNotWindbite()
    {
        var (context, scheduler) = Setup(level: 49, dotRemaining: 20f, causticRemaining: 2f);

        var gcds = CollectGcds(context, scheduler);
        Assert.Contains(gcds, c => c.Behavior == CalliopeAbilities.VenomousBite);
        Assert.DoesNotContain(gcds, c => c.Behavior == CalliopeAbilities.Windbite);
    }

    [Fact]
    public void IronJawsLevel_DotsExpiring_NoHardcastRefresh()
    {
        var (context, scheduler) = Setup(level: 60, dotRemaining: 2f);

        var gcds = CollectGcds(context, scheduler);
        Assert.DoesNotContain(gcds, c =>
            c.Behavior == CalliopeAbilities.Windbite || c.Behavior == CalliopeAbilities.Stormbite
            || c.Behavior == CalliopeAbilities.VenomousBite || c.Behavior == CalliopeAbilities.CausticBite);
    }

    [Fact]
    public void IronJaws_TopGcdPriority_WhenRefreshNeeded()
    {
        // Iron Jaws is the first GCD priority (as in RSR), so procs cannot starve the refresh.
        var (context, scheduler) = Setup(level: 100, dotRemaining: 2f);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        var ironJaws = Assert.Single(
            scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.IronJaws);
        Assert.Equal(0, ironJaws.Priority);
    }

    [Fact]
    public void IronJaws_NotQueued_WhenDotsHealthy()
    {
        var (context, scheduler) = Setup(level: 100, dotRemaining: 25f);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.IronJaws);
    }

    // Iron Jaws re-snapshots in the last seconds of Raging Strikes so the new DoTs carry the buff.
    [Fact]
    public void IronJaws_SnapshotsBuffs_InLastSecondsOfRagingStrikes()
    {
        // Opener: DoTs at ~30s, Raging Strikes about to expire.
        var (context, scheduler) = Setup(level: 100, dotRemaining: 30f,
            hasRagingStrikes: true, ragingStrikesRemaining: 3f);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.IronJaws);
    }

    [Fact]
    public void IronJaws_NoEarlySnapshot_WhileRagingStrikesFresh()
    {
        var (context, scheduler) = Setup(level: 100, dotRemaining: 30f,
            hasRagingStrikes: true, ragingStrikesRemaining: 18f);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.IronJaws);
    }

    [Fact]
    public void IronJaws_NoDoubleSnapshot_WhenDotsJustReapplied()
    {
        var (context, scheduler) = Setup(level: 100, dotRemaining: 42f,
            hasRagingStrikes: true, ragingStrikesRemaining: 3f);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == CalliopeAbilities.IronJaws);
    }

    private static System.Collections.Generic.IReadOnlyList<
        Daedalus.Rotation.Common.Scheduling.AbilityCandidate> CollectGcds(
        Daedalus.Rotation.CalliopeCore.Context.ICalliopeContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler)
    {
        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectGcdQueue();
    }

    private static (Daedalus.Rotation.CalliopeCore.Context.ICalliopeContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler) Setup(
        byte level, float dotRemaining, float? causticRemaining = null, bool dotsPresent = true,
        bool hasRagingStrikes = false, float ragingStrikesRemaining = 0f)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(777UL);
        enemy.Setup(x => x.CurrentHp).Returns(100000u);
        enemy.Setup(x => x.MaxHp).Returns(100000u);

        var targeting = MockBuilders.CreateMockTargetingService(
            findEnemy: (_, _, _) => enemy.Object,
            countEnemiesInRange: 1);

        var actionService = MockBuilders.CreateMockActionService();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CalliopeTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: level,
            hasCausticBite: dotsPresent, causticBiteRemaining: causticRemaining ?? dotRemaining,
            hasStormbite: dotsPresent, stormbiteRemaining: dotRemaining,
            hasRagingStrikes: hasRagingStrikes, ragingStrikesRemaining: ragingStrikesRemaining);

        return (context, scheduler);
    }
}

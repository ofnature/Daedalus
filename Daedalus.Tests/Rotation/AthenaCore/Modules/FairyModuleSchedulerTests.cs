using Daedalus.Data;
using Daedalus.Rotation.AthenaCore.Modules;
using Daedalus.Services.Action;
using Daedalus.Services.Scholar;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AthenaCore.Modules;

/// <summary>
/// Fairy summon pushes at priority 0, ahead of Resurrection (1-2).
/// </summary>
public class FairyModuleSchedulerTests
{
    private readonly FairyModule _module = new();

    [Fact]
    public void CollectCandidates_FairyDespawned_PushesSummonEosAtPriorityZero()
    {
        var config = AthenaTestContext.CreateDefaultScholarConfiguration();
        config.Scholar.AutoSummonFairy = true;

        var fairyStateManager = AthenaTestContext.CreateMockFairyStateManager(state: FairyState.None);
        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AthenaTestContext.Create(
            config: config,
            actionService: actionService,
            fairyStateManager: fairyStateManager,
            level: 100,
            inCombat: true,
            canExecuteGcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var queue = scheduler.InspectGcdQueue();
        var summonCandidate = Assert.Single(queue, c => c.Behavior.Action.ActionId == SCHActions.SummonEos.ActionId);
        Assert.Equal(0, summonCandidate.Priority);
    }

    [Fact]
    public void CollectCandidates_FairyAlreadyPresent_DoesNotPushSummon()
    {
        var config = AthenaTestContext.CreateDefaultScholarConfiguration();
        config.Scholar.AutoSummonFairy = true;

        var fairyStateManager = AthenaTestContext.CreateMockFairyStateManager(state: FairyState.Eos);
        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AthenaTestContext.Create(
            config: config,
            actionService: actionService,
            fairyStateManager: fairyStateManager,
            level: 100,
            inCombat: true,
            canExecuteGcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.SummonEos.ActionId);
    }

    [Fact]
    public void CollectCandidates_FairyDespawnedWhileMoving_DoesNotPushSummon()
    {
        var config = AthenaTestContext.CreateDefaultScholarConfiguration();
        config.Scholar.AutoSummonFairy = true;

        var fairyStateManager = AthenaTestContext.CreateMockFairyStateManager(state: FairyState.None);
        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AthenaTestContext.Create(
            config: config,
            actionService: actionService,
            fairyStateManager: fairyStateManager,
            level: 100,
            inCombat: true,
            canExecuteGcd: true,
            isMoving: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: true);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.SummonEos.ActionId);
    }

    [Fact]
    public void CollectCandidates_FairyDespawnedDuringDissipation_DoesNotPushSummon()
    {
        // Dissipation dismisses the fairy for 30s.
        var config = AthenaTestContext.CreateDefaultScholarConfiguration();
        config.Scholar.AutoSummonFairy = true;

        var fairyStateManager = AthenaTestContext.CreateMockFairyStateManager(state: FairyState.Dissipated);
        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AthenaTestContext.Create(
            config: config,
            actionService: actionService,
            fairyStateManager: fairyStateManager,
            level: 100,
            inCombat: true,
            canExecuteGcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.SummonEos.ActionId);
    }

    [Fact]
    public void CollectCandidates_AutoSummonDisabled_DoesNotPushSummon()
    {
        var config = AthenaTestContext.CreateDefaultScholarConfiguration();
        config.Scholar.AutoSummonFairy = false;

        var fairyStateManager = AthenaTestContext.CreateMockFairyStateManager(state: FairyState.None);
        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AthenaTestContext.Create(
            config: config,
            actionService: actionService,
            fairyStateManager: fairyStateManager,
            level: 100,
            inCombat: true,
            canExecuteGcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.SummonEos.ActionId);
    }
}

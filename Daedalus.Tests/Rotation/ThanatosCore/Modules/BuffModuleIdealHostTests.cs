using Moq;
using Daedalus.Data;
using Daedalus.Rotation.ThanatosCore.Abilities;
using Daedalus.Rotation.ThanatosCore.Modules;
using Daedalus.Services.Action;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Daedalus.Tests.Rotation.ThanatosCore;
using Xunit;

namespace Daedalus.Tests.Rotation.ThanatosCore.Modules;

/// <summary>Ideal Host grants an Enshroud that costs no Shroud.</summary>
public class BuffModuleIdealHostTests
{
    private readonly BuffModule _module = new();

    private static Mock<IActionService> ReadyActions()
    {
        var actions = MockBuilders.CreateMockActionService();
        actions.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        return actions;
    }

    [Fact]
    public void Enshroud_Pushed_WithIdealHost_EvenAtZeroShroud()
    {
        var actions = ReadyActions();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);
        var context = ThanatosTestContext.Create(
            actionService: actions, level: 100,
            shroud: 0, hasIdealHost: true,
            hasDeathsDesign: true, deathsDesignRemaining: 20f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == ThanatosAbilities.Enshroud);
    }

    [Fact]
    public void Enshroud_NotPushed_WithoutIdealHost_AtZeroShroud()
    {
        var actions = ReadyActions();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);
        var context = ThanatosTestContext.Create(
            actionService: actions, level: 100,
            shroud: 0, hasIdealHost: false,
            hasDeathsDesign: true, deathsDesignRemaining: 20f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ThanatosAbilities.Enshroud);
    }

    [Fact]
    public void Enshroud_Pushed_WithGaugeAndShortDeathsDesign_NoArcaneCircle()
    {
        var actions = ReadyActions();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);
        var context = ThanatosTestContext.Create(
            actionService: actions, level: 100,
            shroud: 50, hasIdealHost: false, hasArcaneCircle: false,
            hasDeathsDesign: true, deathsDesignRemaining: 12f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == ThanatosAbilities.Enshroud);
    }

    [Fact]
    public void Enshroud_NotPushed_WhenNotUnlocked()
    {
        // Level met but job quest not done: the game refuses the cast.
        var actions = ReadyActions();
        actions.Setup(x => x.IsActionLearned(RPRActions.Enshroud.ActionId)).Returns(false);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);
        var context = ThanatosTestContext.Create(
            actionService: actions, level: 100,
            shroud: 70, hasIdealHost: false,
            hasDeathsDesign: true, deathsDesignRemaining: 20f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ThanatosAbilities.Enshroud);
    }

    [Fact]
    public void Enshroud_Pushed_EvenWithLowOrAbsentDeathsDesign()
    {
        var actions = ReadyActions();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);
        var context = ThanatosTestContext.Create(
            actionService: actions, level: 100,
            shroud: 50, hasIdealHost: false, hasArcaneCircle: false,
            hasDeathsDesign: false, deathsDesignRemaining: 0f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == ThanatosAbilities.Enshroud);
    }
}

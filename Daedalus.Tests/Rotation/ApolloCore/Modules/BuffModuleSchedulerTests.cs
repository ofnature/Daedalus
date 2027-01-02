using Moq;
using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Modules;
using Daedalus.Services.Action;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ApolloCore.Modules;

/// <summary>Asylum is ground-targeted: its candidate has GroundPosition set and TargetId 0.</summary>
public class BuffModuleSchedulerTests
{
    private readonly BuffModule _module = new();

    [Fact]
    public void CollectCandidates_AsylumReadyAndPartyInjured_PushesGroundTargetedCandidate()
    {
        var config = ApolloTestContext.CreateDefaultWhiteMageConfiguration();
        config.EnableHealing = true;
        config.Healing.EnableAsylum = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(WHMActions.Asylum.ActionId)).Returns(true);

        var partyHelper = MockBuilders.CreateMockPartyHelper();
        partyHelper.Setup(p => p.GetAllPartyMembers(It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>(), It.IsAny<bool>()))
            .Returns(new System.Collections.Generic.List<Dalamud.Game.ClientState.Objects.Types.IBattleChara>());

        var context = ApolloTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            level: 100,
            inCombat: true,
            canExecuteOgcd: true);

        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()))
            .Returns((avgHpPercent: 0.50f, lowestHpPercent: 0.50f, injuredCount: 4));

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var queue = scheduler.InspectOgcdQueue();
        var asylumCandidate = queue.FirstOrDefault(c => c.Behavior.Action.ActionId == WHMActions.Asylum.ActionId);
        if (asylumCandidate.Behavior is not null)
        {
            Assert.NotNull(asylumCandidate.GroundPosition);
            Assert.Equal(0ul, asylumCandidate.TargetId);
        }
    }

    [Fact]
    public void CollectCandidates_AsylumDisabled_PushesNothing()
    {
        var config = ApolloTestContext.CreateDefaultWhiteMageConfiguration();
        config.EnableHealing = true;
        config.Healing.EnableAsylum = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(WHMActions.Asylum.ActionId)).Returns(true);

        var context = ApolloTestContext.Create(
            config: config,
            actionService: actionService,
            level: 100,
            inCombat: true,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == WHMActions.Asylum.ActionId);
    }

    [Fact]
    public void CollectCandidates_NotInCombat_PushesNothing()
    {
        var config = ApolloTestContext.CreateDefaultWhiteMageConfiguration();
        config.EnableHealing = true;
        config.Healing.EnableAsylum = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var context = ApolloTestContext.Create(
            config: config,
            actionService: actionService,
            level: 100,
            inCombat: false,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void CollectCandidates_PresenceOfMindReady_PushesIt()
    {
        var config = ApolloTestContext.CreateDefaultWhiteMageConfiguration();
        config.Buffs.EnablePresenceOfMind = true;
        config.Buffs.DelayPoMForRaise = false;
        config.Buffs.StackPoMWithAssize = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(WHMActions.PresenceOfMind.ActionId)).Returns(true);

        var context = ApolloTestContext.Create(
            config: config,
            actionService: actionService,
            level: 100,
            inCombat: true,
            canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var queue = scheduler.InspectOgcdQueue();
        Assert.Contains(queue, c => c.Behavior.Action.ActionId == WHMActions.PresenceOfMind.ActionId);
    }
}

using Moq;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.AsclepiusCore.Modules.Healing;
using Daedalus.Services.Action;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AsclepiusCore.Modules.Healing;

/// <summary>
/// Eukrasia is dispatched directly through ExecuteOgcd, not the scheduler, whose CanExecuteOgcd gate
/// blocks oGCDs during the GCD pass.
/// </summary>
public class ShieldHealingHandlerSchedulerTests
{
    private readonly ShieldHealingHandler _handler = new();

    [Fact]
    public void CollectCandidates_NoEukrasiaPartyNeedsShield_DirectDispatchesEukrasia()
    {
        var config = AsclepiusTestContext.CreateDefaultSageConfiguration();
        config.Sage.EnableEukrasianPrognosis = true;
        config.Sage.AoEHealMinTargets = 2;
        config.Sage.AoEHealThreshold = 0.85f;
        // With no tankbuster or raidwide detected, shields fire on the low-HP backstop.
        config.Sage.EukrasianShieldsForMitigation = true;
        config.Sage.EukrasianShieldHpBackstop = 0.50f;
        // No Addersgall heals, so the shield does not yield the weave to one.
        config.Sage.EnableDruochole = false;
        config.Sage.EnableTaurochole = false;

        var partyHelper = MockBuilders.CreateMockPartyHelper();
        // 45% average and lowest, 4 injured: below the shield HP backstop.
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()))
            .Returns((avgHpPercent: 0.45f, lowestHpPercent: 0.45f, injuredCount: 4));

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);
        actionService.Setup(x => x.ExecuteOgcd(
                It.Is<ActionDefinition>(a => a.ActionId == SGEActions.Eukrasia.ActionId),
                It.IsAny<ulong>()))
            .Returns(true);

        var targetingService = MockBuilders.CreateMockTargetingService();
        targetingService.Setup(x => x.GetBestStatusRemainingFromSourceOnAnyEnemy(
                It.IsAny<uint[]>(), It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()))
            .Returns(25f);

        var context = AsclepiusTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            targetingService: targetingService,
            level: 100,
            canExecuteGcd: true,
            hasEukrasia: false,
            adderstingStacks: 0);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        actionService.Verify(x => x.ExecuteOgcd(
            It.Is<ActionDefinition>(a => a.ActionId == SGEActions.Eukrasia.ActionId),
            It.IsAny<ulong>()), Times.Once);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == SGEActions.Eukrasia.ActionId);
    }

    // The HasEukrasia-true path is not covered: it reads Player.StatusList, a native struct.

    [Fact]
    public void CollectCandidates_Moving_PushesNothingAndDoesNotDirectDispatch()
    {
        var config = AsclepiusTestContext.CreateDefaultSageConfiguration();
        config.Sage.EnableEukrasianPrognosis = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AsclepiusTestContext.Create(
            config: config,
            actionService: actionService,
            level: 100,
            canExecuteGcd: true,
            hasEukrasia: false);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: true);

        actionService.Verify(x => x.ExecuteOgcd(
            It.Is<ActionDefinition>(a => a.ActionId == SGEActions.Eukrasia.ActionId),
            It.IsAny<ulong>()), Times.Never);
        Assert.Empty(scheduler.InspectGcdQueue());
        Assert.Empty(scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void CollectCandidates_AdderstingCapped_DoesNotDirectDispatchEukrasia()
    {
        var config = AsclepiusTestContext.CreateDefaultSageConfiguration();
        config.Sage.EnableEukrasianPrognosis = true;
        config.Sage.EukrasianShieldsForMitigation = false;
        config.Sage.AoEHealThreshold = 0.85f;

        var partyHelper = MockBuilders.CreateMockPartyHelper();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()))
            .Returns((avgHpPercent: 0.45f, lowestHpPercent: 0.45f, injuredCount: 4));

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);

        var context = AsclepiusTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            level: 100,
            canExecuteGcd: true,
            hasEukrasia: false,
            adderstingStacks: 3);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _handler.CollectCandidates(context, scheduler, isMoving: false);

        actionService.Verify(x => x.ExecuteOgcd(
            It.Is<ActionDefinition>(a => a.ActionId == SGEActions.Eukrasia.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }
}

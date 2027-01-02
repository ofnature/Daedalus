using Moq;
using Daedalus.Data;
using Daedalus.Rotation.HermesCore.Abilities;
using Daedalus.Rotation.HermesCore.Helpers;
using Daedalus.Rotation.HermesCore.Modules;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.HermesCore.Modules;

// A sign pressed too soon after the previous one races the game's mudra state into a bad sign,
// and Kassatsu weaved between signs flips HasKassatsu mid-sequence and derails the rest.
[Collection("HermesMudraStaticState")] // HermesNinjutsuMudraExecutor holds per-frame statics
public class HermesMudraPacingTests
{
    [Fact]
    public void MudraHelper_NoPressYet_ReportsMaxInterval()
    {
        var helper = new MudraHelper();

        Assert.Equal(double.MaxValue, helper.SecondsSinceLastPress);
    }

    [Fact]
    public void MudraHelper_AfterPress_ReportsSubSecondInterval()
    {
        var helper = new MudraHelper();

        helper.NotifyMudraPressed();

        Assert.True(helper.SecondsSinceLastPress < HermesNinjutsuMudraExecutor.MinSecondsBetweenMudraPresses);
    }

    [Fact]
    public void PacingConstant_MatchesMudraRecast()
    {
        // The game's mudra recast is 0.5s.
        Assert.Equal(0.5, HermesNinjutsuMudraExecutor.MinSecondsBetweenMudraPresses);
    }

    [Fact]
    public void Kassatsu_BlockedWhileMudraSequenceActive()
    {
        var mudraHelper = new MudraHelper();
        mudraHelper.StartSequence(NINActions.NinjutsuType.Suiton);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = HermesTestContext.Create(
            actionService: actionService,
            mudraHelper: mudraHelper,
            level: 60);

        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.Kassatsu);
    }

    [Fact]
    public void OrphanedLiveSigns_BlockComboGcds()
    {
        // Signs the game still holds after the module sequence aborted: mudra status plus a pending
        // ninjutsu slot must hold combo GCDs, or they end in Rabbit Medium.
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.GetAdjustedActionId(NINActions.Ninjutsu.ActionId))
            .Returns(NINActions.Raiton.ActionId);
        var context = HermesTestContext.Create(
            actionService: actionService,
            hasGameMudraStatus: true,
            isMudraSequenceActive: false,
            level: 60);

        Assert.True(HermesMudraGate.ShouldBlockComboGcds(context));
    }

    [Fact]
    public void IdleSlot_NoSequence_DoesNotBlockComboGcds()
    {
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.GetAdjustedActionId(NINActions.Ninjutsu.ActionId))
            .Returns(NINActions.Ninjutsu.ActionId);
        var context = HermesTestContext.Create(
            actionService: actionService,
            hasGameMudraStatus: false,
            isMudraSequenceActive: false,
            level: 60);

        Assert.False(HermesMudraGate.ShouldBlockComboGcds(context));
    }

    [Fact]
    public void PendingSlotWithoutMudraStatus_DoesNotBlockComboGcds()
    {
        // Once the signs expire the status drops; a stale slot read alone must not freeze the combo.
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.GetAdjustedActionId(NINActions.Ninjutsu.ActionId))
            .Returns(NINActions.Raiton.ActionId);
        var context = HermesTestContext.Create(
            actionService: actionService,
            hasGameMudraStatus: false,
            isMudraSequenceActive: false,
            level: 60);

        Assert.False(HermesMudraGate.ShouldBlockComboGcds(context));
    }

    [Fact]
    public void Kassatsu_StillFires_WhenNoSequenceActive()
    {
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = HermesTestContext.Create(
            actionService: actionService,
            level: 60);

        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.Kassatsu);
    }
}

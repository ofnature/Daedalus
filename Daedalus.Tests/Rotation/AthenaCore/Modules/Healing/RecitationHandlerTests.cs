using Moq;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.AthenaCore.Modules.Healing;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AthenaCore.Modules.Healing;

/// <summary>
/// Recitation lasts 15s, so it is pressed only while its follow-up (Excogitation or Indomitability) is ready, as in RSR.
/// </summary>
public class RecitationHandlerTests
{
    [Fact]
    public void IndomitabilityPriority_IndomitabilityReady_PushesRecitation()
    {
        var scheduler = Collect(indomitabilityReady: true);

        Assert.Contains(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.Recitation.ActionId);
    }

    [Fact]
    public void IndomitabilityPriority_IndomitabilityOnCooldown_HoldsRecitation()
    {
        var scheduler = Collect(indomitabilityReady: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.Recitation.ActionId);
    }

    [Fact]
    public void IndomitabilityPriority_IndomitabilityDisabled_HoldsRecitation()
    {
        var scheduler = Collect(indomitabilityReady: true, enableIndomitability: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(),
            c => c.Behavior.Action.ActionId == SCHActions.Recitation.ActionId);
    }

    private static Daedalus.Rotation.Common.Scheduling.RotationScheduler Collect(
        bool indomitabilityReady, bool enableIndomitability = true)
    {
        var config = AthenaTestContext.CreateDefaultScholarConfiguration();
        config.Scholar.EnableRecitation = true;
        config.Scholar.EnableIndomitability = enableIndomitability;
        config.Scholar.RecitationPriority = RecitationPriority.Indomitability;

        // Three of four members at 30%.
        var partyHelper = AthenaTestContext.CreatePartyWithInjured(
            healthyCount: 1, injuredCount: 3, config: config, injuredHpPercent: 0.30f);
        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(SCHActions.Recitation.ActionId)).Returns(true);
        actionService.Setup(x => x.IsActionReady(SCHActions.Indomitability.ActionId)).Returns(indomitabilityReady);

        var context = AthenaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            level: 100, canExecuteOgcd: true);

        var scheduler = SchedulerFactory.CreateForTest(actionService);
        new RecitationHandler().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler;
    }
}

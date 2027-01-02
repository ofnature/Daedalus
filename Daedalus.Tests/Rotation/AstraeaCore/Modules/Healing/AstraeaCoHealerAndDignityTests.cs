using Moq;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.AstraeaCore.Abilities;
using Daedalus.Rotation.AstraeaCore.Modules.Healing;
using Daedalus.Services.Action;
using Daedalus.Services.Healing;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AstraeaCore.Modules.Healing;

public class AstraeaCoHealerAndDignityTests
{
    [Fact]
    public void EssentialDignity_SpareCharge_FiresAtHigherHp()
    {
        // 68% is below the 0.70 spare-charge threshold and above the 0.60 last-charge threshold.
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EssentialDignitySpareChargeThreshold = 0.70f;
        config.Astrologian.EssentialDignityThreshold = 0.60f;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EssentialDignity.ActionId)).Returns(true);
        actionService.Setup(x => x.GetCurrentCharges(ASTActions.EssentialDignity.ActionId)).Returns(2u);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.68f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            level: 100, canExecuteOgcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new EssentialDignityHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == AstraeaAbilities.EssentialDignity);
    }

    [Fact]
    public void EssentialDignity_LastCharge_HeldAtSpareHp()
    {
        // Last charge: 68% is above the 0.60 last-charge threshold, so the charge is kept.
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EssentialDignitySpareChargeThreshold = 0.70f;
        config.Astrologian.EssentialDignityThreshold = 0.60f;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EssentialDignity.ActionId)).Returns(true);
        actionService.Setup(x => x.GetCurrentCharges(ASTActions.EssentialDignity.ActionId)).Returns(1u);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.68f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            level: 100, canExecuteOgcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new EssentialDignityHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == AstraeaAbilities.EssentialDignity);
    }

    [Fact]
    public void EssentialDignity_LastCharge_FiresWhenCritical()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.EssentialDignitySpareChargeThreshold = 0.70f;
        config.Astrologian.EssentialDignityThreshold = 0.60f;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(ASTActions.EssentialDignity.ActionId)).Returns(true);
        actionService.Setup(x => x.GetCurrentCharges(ASTActions.EssentialDignity.ActionId)).Returns(1u);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.55f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            level: 100, canExecuteOgcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new EssentialDignityHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == AstraeaAbilities.EssentialDignity);
    }

    [Fact]
    public void SingleTargetHeal_WithCoHealer_DefersNonCriticalGcdHeal()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.RestrictGcdHealsWithCoHealer = true;
        config.Astrologian.EnableBeneficII = true;
        config.Astrologian.BeneficIIThreshold = 0.60f;
        config.Healing.GcdEmergencyThreshold = 0.40f;
        config.Healing.EnableCoHealerAwareness = false; // isolate the hard gate

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var coHealer = new Mock<ICoHealerDetectionService>();
        coHealer.Setup(x => x.HasCoHealer).Returns(true);

        // 55%: below the 60% Benefic II threshold, above the 40% emergency threshold.
        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.55f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            coHealerDetectionService: coHealer, level: 100, canExecuteGcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new SingleTargetHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void SingleTargetHeal_WithCoHealer_StillHealsCriticalTarget()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.RestrictGcdHealsWithCoHealer = true;
        config.Astrologian.EnableBeneficII = true;
        config.Astrologian.BeneficIIThreshold = 0.60f;
        config.Healing.GcdEmergencyThreshold = 0.40f;
        config.Healing.EnableCoHealerAwareness = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var coHealer = new Mock<ICoHealerDetectionService>();
        coHealer.Setup(x => x.HasCoHealer).Returns(true);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.30f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            coHealerDetectionService: coHealer, level: 100, canExecuteGcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new SingleTargetHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.NotEmpty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void SingleTargetHeal_MainRole_DoesNotDeferEvenWithCoHealer()
    {
        // The designated main healer never defers, so two healers cannot both defer to each other.
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.RestrictGcdHealsWithCoHealer = true;
        config.Astrologian.EnableBeneficII = true;
        config.Astrologian.BeneficIIThreshold = 0.60f;
        config.Healing.GcdEmergencyThreshold = 0.40f;
        config.Healing.EnableCoHealerAwareness = false;
        config.Healing.HealerRole = HealerRoleAssignment.Main;

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var coHealer = new Mock<ICoHealerDetectionService>();
        coHealer.Setup(x => x.HasCoHealer).Returns(true);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.55f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            coHealerDetectionService: coHealer, level: 100, canExecuteGcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new SingleTargetHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.NotEmpty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void SingleTargetHeal_CoRole_DefersWithCoHealer()
    {
        // The co role defers even with the per-job awareness toggle off.
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.RestrictGcdHealsWithCoHealer = true;
        config.Astrologian.EnableBeneficII = true;
        config.Astrologian.BeneficIIThreshold = 0.60f;
        config.Healing.GcdEmergencyThreshold = 0.40f;
        config.Healing.EnableCoHealerAwareness = false;
        config.Healing.HealerRole = HealerRoleAssignment.Co;

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var coHealer = new Mock<ICoHealerDetectionService>();
        coHealer.Setup(x => x.HasCoHealer).Returns(true);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.55f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            coHealerDetectionService: coHealer, level: 100, canExecuteGcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new SingleTargetHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Theory]
    [InlineData(HealerRoleAssignment.Main, true, true, false)]   // Main never defers
    [InlineData(HealerRoleAssignment.Co, true, true, true)]      // Co defers when co-healer present
    [InlineData(HealerRoleAssignment.Auto, true, true, true)]    // Auto defers when co-healer present
    [InlineData(HealerRoleAssignment.Co, false, true, false)]    // master toggle off → no defer
    [InlineData(HealerRoleAssignment.Co, true, false, false)]    // solo (no co-healer) → no defer
    public void ShouldDeferGcdHeals_ResolvesByRole(
        HealerRoleAssignment role, bool restrictEnabled, bool hasCoHealer, bool expected)
    {
        Assert.Equal(expected,
            Daedalus.Rotation.Common.Helpers.CoHealerAwarenessHelper.ShouldDeferGcdHeals(
                role, restrictEnabled, hasCoHealer));
    }

    [Fact]
    public void SingleTargetHeal_SoloHealer_NotRestricted()
    {
        var config = AstraeaTestContext.CreateDefaultAstrologianConfiguration();
        config.Astrologian.RestrictGcdHealsWithCoHealer = true;
        config.Astrologian.EnableBeneficII = true;
        config.Astrologian.BeneficIIThreshold = 0.60f;
        config.Healing.GcdEmergencyThreshold = 0.40f;
        config.Healing.EnableCoHealerAwareness = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteGcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var coHealer = new Mock<ICoHealerDetectionService>();
        coHealer.Setup(x => x.HasCoHealer).Returns(false);

        var partyHelper = AstraeaTestContext.CreatePartyWithInjured(healthyCount: 3, injuredCount: 1, injuredHpPercent: 0.55f);

        var context = AstraeaTestContext.Create(
            config: config, partyHelper: partyHelper, actionService: actionService,
            coHealerDetectionService: coHealer, level: 100, canExecuteGcd: true);
        var scheduler = SchedulerFactory.CreateForTest(actionService);

        new SingleTargetHandler().CollectCandidates(context, scheduler, isMoving: false);

        Assert.NotEmpty(scheduler.InspectGcdQueue());
    }
}

using Moq;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Prediction;
using Xunit;

namespace Daedalus.Tests.Services.Cooldown;

public class CooldownPlannerTests
{
    private static CooldownPlanner CreatePlanner(
        Mock<IDamageIntakeService>? damageIntakeService = null,
        Mock<IDamageTrendService>? damageTrendService = null,
        Configuration? configuration = null)
    {
        if (damageIntakeService == null)
        {
            damageIntakeService = new Mock<IDamageIntakeService>();
            damageIntakeService.Setup(d => d.GetPartyDamageRate(It.IsAny<float>())).Returns(0f);
        }

        if (damageTrendService == null)
        {
            damageTrendService = new Mock<IDamageTrendService>();
            damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
            damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);
        }

        configuration ??= new Configuration();

        return new CooldownPlanner(damageIntakeService.Object, damageTrendService.Object, configuration);
    }

    #region ShouldUseMajorDefensive Tests

    [Fact]
    public void ShouldUseMajorDefensive_MultipleCritical_ReturnsTrue()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.50f, lowestHpPercent: 0.20f, injuredCount: 3, criticalCount: 2);

        Assert.True(planner.ShouldUseMajorDefensive());
    }

    [Fact]
    public void ShouldUseMajorDefensive_VeryLowAverageHp_ReturnsTrue()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.35f, lowestHpPercent: 0.25f, injuredCount: 4, criticalCount: 1);

        Assert.True(planner.ShouldUseMajorDefensive());
    }

    [Fact]
    public void ShouldUseMajorDefensive_SpikeImminent_ReturnsTrue()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(true);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.80f, lowestHpPercent: 0.70f, injuredCount: 2, criticalCount: 0);

        Assert.True(planner.ShouldUseMajorDefensive());
    }

    [Fact]
    public void ShouldUseMajorDefensive_HealthyParty_ReturnsFalse()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.95f, lowestHpPercent: 0.90f, injuredCount: 0, criticalCount: 0);

        Assert.False(planner.ShouldUseMajorDefensive());
    }

    #endregion

    #region ShouldUseMinorDefensive Tests

    [Fact]
    public void ShouldUseMinorDefensive_IncreasingDamage_ReturnsTrue()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Increasing);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.80f, lowestHpPercent: 0.70f, injuredCount: 2, criticalCount: 0);

        Assert.True(planner.ShouldUseMinorDefensive());
    }

    [Fact]
    public void ShouldUseMinorDefensive_HighDamageRate_ReturnsTrue()
    {
        var config = new Configuration();
        config.Defensive.ProactiveBenisonDamageRate = 300f;

        var damageIntakeService = new Mock<IDamageIntakeService>();
        damageIntakeService.Setup(d => d.GetPartyDamageRate(It.IsAny<float>())).Returns(500f);

        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);

        var planner = CreatePlanner(damageIntakeService: damageIntakeService, damageTrendService: damageTrendService, configuration: config);
        planner.Update(avgPartyHpPercent: 0.90f, lowestHpPercent: 0.85f, injuredCount: 1, criticalCount: 0);

        Assert.True(planner.ShouldUseMinorDefensive());
    }

    [Fact]
    public void ShouldUseMinorDefensive_StableAndLowDamage_ReturnsFalse()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.95f, lowestHpPercent: 0.90f, injuredCount: 0, criticalCount: 0);

        Assert.False(planner.ShouldUseMinorDefensive());
    }

    #endregion

    #region IsInEmergencyMode Tests

    [Fact]
    public void IsInEmergencyMode_MultipleCritical_ReturnsTrue()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.50f, lowestHpPercent: 0.25f, injuredCount: 3, criticalCount: 2);

        Assert.True(planner.IsInEmergencyMode());
    }

    [Fact]
    public void IsInEmergencyMode_LowestBelowCritical_ReturnsTrue()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.70f, lowestHpPercent: 0.25f, injuredCount: 2, criticalCount: 1);

        Assert.True(planner.IsInEmergencyMode());
    }

    [Fact]
    public void IsInEmergencyMode_LowAverageWithSpiking_ReturnsTrue()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Spiking);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.35f, lowestHpPercent: 0.35f, injuredCount: 4, criticalCount: 0);

        Assert.True(planner.IsInEmergencyMode());
    }

    [Fact]
    public void IsInEmergencyMode_HealthyParty_ReturnsFalse()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.95f, lowestHpPercent: 0.90f, injuredCount: 0, criticalCount: 0);

        Assert.False(planner.IsInEmergencyMode());
    }

    #endregion

    #region GetCooldownPriority Tests

    [Fact]
    public void GetCooldownPriority_Temperance_Emergency_ReturnsEmergency()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.30f, lowestHpPercent: 0.20f, injuredCount: 4, criticalCount: 2);

        var priority = planner.GetCooldownPriority("temperance");

        Assert.Equal(CooldownPriority.Emergency, priority);
    }

    [Fact]
    public void GetCooldownPriority_DivineBenison_HighDamage_ReturnsHigh()
    {
        var config = new Configuration();
        config.Defensive.ProactiveBenisonDamageRate = 300f;

        var damageIntakeService = new Mock<IDamageIntakeService>();
        damageIntakeService.Setup(d => d.GetPartyDamageRate(It.IsAny<float>())).Returns(500f);

        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);

        var planner = CreatePlanner(damageIntakeService: damageIntakeService, damageTrendService: damageTrendService, configuration: config);
        planner.Update(avgPartyHpPercent: 0.80f, lowestHpPercent: 0.70f, injuredCount: 2, criticalCount: 0);

        var priority = planner.GetCooldownPriority("divinebenison");

        Assert.Equal(CooldownPriority.High, priority);
    }

    [Fact]
    public void GetCooldownPriority_UnknownCooldown_ReturnsMedium()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.80f, lowestHpPercent: 0.70f, injuredCount: 2, criticalCount: 0);

        var priority = planner.GetCooldownPriority("unknowncooldown");

        Assert.Equal(CooldownPriority.Medium, priority);
    }

    #endregion

    #region IsDamageSpikeExpected Tests

    [Fact]
    public void IsDamageSpikeExpected_SpikeImminent_ReturnsTrue()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(true);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.90f, lowestHpPercent: 0.85f, injuredCount: 1, criticalCount: 0);

        Assert.True(planner.IsDamageSpikeExpected());
    }

    [Fact]
    public void IsDamageSpikeExpected_SpikingTrend_ReturnsTrue()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Spiking);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.80f, lowestHpPercent: 0.70f, injuredCount: 2, criticalCount: 0);

        Assert.True(planner.IsDamageSpikeExpected());
    }

    [Fact]
    public void IsDamageSpikeExpected_StableAndNoSpike_ReturnsFalse()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.95f, lowestHpPercent: 0.90f, injuredCount: 0, criticalCount: 0);

        Assert.False(planner.IsDamageSpikeExpected());
    }

    #endregion

    #region GetHealingUrgency Tests

    [Fact]
    public void GetHealingUrgency_HealthyParty_ReturnsLowUrgency()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.95f, lowestHpPercent: 0.90f, injuredCount: 0, criticalCount: 0);

        var urgency = planner.GetHealingUrgency();

        Assert.True(urgency < 0.2f);
    }

    [Fact]
    public void GetHealingUrgency_LowHpParty_ReturnsHighUrgency()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.30f, lowestHpPercent: 0.20f, injuredCount: 4, criticalCount: 2);

        var urgency = planner.GetHealingUrgency();

        Assert.True(urgency > 0.5f);
    }

    [Fact]
    public void GetHealingUrgency_SpikingDamage_IncreasesUrgency()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Spiking);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(false);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.60f, lowestHpPercent: 0.50f, injuredCount: 3, criticalCount: 0);

        var urgency = planner.GetHealingUrgency();

        // A spiking trend applies a 1.5x multiplier.
        Assert.True(urgency > 0.5f);
    }

    [Fact]
    public void GetHealingUrgency_NeverExceedsOne()
    {
        var damageIntakeService = new Mock<IDamageIntakeService>();
        damageIntakeService.Setup(d => d.GetPartyDamageRate(It.IsAny<float>())).Returns(10000f);

        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Spiking);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(true);

        var planner = CreatePlanner(damageIntakeService: damageIntakeService, damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.10f, lowestHpPercent: 0.05f, injuredCount: 8, criticalCount: 4);

        var urgency = planner.GetHealingUrgency();

        Assert.True(urgency <= 1.0f);
    }

    #endregion

    #region ShouldConserveResources Tests

    [Fact]
    public void ShouldConserveResources_SpikeExpectedButHealthy_ReturnsTrue()
    {
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(true);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.85f, lowestHpPercent: 0.80f, injuredCount: 1, criticalCount: 0);

        Assert.True(planner.ShouldConserveResources());
    }

    [Fact]
    public void ShouldConserveResources_NoSpikeExpected_ReturnsFalse()
    {
        var planner = CreatePlanner();
        planner.Update(avgPartyHpPercent: 0.90f, lowestHpPercent: 0.85f, injuredCount: 1, criticalCount: 0);

        Assert.False(planner.ShouldConserveResources());
    }

    [Fact]
    public void ShouldConserveResources_SpikeExpectedButLowHp_ReturnsFalse()
    {
        // A spike is expected but party HP is already low, so nothing is conserved.
        var damageTrendService = new Mock<IDamageTrendService>();
        damageTrendService.Setup(d => d.GetPartyDamageTrend(It.IsAny<float>())).Returns(DamageTrend.Stable);
        damageTrendService.Setup(d => d.IsDamageSpikeImminent(It.IsAny<float>())).Returns(true);

        var planner = CreatePlanner(damageTrendService: damageTrendService);
        planner.Update(avgPartyHpPercent: 0.50f, lowestHpPercent: 0.40f, injuredCount: 3, criticalCount: 1);

        Assert.False(planner.ShouldConserveResources());
    }

    #endregion
}

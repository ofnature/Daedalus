using Daedalus.Config;
using Daedalus.Services.Tank;
using Xunit;

namespace Daedalus.Tests.Services.Tank;

public class TankCooldownServiceTests
{
    private static TankCooldownService CreateService(
        bool enableMitigation = true,
        float mitigationThreshold = 0.70f,
        bool useRampartOnCooldown = false,
        int sheltronMinGauge = 50)
    {
        var config = new TankConfig
        {
            EnableMitigation     = enableMitigation,
            MitigationThreshold  = mitigationThreshold,
            UseRampartOnCooldown = useRampartOnCooldown,
            SheltronMinGauge     = sheltronMinGauge,
        };
        return new TankCooldownService(config);
    }

    [Fact]
    public void RequestSwapMitigation_OpensWindow_AndForcesMitigationEvenAtFullHp()
    {
        var svc = CreateService();
        Assert.False(svc.ShouldUseSwapMitigation());

        svc.RequestSwapMitigation();

        Assert.True(svc.ShouldUseSwapMitigation());
        // Full HP, no incoming damage, no active mitigation: only the swap window forces it.
        Assert.True(svc.ShouldUseMitigation(hpPercent: 1.0f, incomingDamageRate: 0f, hasActiveMitigation: false));
    }

    [Fact]
    public void SwapMitigation_Disabled_WhenMitigationOff()
    {
        var svc = CreateService(enableMitigation: false);
        svc.RequestSwapMitigation();
        Assert.False(svc.ShouldUseSwapMitigation());
    }

    [Fact]
    public void ShouldUseMitigation_EnableMitigationFalse_ReturnsFalse()
    {
        var service = CreateService(enableMitigation: false);

        Assert.False(service.ShouldUseMitigation(0.50f, 600f, hasActiveMitigation: false));
    }

    [Fact]
    public void ShouldUseMitigation_NoActiveMit_BelowThreshold_ReturnsTrue()
    {
        var service = CreateService();

        Assert.True(service.ShouldUseMitigation(0.60f, 0f, hasActiveMitigation: false));
    }

    [Fact]
    public void ShouldUseMitigation_NoActiveMit_AboveThreshold_LowDamage_ReturnsFalse()
    {
        var service = CreateService();

        // Above the 0.70 threshold, and 100 damage/s is not above 500.
        Assert.False(service.ShouldUseMitigation(0.80f, 100f, hasActiveMitigation: false));
    }

    [Fact]
    public void ShouldUseMitigation_NoActiveMit_AboveThreshold_HighDamageAndBelowCap_ReturnsTrue()
    {
        var service = CreateService();

        // Below the 0.85 cap with more than 500 damage/s.
        Assert.True(service.ShouldUseMitigation(0.80f, 600f, hasActiveMitigation: false));
    }

    [Fact]
    public void ShouldUseMitigation_ActiveMit_AboveThirtyPercent_ReturnsFalse()
    {
        var service = CreateService();

        // With mitigation active, the no-stack guard holds above 0.30.
        Assert.False(service.ShouldUseMitigation(0.80f, 0f, hasActiveMitigation: true));
    }

    [Fact]
    public void ShouldUseMitigation_ActiveMit_AtOrBelowThirtyPercent_ReturnsTrue()
    {
        var service = CreateService();

        // 0.30 is not above 0.30, so the no-stack guard does not hold and the 0.70 threshold applies.
        Assert.True(service.ShouldUseMitigation(0.30f, 0f, hasActiveMitigation: true));
    }

    [Fact]
    public void ShouldUseMitigation_ActiveMit_ExactlyAboveThirtyPercent_ReturnsFalse()
    {
        var service = CreateService();

        Assert.False(service.ShouldUseMitigation(0.31f, 0f, hasActiveMitigation: true));
    }

    [Fact]
    public void ShouldUseMajorCooldown_EnableMitigationFalse_ReturnsFalse()
    {
        var service = CreateService(enableMitigation: false);

        Assert.False(service.ShouldUseMajorCooldown(0.30f, 1500f));
    }

    [Fact]
    public void ShouldUseMajorCooldown_HighDamageRate_ReturnsTrue()
    {
        var service = CreateService();

        // The damage threshold is 1000/s.
        Assert.True(service.ShouldUseMajorCooldown(0.90f, 1001f));
    }

    [Fact]
    public void ShouldUseMajorCooldown_CriticallyLowHp_ReturnsTrue()
    {
        var service = CreateService();

        // The HP threshold is 0.40.
        Assert.True(service.ShouldUseMajorCooldown(0.35f, 0f));
    }

    [Fact]
    public void ShouldUseMajorCooldown_UseRampartOnCooldown_ModerateDamage_ReturnsTrue()
    {
        var service = CreateService(useRampartOnCooldown: true);

        // With UseRampartOnCooldown the damage threshold drops to 200/s.
        Assert.True(service.ShouldUseMajorCooldown(0.90f, 300f));
    }

    [Fact]
    public void ShouldUseMajorCooldown_DefaultConfig_ModerateDamageHighHp_ReturnsFalse()
    {
        var service = CreateService();

        // 300/s is below 1000 and 0.80 is above 0.40.
        Assert.False(service.ShouldUseMajorCooldown(0.80f, 300f));
    }

    [Fact]
    public void ShouldUseShortCooldown_EnableMitigationFalse_ReturnsFalse()
    {
        var service = CreateService(enableMitigation: false);

        Assert.False(service.ShouldUseShortCooldown(0.50f, gaugeValue: 80, minGauge: 50));
    }

    [Fact]
    public void ShouldUseShortCooldown_GaugeBelowMin_ReturnsFalse()
    {
        var service = CreateService(sheltronMinGauge: 50);

        Assert.False(service.ShouldUseShortCooldown(0.50f, gaugeValue: 40, minGauge: 50));
    }

    [Fact]
    public void ShouldUseShortCooldown_GaugeAtMin_HpBelowThreshold_ReturnsTrue()
    {
        var service = CreateService(sheltronMinGauge: 50);

        // Gauge 50 meets both minimums and 0.60 is below the 0.70 threshold.
        Assert.True(service.ShouldUseShortCooldown(0.60f, gaugeValue: 50, minGauge: 50));
    }

    [Fact]
    public void ShouldUseShortCooldown_MaxGauge_HpBelowNinetyPercent_ReturnsTrue()
    {
        var service = CreateService(sheltronMinGauge: 50);

        // A full gauge (100) fires below 0.90.
        Assert.True(service.ShouldUseShortCooldown(0.80f, gaugeValue: 100, minGauge: 50));
    }

    [Fact]
    public void ShouldUseShortCooldown_MaxGauge_HpAboveNinetyPercent_ReturnsFalse()
    {
        var service = CreateService(sheltronMinGauge: 50);

        // 0.95 is above both the full-gauge line (0.90) and the threshold (0.70).
        Assert.False(service.ShouldUseShortCooldown(0.95f, gaugeValue: 100, minGauge: 50));
    }

    [Fact]
    public void ShouldUseShortCooldown_HpAboveThreshold_GaugeBelowMax_ReturnsFalse()
    {
        var service = CreateService(sheltronMinGauge: 50);

        // 0.75 is above the 0.70 threshold and gauge 60 is not full.
        Assert.False(service.ShouldUseShortCooldown(0.75f, gaugeValue: 60, minGauge: 50));
    }
}

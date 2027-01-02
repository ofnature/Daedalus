using Daedalus.Services.Resource;
using Xunit;

namespace Daedalus.Tests.Services.Resource;

public class MpForecastServiceTests
{
    [Fact]
    public void Update_SetsCurrentMpAndMaxMp()
    {
        var service = new MpForecastService();

        service.Update(7500, 10000, hasLucidDreaming: false);

        Assert.Equal(7500, service.CurrentMp);
        Assert.Equal(10000, service.MaxMp);
    }

    [Fact]
    public void Update_ZeroMaxMp_DefaultsToTenThousand()
    {
        var service = new MpForecastService();

        service.Update(5000, 0, hasLucidDreaming: false);

        Assert.Equal(10000, service.MaxMp);
    }

    [Fact]
    public void Update_SetsLucidDreamingFlag()
    {
        var service = new MpForecastService();

        service.Update(10000, 10000, hasLucidDreaming: true);

        Assert.True(service.IsLucidDreamingActive);
    }

    [Fact]
    public void MpPercent_ReflectsCurrentOverMax()
    {
        var service = new MpForecastService();
        service.Update(5000, 10000, hasLucidDreaming: false);

        var percent = service.MpPercent;

        Assert.Equal(0.5f, percent, precision: 5);
    }

    [Fact]
    public void GetMpRegenRate_NoLucid_ReturnsBaseRegen()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        // (10000 * 0.02) / 3 = 66.6667 MP/s
        var rate = service.GetMpRegenRate();

        Assert.Equal(66.6667f, rate, precision: 3);
    }

    [Fact]
    public void GetMpRegenRate_WithLucid_ReturnsBaseRegenPlusBonus()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: true);

        // (10000 * 0.02 + 10000 * 0.055) / 3 = 250 MP/s
        var rate = service.GetMpRegenRate();

        Assert.Equal(250.0f, rate, precision: 3);
    }

    [Fact]
    public void GetMpRegenRate_BaseRegen_Formula_Verified()
    {
        var service = new MpForecastService();
        service.Update(6000, 6000, hasLucidDreaming: false);

        // (6000 * 0.02) / 3 = 40 MP/s
        var rate = service.GetMpRegenRate();

        Assert.Equal(40.0f, rate, precision: 3);
    }

    [Fact]
    public void GetMpConsumptionRate_NoExpenditures_ReturnsZero()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        var rate = service.GetMpConsumptionRate();

        Assert.Equal(0f, rate);
    }

    [Fact]
    public void RecordMpExpenditure_ZeroAmount_NotRecorded()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        service.RecordMpExpenditure(0);

        Assert.Equal(0f, service.GetMpConsumptionRate());
    }

    [Fact]
    public void RecordMpExpenditure_NegativeAmount_NotRecorded()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        service.RecordMpExpenditure(-500);

        Assert.Equal(0f, service.GetMpConsumptionRate());
    }

    [Fact]
    public void PredictMpAtTime_ZeroSeconds_ReturnsCurrentMp()
    {
        var service = new MpForecastService();
        service.Update(7000, 10000, hasLucidDreaming: false);

        var predicted = service.PredictMpAtTime(0f);

        Assert.Equal(7000, predicted);
    }

    [Fact]
    public void PredictMpAtTime_NegativeSeconds_ReturnsCurrentMp()
    {
        var service = new MpForecastService();
        service.Update(7000, 10000, hasLucidDreaming: false);

        var predicted = service.PredictMpAtTime(-5f);

        Assert.Equal(7000, predicted);
    }

    [Fact]
    public void PredictMpAtTime_PositiveSeconds_NoConsumption_ReturnsRegenAdded()
    {
        var service = new MpForecastService();
        service.Update(5000, 10000, hasLucidDreaming: false);

        // 3s is one 3s tick of 10000 * 0.02 = 200 MP. Ticks are fractional, so 1.5s would give 100.
        var predicted = service.PredictMpAtTime(3.0f);

        Assert.Equal(5200, predicted);
    }

    [Fact]
    public void PredictMpAtTime_ClampsAtMaxMp()
    {
        var service = new MpForecastService();
        service.Update(9900, 10000, hasLucidDreaming: false);

        var predicted = service.PredictMpAtTime(300.0f);

        Assert.Equal(10000, predicted);
    }

    [Fact]
    public void PredictMpAtTime_ClampsAtZero()
    {
        var service = new MpForecastService();
        service.Update(0, 10000, hasLucidDreaming: false);

        var predicted = service.PredictMpAtTime(0f);

        Assert.Equal(0, predicted);
    }

    [Fact]
    public void SecondsUntilOom_NoConsumption_ReturnsMaxValue()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        var result = service.SecondsUntilOom();

        Assert.Equal(float.MaxValue, result);
    }

    [Fact]
    public void SecondsUntilOom_AlreadyAtReserve_NoConsumption_ReturnsMaxValue()
    {
        // With no consumption the net rate is not negative, which returns MaxValue before the reserve check.
        var service = new MpForecastService();
        service.Update(2400, 10000, hasLucidDreaming: false);

        var result = service.SecondsUntilOom(reserveMp: 2400);

        Assert.Equal(float.MaxValue, result);
    }

    [Fact]
    public void SecondsUntilOom_BelowReserve_NoConsumption_ReturnsMaxValue()
    {
        // With no consumption the net rate is not negative, which returns MaxValue before the reserve check.
        var service = new MpForecastService();
        service.Update(1000, 10000, hasLucidDreaming: false);

        var result = service.SecondsUntilOom(reserveMp: 2400);

        Assert.Equal(float.MaxValue, result);
    }

    [Fact]
    public void SecondsUntilOom_AtReserve_WithExpenditure_ReturnsZero()
    {
        // The 1s minimum window gives the expenditure a non-zero rate with no elapsed time.
        var service = new MpForecastService();
        service.Update(currentMp: 2400, maxMp: 10000, hasLucidDreaming: false);
        service.RecordMpExpenditure(800);

        var result = service.SecondsUntilOom(reserveMp: 2400);

        Assert.Equal(0f, result);
    }

    [Fact]
    public void GetTimeUntilMpBelowThreshold_AlreadyBelowThreshold_NoConsumption_ReturnsMaxValue()
    {
        // With no consumption the net rate is not negative, which returns MaxValue before the threshold check.
        var service = new MpForecastService();
        service.Update(3000, 10000, hasLucidDreaming: false);

        var result = service.GetTimeUntilMpBelowThreshold(5000);

        Assert.Equal(float.MaxValue, result);
    }

    [Fact]
    public void GetTimeUntilMpBelowThreshold_BelowThreshold_WithExpenditure_ReturnsZero()
    {
        // The 1s minimum window gives the expenditure a non-zero rate with no elapsed time.
        var service = new MpForecastService();
        service.Update(currentMp: 3000, maxMp: 10000, hasLucidDreaming: false);
        service.RecordMpExpenditure(800);

        var result = service.GetTimeUntilMpBelowThreshold(thresholdMp: 4000);

        Assert.Equal(0f, result);
    }

    [Fact]
    public void GetTimeUntilMpBelowThreshold_NoConsumption_ReturnsMaxValue()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        var result = service.GetTimeUntilMpBelowThreshold(5000);

        Assert.Equal(float.MaxValue, result);
    }

    [Fact]
    public void CanAffordSpellIn_InstantCast_CurrentMpSufficient_ReturnsTrue()
    {
        var service = new MpForecastService();
        service.Update(5000, 10000, hasLucidDreaming: false);

        var result = service.CanAffordSpellIn(1500, castTime: 0f);

        Assert.True(result);
    }

    [Fact]
    public void CanAffordSpellIn_InstantCast_InsufficientMp_ReturnsFalse()
    {
        var service = new MpForecastService();
        service.Update(1000, 10000, hasLucidDreaming: false);

        var result = service.CanAffordSpellIn(1500, castTime: 0f);

        Assert.False(result);
    }

    [Fact]
    public void CanAffordSpellIn_WithCastTime_EnoughRegenToAfford_ReturnsTrue()
    {
        // A 3s cast regens one 200 MP tick, so 9800 MP predicts 10000.
        var service = new MpForecastService();
        service.Update(9800, 10000, hasLucidDreaming: false);

        var result = service.CanAffordSpellIn(200, castTime: 3.0f);

        Assert.True(result);
    }

    [Fact]
    public void ConservationMode_InitiallyFalse()
    {
        var service = new MpForecastService();

        Assert.False(service.IsInConservationMode);
    }

    [Fact]
    public void ConservationMode_HighMpNoConsumption_RemainsOff()
    {
        var service = new MpForecastService();
        service.Update(9000, 10000, hasLucidDreaming: false);

        // Update already ran UpdateConservationMode.
        var inConservation = service.IsInConservationMode;

        Assert.False(inConservation);
    }

    [Fact]
    public void GetNetMpRate_NoConsumption_EqualsRegenRate()
    {
        var service = new MpForecastService();
        service.Update(10000, 10000, hasLucidDreaming: false);

        var netRate  = service.GetNetMpRate();
        var regenRate = service.GetMpRegenRate();

        Assert.Equal(regenRate, netRate, precision: 5);
    }
}

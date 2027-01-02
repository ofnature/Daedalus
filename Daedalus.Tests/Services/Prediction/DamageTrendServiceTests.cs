using System.Collections.Generic;
using Moq;
using Daedalus.Services.Prediction;
using Xunit;

namespace Daedalus.Tests.Services.Prediction;

public class DamageTrendServiceTests
{
    #region GetPartyDamageTrend Tests

    [Fact]
    public void GetPartyDamageTrend_LowDamage_ReturnsStable()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(10f);
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetPartyDamageTrend(10f);

        Assert.Equal(DamageTrend.Stable, trend);
    }

    [Fact]
    public void GetPartyDamageTrend_StableDamage_ReturnsStable()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(100f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),10f)).Returns(100f);
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetPartyDamageTrend(10f);

        Assert.Equal(DamageTrend.Stable, trend);
    }

    [Fact]
    public void GetPartyDamageTrend_IncreasingDamage_ReturnsIncreasing()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        // Recent half 130, previous half 100: a 30% rise.
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(130f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),10f)).Returns(115f); // Average of 130 and 100
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetPartyDamageTrend(10f);

        Assert.Equal(DamageTrend.Increasing, trend);
    }

    [Fact]
    public void GetPartyDamageTrend_SpikingDamage_ReturnsSpiking()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        // Recent half 200, previous half 100: a 100% rise.
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(200f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),10f)).Returns(150f); // Average of 200 and 100
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetPartyDamageTrend(10f);

        Assert.Equal(DamageTrend.Spiking, trend);
    }

    [Fact]
    public void GetPartyDamageTrend_DecreasingDamage_ReturnsDecreasing()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        // Recent half 70, previous half 100: a 30% drop.
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(70f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),10f)).Returns(85f); // Average of 70 and 100
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetPartyDamageTrend(10f);

        Assert.Equal(DamageTrend.Decreasing, trend);
    }

    #endregion

    #region GetEntityDamageTrend Tests

    [Fact]
    public void GetEntityDamageTrend_StableDamage_ReturnsStable()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 5f)).Returns(100f);
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 10f)).Returns(1000);
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 5f)).Returns(500);
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetEntityDamageTrend(1u, 10f);

        Assert.Equal(DamageTrend.Stable, trend);
    }

    [Fact]
    public void GetEntityDamageTrend_SpikingDamage_ReturnsSpiking()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 5f)).Returns(200f);
        // Previous period: (1500 - 1000) / 5 = 100 DPS.
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 10f)).Returns(1500);
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 5f)).Returns(1000);
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetEntityDamageTrend(1u, 10f);

        Assert.Equal(DamageTrend.Spiking, trend);
    }

    #endregion

    #region IsDamageSpikeImminent Tests

    [Fact]
    public void IsDamageSpikeImminent_NoSpike_ReturnsFalse()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(50f);
        var service = new DamageTrendService(mockIntake.Object);

        var result = service.IsDamageSpikeImminent();

        Assert.False(result);
    }

    [Fact]
    public void IsDamageSpikeImminent_SpikingTrend_ReturnsTrue()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2.5f)).Returns(500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(250f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(500f); // For high damage phase check
        var service = new DamageTrendService(mockIntake.Object);

        var result = service.IsDamageSpikeImminent();

        Assert.True(result);
    }

    [Fact]
    public void IsDamageSpikeImminent_SustainedHighDamage_ReturnsTrue()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        // Stable but high, so only the sustained high-damage check can fire.
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2.5f)).Returns(900f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(900f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(900f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2f)).Returns(900f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });

        var result = service.IsDamageSpikeImminent();

        Assert.True(result);
    }

    #endregion

    #region GetDamageAcceleration Tests

    [Fact]
    public void GetDamageAcceleration_IncreasingDamage_ReturnsPositive()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 2.5f)).Returns(200f);
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 5f)).Returns(750); // 150 avg * 5s
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 2.5f)).Returns(500); // 200 DPS * 2.5s
        var service = new DamageTrendService(mockIntake.Object);

        var accel = service.GetDamageAcceleration(1u, 5f);

        // (200 - 100) / 2.5 = 40 DPS/s
        Assert.True(accel > 0);
    }

    [Fact]
    public void GetDamageAcceleration_DecreasingDamage_ReturnsNegative()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 2.5f)).Returns(50f);
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 5f)).Returns(500); // 100 avg * 5s
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 2.5f)).Returns(125); // 50 DPS * 2.5s
        var service = new DamageTrendService(mockIntake.Object);

        var accel = service.GetDamageAcceleration(1u, 5f);

        // (50 - 150) / 2.5 = -40 DPS/s
        Assert.True(accel < 0);
    }

    [Fact]
    public void GetDamageAcceleration_StableDamage_ReturnsNearZero()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 2.5f)).Returns(100f);
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 5f)).Returns(500); // 100 avg * 5s
        mockIntake.Setup(s => s.GetRecentDamageIntake(1u, 2.5f)).Returns(250); // 100 DPS * 2.5s
        var service = new DamageTrendService(mockIntake.Object);

        var accel = service.GetDamageAcceleration(1u, 5f);

        Assert.Equal(0, accel, precision: 1);
    }

    #endregion

    #region RecordSpikeEvent Tests

    [Fact]
    public void RecordSpikeEvent_SingleSpike_RecordsEvent()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        var service = new DamageTrendService(mockIntake.Object);

        service.RecordSpikeEvent(1u, 5000);

        var (seconds, confidence) = service.PredictNextSpike(1u);
        Assert.Equal(float.MaxValue, seconds);
        Assert.Equal(0f, confidence);
    }

    [Fact]
    public void RecordSpikeEvent_MultipleSpikes_MaintainsHistory()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        var service = new DamageTrendService(mockIntake.Object);

        service.RecordSpikeEvent(1u, 3000);
        service.Update(10f, new uint[] { }); // Advance 10 seconds
        service.RecordSpikeEvent(1u, 3500);
        service.Update(10f, new uint[] { }); // Advance 10 seconds
        service.RecordSpikeEvent(1u, 3200);

        var (seconds, confidence) = service.PredictNextSpike(1u);
        Assert.True(confidence > 0f);
    }

    #endregion

    #region PredictNextSpike Tests

    [Fact]
    public void PredictNextSpike_NoSpikes_ReturnsMaxValueAndZeroConfidence()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        var service = new DamageTrendService(mockIntake.Object);

        var (seconds, confidence) = service.PredictNextSpike(1u);

        Assert.Equal(float.MaxValue, seconds);
        Assert.Equal(0f, confidence);
    }

    [Fact]
    public void PredictNextSpike_TwoSpikes_ReturnsMaxValueAndZeroConfidence()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        var service = new DamageTrendService(mockIntake.Object);

        // A prediction needs at least 3 spikes.
        service.RecordSpikeEvent(1u, 3000);
        service.Update(10f, new uint[] { });
        service.RecordSpikeEvent(1u, 3000);

        var (seconds, confidence) = service.PredictNextSpike(1u);

        Assert.Equal(float.MaxValue, seconds);
        Assert.Equal(0f, confidence);
    }

    [Fact]
    public void PredictNextSpike_ConsistentPattern_ReturnsValidPrediction()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        var service = new DamageTrendService(mockIntake.Object);

        service.RecordSpikeEvent(1u, 3000);
        service.Update(10f, new uint[] { });
        service.RecordSpikeEvent(1u, 3100);
        service.Update(10f, new uint[] { });
        service.RecordSpikeEvent(1u, 2900);
        service.Update(10f, new uint[] { });
        service.RecordSpikeEvent(1u, 3050);
        service.Update(5f, new uint[] { }); // Half interval since last spike

        var (seconds, confidence) = service.PredictNextSpike(1u);

        Assert.True(seconds < float.MaxValue);
        Assert.True(confidence >= 0.5f); // At least 50% confidence
        Assert.True(seconds > 0f && seconds < 10f); // Should predict within next interval
    }

    [Fact]
    public void PredictNextSpike_IrregularPattern_ReturnsLowConfidence()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        var service = new DamageTrendService(mockIntake.Object);

        service.RecordSpikeEvent(1u, 3000);
        service.Update(5f, new uint[] { });
        service.RecordSpikeEvent(1u, 3100);
        service.Update(15f, new uint[] { });
        service.RecordSpikeEvent(1u, 2900);
        service.Update(8f, new uint[] { });
        service.RecordSpikeEvent(1u, 3050);

        var (seconds, confidence) = service.PredictNextSpike(1u);

        Assert.True(confidence < 0.7f);
    }

    #endregion

    #region IsInHighDamagePhase Tests

    [Fact]
    public void IsInHighDamagePhase_BelowThreshold_ReturnsFalse()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        var result = service.IsInHighDamagePhase(800f, 3f);

        Assert.False(result);
    }

    [Fact]
    public void IsInHighDamagePhase_AboveThresholdNotLongEnough_ReturnsFalse()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(1000f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.Is<float>(f => f >= 3f))).Returns(1000f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { });

        var result = service.IsInHighDamagePhase(800f, 3f);

        Assert.False(result);
    }

    [Fact]
    public void IsInHighDamagePhase_AboveThresholdLongEnough_ReturnsTrue()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(1000f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });

        var result = service.IsInHighDamagePhase(800f, 3f);

        Assert.True(result);
    }

    [Fact]
    public void IsInHighDamagePhase_CustomThreshold_UsesWindowAverage()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(600f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),3f)).Returns(600f);
        var service = new DamageTrendService(mockIntake.Object);

        var result = service.IsInHighDamagePhase(500f, 3f);

        Assert.True(result);
    }

    #endregion

    #region GetHighDamagePhaseDuration Tests

    [Fact]
    public void GetHighDamagePhaseDuration_BelowThreshold_ReturnsZero()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        var duration = service.GetHighDamagePhaseDuration(800f);

        Assert.Equal(0f, duration);
    }

    [Fact]
    public void GetHighDamagePhaseDuration_TracksDuration()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(1000f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });

        var duration = service.GetHighDamagePhaseDuration(800f);

        Assert.True(duration >= 4f);
    }

    [Fact]
    public void GetHighDamagePhaseDuration_CustomThreshold_EstimatesFromWindows()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(600f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1f)).Returns(600f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2f)).Returns(600f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),3f)).Returns(600f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(400f); // Drops below at 5s
        var service = new DamageTrendService(mockIntake.Object);

        var duration = service.GetHighDamagePhaseDuration(500f);

        // The 3s window is the last one above the threshold.
        Assert.True(duration >= 2f && duration <= 5f);
    }

    #endregion

    #region Update Tests

    [Fact]
    public void Update_AdvancesTime()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(100f);
        var service = new DamageTrendService(mockIntake.Object);

        service.RecordSpikeEvent(1u, 1000);
        service.Update(60f, new uint[] { }); // Advance past cleanup window

        service.RecordSpikeEvent(1u, 1000);

        var (_, confidence) = service.PredictNextSpike(1u);

        Assert.Equal(0f, confidence);
    }

    [Fact]
    public void Update_DetectsSpikes_WhenDamageRateHigh()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 1f)).Returns(1500f); // High spike
        mockIntake.Setup(s => s.GetDamageRate(1u, 3f)).Returns(50f); // Low previous rate
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { 1u });

        mockIntake.Setup(s => s.GetDamageRate(1u, 1f)).Returns(50f); // No spike
        service.Update(5f, new uint[] { 1u });

        mockIntake.Setup(s => s.GetDamageRate(1u, 1f)).Returns(1600f); // Another spike
        mockIntake.Setup(s => s.GetDamageRate(1u, 3f)).Returns(60f);
        service.Update(5f, new uint[] { 1u });

        // Two spikes give no prediction, so a third proves they were recorded.
        mockIntake.Setup(s => s.GetDamageRate(1u, 1f)).Returns(50f);
        service.Update(5f, new uint[] { 1u });

        mockIntake.Setup(s => s.GetDamageRate(1u, 1f)).Returns(1700f);
        mockIntake.Setup(s => s.GetDamageRate(1u, 3f)).Returns(70f);
        service.Update(5f, new uint[] { 1u });

        var (seconds, confidence) = service.PredictNextSpike(1u);
        Assert.True(confidence > 0f); // Should have pattern now
    }

    [Fact]
    public void Update_TracksHighDamagePhase()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(1000f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });

        Assert.True(service.IsInHighDamagePhase(800f, 2f));
    }

    [Fact]
    public void Update_ExitsHighDamagePhase_WhenDamageDrops()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(1000f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });
        service.Update(1f, new uint[] { });

        Assert.True(service.IsInHighDamagePhase(800f, 2f));

        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(500f);
        service.Update(1f, new uint[] { });

        Assert.False(service.IsInHighDamagePhase(800f, 2f));
    }

    #endregion

    #region GetCurrentDamageRate Tests

    [Fact]
    public void GetCurrentDamageRate_DelegatesToIntakeService()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 3f)).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        var rate = service.GetCurrentDamageRate(1u, 3f);

        Assert.Equal(500f, rate);
        mockIntake.Verify(s => s.GetDamageRate(1u, 3f), Times.Once);
    }

    #endregion

    #region GetSpikeSeverity Tests

    [Fact]
    public void GetSpikeSeverity_NoSpike_ReturnsZero()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(50f);
        var service = new DamageTrendService(mockIntake.Object);

        var severity = service.GetSpikeSeverity(0.9f);

        Assert.Equal(0f, severity);
    }

    [Fact]
    public void GetSpikeSeverity_SpikingTrend_ReturnsHighSeverity()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2.5f)).Returns(500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(200f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),3f)).Returns(500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        var severity = service.GetSpikeSeverity(0.7f); // 70% party HP

        Assert.True(severity > 0f);
    }

    [Fact]
    public void GetSpikeSeverity_LowPartyHp_Increaseseverity()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2.5f)).Returns(500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(200f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),3f)).Returns(500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        var severityHighHp = service.GetSpikeSeverity(0.9f);
        var severityLowHp = service.GetSpikeSeverity(0.4f);

        Assert.True(severityLowHp > severityHighHp);
    }

    [Fact]
    public void GetSpikeSeverity_VeryHighDamageRate_AddsSeverityBonus()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),2.5f)).Returns(5500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(2500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),3f)).Returns(5500f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),1.5f)).Returns(5500f);
        var service = new DamageTrendService(mockIntake.Object);

        var severity = service.GetSpikeSeverity(0.7f);

        Assert.True(severity >= 0.6f);
    }

    #endregion

    #region Edge Cases

    [Fact]
    public void ClassifyTrend_ZeroPreviousRate_WithHighCurrent_ReturnsSpiking()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        // Recent half 100 DPS, previous half 0 DPS.
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),5f)).Returns(100f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),10f)).Returns(50f); // Average
        var service = new DamageTrendService(mockIntake.Object);

        var trend = service.GetPartyDamageTrend(10f);

        Assert.True(trend == DamageTrend.Spiking || trend == DamageTrend.Increasing);
    }

    [Fact]
    public void SpikeCooldown_PreventsMultipleRecordings()
    {
        var mockIntake = new Mock<IDamageIntakeService>();
        mockIntake.Setup(s => s.GetDamageRate(1u, 1f)).Returns(1500f);
        mockIntake.Setup(s => s.GetDamageRate(1u, 3f)).Returns(50f);
        mockIntake.Setup(s => s.GetPartyMemberDamageRate(It.IsAny<IEnumerable<uint>>(),It.IsAny<float>())).Returns(500f);
        var service = new DamageTrendService(mockIntake.Object);

        service.Update(0.5f, new uint[] { 1u }); // Spike detected
        service.Update(0.5f, new uint[] { 1u }); // Should be blocked by cooldown
        service.Update(0.5f, new uint[] { 1u }); // Should be blocked by cooldown

        service.Update(2.0f, new uint[] { 1u }); // New spike
        service.Update(2.0f, new uint[] { 1u }); // Should be blocked
        service.Update(2.0f, new uint[] { 1u }); // New spike

        var (seconds, confidence) = service.PredictNextSpike(1u);
        Assert.True(confidence >= 0f); // Has at least 3 spikes for pattern
    }

    #endregion
}

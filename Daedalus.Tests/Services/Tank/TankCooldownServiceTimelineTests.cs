using Moq;
using Daedalus.Config;
using Daedalus.Services.Tank;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;
using Xunit;

namespace Daedalus.Tests.Services.Tank;

public sealed class TankCooldownServiceTimelineTests
{
    private static TankConfig DefaultConfig() => new() { EnableMitigation = true };

    private static Mock<ITimelineService> ActiveTimeline(float confidence = 0.9f)
    {
        var mock = new Mock<ITimelineService>();
        mock.Setup(x => x.IsActive).Returns(true);
        mock.Setup(x => x.Confidence).Returns(confidence);
        return mock;
    }

    [Fact]
    public void ShouldUseMajorCooldown_TankBusterSoonHighConfidence_ReturnsTrue()
    {
        // Soon means 8s or less, high confidence 0.8 or more.
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 5f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.9f));
        var sut = new TankCooldownService(DefaultConfig(), timeline.Object);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 0f);

        Assert.True(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_TankBusterSoonLowConfidence_ReturnsFalse()
    {
        var timeline = ActiveTimeline(confidence: 0.5f);
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 5f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.5f));
        var sut = new TankCooldownService(DefaultConfig(), timeline.Object);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 0f);

        Assert.False(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_TankBusterNotSoon_ReturnsFalse()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 20f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.9f));
        var sut = new TankCooldownService(DefaultConfig(), timeline.Object);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 0f);

        Assert.False(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_NextTankBusterNull_ReturnsFalse()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns((MechanicPrediction?)null);
        var sut = new TankCooldownService(DefaultConfig(), timeline.Object);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 0f);

        Assert.False(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_TimelineInactive_FallsBackToExistingLogic()
    {
        var timeline = new Mock<ITimelineService>();
        timeline.Setup(x => x.IsActive).Returns(false);
        var sut = new TankCooldownService(DefaultConfig(), timeline.Object);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 1500f);

        Assert.True(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_NullTimeline_FallsBackToExistingLogic()
    {
        var sut = new TankCooldownService(DefaultConfig(), timelineService: null);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 1500f);

        Assert.True(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_NullTimeline_LowDamage_ReturnsFalse()
    {
        var sut = new TankCooldownService(DefaultConfig(), timelineService: null);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 50f);

        Assert.False(result);
    }

    [Fact]
    public void ShouldUseMajorCooldown_MitigationDisabled_ReturnsFalse_EvenWithTankBuster()
    {
        var config = new TankConfig { EnableMitigation = false };
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 3f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.95f));
        var sut = new TankCooldownService(config, timeline.Object);

        var result = sut.ShouldUseMajorCooldown(hpPercent: 0.95f, incomingDamageRate: 0f);

        Assert.False(result);
    }
}

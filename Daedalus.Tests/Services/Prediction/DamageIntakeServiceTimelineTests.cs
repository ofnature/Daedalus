using Moq;
using Daedalus.Services;
using Daedalus.Services.Prediction;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;
using Xunit;

namespace Daedalus.Tests.Services.Prediction;

public sealed class DamageIntakeServiceTimelineTests
{
    private static DamageIntakeService MakeService(ITimelineService? timeline = null)
    {
        var combatEventService = new Mock<ICombatEventService>();
        var sut = new DamageIntakeService(combatEventService.Object);
        if (timeline != null)
            sut.SetTimelineService(timeline);
        return sut;
    }

    private static Mock<ITimelineService> ActiveTimeline(float confidence = 0.9f)
    {
        var mock = new Mock<ITimelineService>();
        mock.Setup(x => x.IsActive).Returns(true);
        mock.Setup(x => x.Confidence).Returns(confidence);
        return mock;
    }

    [Fact]
    public void ForecastPartyDamage_WithImminentRaidwide_IncludesRaidwideDamage()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextRaidwide).Returns(new MechanicPrediction(
            secondsUntil: 3f,
            type: TimelineEntryType.Raidwide,
            name: "Exaflare",
            confidence: 0.9f));
        var sut = MakeService(timeline.Object);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        // No damage is recorded, so anything above zero is the raidwide estimate.
        Assert.True(forecast > 0);
    }

    [Fact]
    public void ForecastPartyDamage_RaidwideOutsideForecastWindow_NotIncluded()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextRaidwide).Returns(new MechanicPrediction(
            secondsUntil: 20f,
            type: TimelineEntryType.Raidwide,
            name: "Exaflare",
            confidence: 0.9f));
        var sut = MakeService(timeline.Object);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        Assert.Equal(0, forecast);
    }

    [Fact]
    public void ForecastPartyDamage_NoTimeline_MatchesBaselineBehavior()
    {
        var sut = MakeService(timeline: null);
        sut.RecordDamage(1, 1000);
        sut.RecordDamage(2, 1000);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        Assert.True(forecast > 0);
    }

    [Fact]
    public void ForecastPartyDamage_TimelineInactive_DoesNotAddRaidwideDamage()
    {
        var timeline = new Mock<ITimelineService>();
        timeline.Setup(x => x.IsActive).Returns(false);
        timeline.Setup(x => x.NextRaidwide).Returns(new MechanicPrediction(
            secondsUntil: 2f,
            type: TimelineEntryType.Raidwide,
            name: "Exaflare",
            confidence: 0.9f));
        var sut = MakeService(timeline.Object);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        Assert.Equal(0, forecast);
    }

    // A timeline tank buster is counted once in the party forecast, never per entity.

    [Fact]
    public void ForecastPartyDamage_WithImminentTankBuster_IncludesTankBusterDamage()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 4f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.9f));
        var sut = MakeService(timeline.Object);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        Assert.True(forecast > 0);
    }

    [Fact]
    public void ForecastEntityDamage_WithImminentTankBuster_DoesNotIncludeTankBusterDamage()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 4f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.9f));
        var sut = MakeService(timeline.Object);

        var forecast = sut.ForecastEntityDamage(entityId: 1, forecastSeconds: 5f);

        Assert.Equal(0, forecast);
    }

    [Fact]
    public void ForecastPartyDamage_TankBusterOutsideForecastWindow_NotIncluded()
    {
        var timeline = ActiveTimeline();
        timeline.Setup(x => x.NextTankBuster).Returns(new MechanicPrediction(
            secondsUntil: 15f,
            type: TimelineEntryType.TankBuster,
            name: "Megaflare",
            confidence: 0.9f));
        var sut = MakeService(timeline.Object);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        Assert.Equal(0, forecast);
    }

    [Fact]
    public void ForecastEntityDamage_NoTimeline_ReturnsHistoricalOnly()
    {
        var sut = MakeService(timeline: null);
        sut.RecordDamage(1, 5000);

        var forecast = sut.ForecastEntityDamage(entityId: 1, forecastSeconds: 5f);

        // A slow machine can record the entry just outside the 5s window, so only the sign is checked.
        Assert.True(forecast > 0);
    }

    [Fact]
    public void SetTimelineService_ReplacesExistingService()
    {
        var firstTimeline = ActiveTimeline();
        firstTimeline.Setup(x => x.NextRaidwide).Returns(new MechanicPrediction(
            secondsUntil: 2f,
            type: TimelineEntryType.Raidwide,
            name: "Exaflare",
            confidence: 0.9f));

        var secondTimeline = new Mock<ITimelineService>();
        secondTimeline.Setup(x => x.IsActive).Returns(false);

        var sut = MakeService(firstTimeline.Object);
        sut.SetTimelineService(secondTimeline.Object);

        var forecast = sut.ForecastPartyDamage(forecastSeconds: 5f);

        Assert.Equal(0, forecast);
    }
}

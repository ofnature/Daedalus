using Dalamud.Plugin.Services;
using Daedalus.Services;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;
using Moq;

namespace Daedalus.Tests.Timeline;

/// <summary>Cached predictions belong to one pull and must not carry into the next.</summary>
public class TimelinePredictionResetTests
{
    private const uint P1sZone = 1003;

    private static (TimelineService Service, Mock<ICombatEventService> Combat) Create()
    {
        var combat = new Mock<ICombatEventService>();
        var service = new TimelineService(new Mock<IPluginLog>().Object, combat.Object);
        service.LoadForZone(P1sZone);
        return (service, combat);
    }

    private static void Frame(TimelineService service, Mock<ICombatEventService> combat, bool inCombat, float time)
    {
        combat.Setup(x => x.IsInCombat).Returns(inCombat);
        combat.Setup(x => x.GetCombatDurationSeconds()).Returns(time);
        service.Update();
    }

    [Fact]
    public void NextPull_StartsWithFreshPredictions()
    {
        var (service, combat) = Create();
        Frame(service, combat, inCombat: true, time: 200f);
        Frame(service, combat, inCombat: false, time: 0f);
        Frame(service, combat, inCombat: true, time: 1f);

        var fresh = service.GetNextMechanic(TimelineEntryType.Raidwide);
        Assert.NotNull(fresh);
        Assert.Equal(fresh!.Value.SecondsUntil, service.NextRaidwide!.Value.SecondsUntil, 3);
    }

    [Fact]
    public void FirstPull_PredictsFromCombatStart()
    {
        var (service, combat) = Create();
        Frame(service, combat, inCombat: true, time: 1f);

        var fresh = service.GetNextMechanic(TimelineEntryType.Raidwide);
        Assert.NotNull(fresh);
        Assert.Equal(fresh!.Value.SecondsUntil, service.NextRaidwide!.Value.SecondsUntil, 3);
    }
}

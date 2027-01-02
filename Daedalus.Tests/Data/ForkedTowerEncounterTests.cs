using System.Linq;
using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Data;

/// <summary>The Forked Tower raids run inside the Horn territories and must be filed as raids, not critical encounters.</summary>
public sealed class ForkedTowerEncounterTests
{
    [Theory]
    [InlineData("The Forked Tower: Blood")]
    [InlineData("The Forked Tower: Magic")]
    [InlineData("The Forked Tower: Magic (Extreme)")]
    public void KnownRaids_AreRecognised(string name)
        => Assert.True(OccultEncounters.IsForkedTower(name));

    [Fact]
    public void UnknownFutureTier_IsStillRecognisedByFamilyName()
        => Assert.True(OccultEncounters.IsForkedTower("The Forked Tower: Something New"));

    [Theory]
    [InlineData("Scourge of the Mind")]
    [InlineData("Many Mouths to Feed")]
    [InlineData("The Dalriada")]
    [InlineData("")]
    [InlineData(null)]
    public void CriticalEncountersAndNonsense_AreNot(string? name)
        => Assert.False(OccultEncounters.IsForkedTower(name));

    // The critical-encounter roster drives the "never seen" list.
    [Fact]
    public void RaidsAreNotInEitherCriticalEncounterRoster()
    {
        foreach (var raid in OccultEncounters.ForkedTowerEvents)
        {
            Assert.DoesNotContain(raid, OccultEncounters.SouthHornCriticalEncounters);
            Assert.DoesNotContain(raid, OccultEncounters.NorthHornCriticalEncounters);
        }
    }

    // In the DynamicEvent sheet the raids are rows 48 and 64-65, either side of the rosters' 33-47 and 49-63.
    [Fact]
    public void RostersRemainFifteenEach()
    {
        Assert.Equal(15, OccultEncounters.SouthHornCriticalEncounters.Count);
        Assert.Equal(15, OccultEncounters.NorthHornCriticalEncounters.Count);
        Assert.Equal(3, OccultEncounters.ForkedTowerEvents.Count);
        Assert.Equal(3, OccultEncounters.ForkedTowerEvents.Distinct().Count());
    }
}

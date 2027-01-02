using System.Linq;
using Daedalus.Data;
using Daedalus.Rotation.Phantom;
using Daedalus.Services.Occult;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// Unlock levels from the game's MKDSupportJob sheet, whose Action[] and LevelUnlock[] arrays pair
// each phantom job's slots with their levels.
public sealed class PhantomLevelTableTests
{
    private static byte LevelOf(uint actionId) =>
        PhantomActions.All.First(a => a.ActionId == actionId).RequiredLevel;

    [Theory]
    [InlineData(49097u, 1)]  // Drain Touch
    [InlineData(49098u, 2)]  // Deep Freeze, ice
    [InlineData(49099u, 3)]  // Hell Wind, wind
    [InlineData(49100u, 4)]  // Chaos Drive, lightning
    [InlineData(49101u, 5)]  // Doomsday
    public void Necromancer_MatchesTheGameTable(uint actionId, byte expected)
        => Assert.Equal(expected, LevelOf(actionId));

    // 41644 is Oracle's Invulnerability.
    [Fact]
    public void OracleInvulnerability_IsLevelFive()
        => Assert.Equal(5, LevelOf(41644));

    [Theory]
    [InlineData(49092u, 1)]  // Occult Fire II
    [InlineData(49093u, 2)]  // Occult Cure II
    [InlineData(49094u, 3)]  // Occult Libra
    [InlineData(49095u, 4)]  // Occult Blizzard II
    [InlineData(49096u, 5)]  // Occult Thunder II
    public void RedMage_MatchesTheGameTable(uint actionId, byte expected)
        => Assert.Equal(expected, LevelOf(actionId));

    // These jobs have a trait at Lv5, so their fifth action is Lv6 in the game table.
    [Theory]
    [InlineData(49066u, 6)]  // Ninja, Image
    [InlineData(41630u, 6)]  // Cannoneer, Silver Cannon
    [InlineData(41591u, 6)]  // Knight, Pledge
    [InlineData(41602u, 6)]  // Ranger, Occult Unicorn
    public void FifthSlotAtSix_IsCorrectNotASlip(uint actionId, byte expected)
        => Assert.Equal(expected, LevelOf(actionId));

    // A shared-recast trio offers all three, best match first, so one refusal never means no damage.
    [Fact]
    public void NecromancerNukeOrder_LeadsWithTheMatch_AndOffersTheRest()
    {
        var ice = PhantomBandRules.NecromancerNukeOrder(OccultElement.Ice);
        var wind = PhantomBandRules.NecromancerNukeOrder(OccultElement.Wind);
        var lightning = PhantomBandRules.NecromancerNukeOrder(OccultElement.Lightning);

        Assert.Equal(PhantomBandRules.DeepFreezeId, ice[0]);
        Assert.Equal(PhantomBandRules.HellWindId, wind[0]);
        Assert.Equal(PhantomBandRules.ChaosDriveId, lightning[0]);

        foreach (var order in new[] { ice, wind, lightning, PhantomBandRules.NecromancerNukeOrder(null) })
        {
            Assert.Equal(3, order.Length);
            Assert.Equal(3, order.Distinct().Count());
        }

        Assert.Equal(PhantomBandRules.DeepFreezeId, PhantomBandRules.NecromancerNukeOrder(null)[0]);
    }

    [Fact]
    public void SummonerNukeOrder_LeadsWithTheMatch_AndOffersTheRest()
    {
        var fire = PhantomBandRules.SummonerNukeOrder(OccultElement.Fire);
        var lightning = PhantomBandRules.SummonerNukeOrder(OccultElement.Lightning);
        var wind = PhantomBandRules.SummonerNukeOrder(OccultElement.Wind);

        Assert.Equal(PhantomBandRules.HellfireId, fire[0]);
        Assert.Equal(PhantomBandRules.JudgmentBoltId, lightning[0]);
        Assert.Equal(PhantomBandRules.ThunderstormId, wind[0]);

        foreach (var order in new[] { fire, lightning, wind, PhantomBandRules.SummonerNukeOrder(null) })
        {
            Assert.Equal(3, order.Length);
            Assert.Equal(3, order.Distinct().Count());
        }

        // Thunderstorm is Lv4, so a Lv3 Summoner needs Hellfire (Lv1) behind it.
        Assert.Contains(PhantomBandRules.HellfireId, wind);
    }

    [Fact]
    public void SinglePickHelpers_AgreeWithTheOrders()
    {
        foreach (OccultElement? w in new OccultElement?[]
                 { null, OccultElement.Fire, OccultElement.Ice, OccultElement.Wind, OccultElement.Lightning })
        {
            Assert.Equal(PhantomBandRules.NecromancerNukeOrder(w)[0], PhantomBandRules.SelectElementalNuke(w));
            Assert.Equal(PhantomBandRules.SummonerNukeOrder(w)[0], PhantomBandRules.SelectSummonerNuke(w));
        }
    }
}

using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.ArtemisCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

/// <summary>A death leaves a Beastmaster with no familiar until a horn is pressed again.</summary>
public class ArtemisFamiliarKeeperTests
{
    private const double Long = 3600d;
    private static readonly bool[] AllUsable = [true, true, true];

    private static int Pick(
        bool enabled = true, bool hasFamiliar = false, bool canAct = true,
        double gone = Long, double sinceTry = Long, int lastOut = 0, bool[]? usable = null)
        => ArtemisFamiliarKeeper.PickHorn(enabled, hasFamiliar, canAct, gone, sinceTry, lastOut, usable ?? AllUsable);

    [Fact]
    public void BringsBackTheBeastThatWasOut() => Assert.Equal(1, Pick(lastOut: 1));

    [Fact]
    public void NothingToDoWhileAFamiliarIsOut()
        => Assert.Equal(ArtemisFamiliarKeeper.None, Pick(hasFamiliar: true));

    [Fact]
    public void NotWhenTurnedOff() => Assert.Equal(ArtemisFamiliarKeeper.None, Pick(enabled: false));

    // The horn is a one-second cast.
    [Fact]
    public void NotWhenTheHornCannotBeCast() => Assert.Equal(ArtemisFamiliarKeeper.None, Pick(canAct: false));

    // A beast only just summoned has not appeared yet.
    [Fact]
    public void WaitsOutABriefAbsence()
    {
        Assert.Equal(ArtemisFamiliarKeeper.None, Pick(gone: 0.5));
        Assert.Equal(0, Pick(gone: ArtemisFamiliarKeeper.GoneGraceSeconds));
    }

    [Fact]
    public void DoesNotRepeatATryEveryFrame()
    {
        Assert.Equal(ArtemisFamiliarKeeper.None, Pick(sinceTry: 1.0));
        Assert.Equal(0, Pick(sinceTry: ArtemisFamiliarKeeper.RetrySeconds));
    }

    // In combat a horn's cooldown starts when its beast retreats, so after a Parting Blow the next horn goes out,
    // wrapping round from the third to the first.
    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 0)]
    public void TakesTheNextHornWhenTheLastOneIsNotReady(int lastOut, int expected)
    {
        var usable = new[] { true, true, true };
        usable[lastOut] = false;
        Assert.Equal(expected, Pick(lastOut: lastOut, usable: usable));
    }

    // After a plugin reload nothing is known about which horn was out.
    [Fact]
    public void WithNoMemoryOfTheLastHornTakesTheFirstUsable()
        => Assert.Equal(1, Pick(lastOut: ArtemisFamiliarKeeper.None, usable: [false, true, true]));

    [Fact]
    public void NoUsableHornMeansNoPress()
        => Assert.Equal(ArtemisFamiliarKeeper.None, Pick(usable: [false, false, false]));

    [Fact]
    public void TheHornsAreTheGames()
    {
        Assert.Equal(3, BSTActions.Battlehorns.Length);
        Assert.Equal((44881u, 1), (BSTActions.Battlehorns[0].ActionId, (int)BSTActions.Battlehorns[0].MinLevel));
        Assert.Equal((44892u, 10), (BSTActions.Battlehorns[1].ActionId, (int)BSTActions.Battlehorns[1].MinLevel));
        Assert.Equal((44894u, 20), (BSTActions.Battlehorns[2].ActionId, (int)BSTActions.Battlehorns[2].MinLevel));
        Assert.All(BSTActions.Battlehorns, horn =>
        {
            Assert.Equal(ActionTargetType.Self, horn.TargetType);
            Assert.Equal(1f, horn.CastTime); // a one-second cast, which is why it waits for you to stand still
        });
    }

    [Fact]
    public void OnByDefault() => Assert.True(new BeastmasterConfig().KeepFamiliarOut);

    // Every other horn on cooldown after retreats: no beast can replace the one out.
    [Fact]
    public void NoReplacementWhenOnlyTheOutBeastsHornIsReady()
    {
        Assert.True(ArtemisFamiliarKeeper.NoReplacementHorn(true, outSlot: 1, [false, true, false]));
        Assert.True(ArtemisFamiliarKeeper.NoReplacementHorn(true, outSlot: 1, [false, false, false]));
        Assert.False(ArtemisFamiliarKeeper.NoReplacementHorn(true, outSlot: 1, [false, true, true]));
        Assert.False(ArtemisFamiliarKeeper.NoReplacementHorn(true, outSlot: ArtemisFamiliarKeeper.None, [true, false, false]));
    }

    // An unread roster is no evidence.
    [Fact]
    public void AnUnreadRosterNeverHoldsTheRetreat()
        => Assert.False(ArtemisFamiliarKeeper.NoReplacementHorn(false, outSlot: 0, [false, false, false]));

    [Fact]
    public void OnABoardTheLastHornIsForgottenBetweenFights()
        => Assert.Equal(ArtemisFamiliarKeeper.None, ArtemisFamiliarKeeper.LastOutBetweenFights(2, onBoard: true, inCombat: false));

    [Fact]
    public void OnABoardTheLastHornIsKeptInAFight()
        => Assert.Equal(2, ArtemisFamiliarKeeper.LastOutBetweenFights(2, onBoard: true, inCombat: true));

    [Fact]
    public void OffABoardTheLastHornIsKept()
        => Assert.Equal(2, ArtemisFamiliarKeeper.LastOutBetweenFights(2, onBoard: false, inCombat: false));

    [Fact]
    public void ABoardFightAfterAThreeHornFightOpensOnTheFirstHorn()
    {
        // The last fight ended with the Wespe out of the Third horn, then the setter put Damselfly there. The boss pull
        // counts as combat before the game does, so only the between-fights reset keeps it off the Third horn.
        var lastOut = ArtemisFamiliarKeeper.LastOutBetweenFights(2, onBoard: true, inCombat: false);
        Assert.Equal(0, Pick(lastOut: lastOut));
    }
}

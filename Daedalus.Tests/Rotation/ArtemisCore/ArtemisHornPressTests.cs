using Daedalus.Rotation.ArtemisCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

/// <summary>
/// When a Battlehorn may be pressed. The game refuses it while a weaponskill is queued in the last half second of the
/// GCD, or a few hundredths of a second after another press.
/// </summary>
public class ArtemisHornPressTests
{
    private static bool CanPress(float animationLock = 0f, double sinceLastAction = 5, float gcdRemaining = 1.5f)
        => ArtemisFamiliarKeeper.CanPressHornNow(animationLock, sinceLastAction, gcdRemaining);

    [Fact]
    public void AHornGoesOutInTheMiddleOfAGcd() => Assert.True(CanPress());

    [Fact]
    public void AndWithNoGcdRunningAtAll() => Assert.True(CanPress(gcdRemaining: 0f, sinceLastAction: 60));

    // GCD 0.02-0.46 s left with the next weaponskill already queued.
    [Theory]
    [InlineData(0.46f)]
    [InlineData(0.18f)]
    [InlineData(0.02f)]
    public void NotWhileTheNextWeaponskillIsQueued(float gcdRemaining) => Assert.False(CanPress(gcdRemaining: gcdRemaining));

    // A weaponskill went out a moment ago and has not landed yet.
    [Theory]
    [InlineData(0.03)]
    [InlineData(0.45)]
    [InlineData(0.69)]
    public void NotRightAfterAnotherPress(double sinceLastAction)
        => Assert.False(CanPress(sinceLastAction: sinceLastAction, gcdRemaining: 0f));

    [Fact]
    public void NotWhileAnimationLocked() => Assert.False(CanPress(animationLock: 0.4f));

    // One refusal is a collision: retry after the usual gap. Two in a row: back off.
    [Fact]
    public void OneRefusalDoesNotCostFifteenSeconds()
    {
        Assert.Equal(ArtemisFamiliarKeeper.RetrySeconds, ArtemisFamiliarKeeper.RefusedBackoffSeconds(1));
        Assert.Equal(ArtemisFamiliarKeeper.RefusedRetrySeconds, ArtemisFamiliarKeeper.RefusedBackoffSeconds(2));
        Assert.Equal(ArtemisFamiliarKeeper.RefusedRetrySeconds, ArtemisFamiliarKeeper.RefusedBackoffSeconds(5));
    }

    private static string? Wait(
        bool dead = false, bool moving = false, bool mounted = false, bool casting = false, bool bestiary = false,
        bool pressable = true, bool anyReady = true)
        => ArtemisFamiliarKeeper.HornWait(dead, moving, mounted, casting, bestiary, pressable, anyReady);

    [Fact]
    public void NothingHoldsAHornThatCanGo() => Assert.Null(Wait());

    // The log names only the first reason that applies.
    [Fact]
    public void TheLogNamesTheFirstReason()
    {
        Assert.Equal("no horn is ready", Wait(moving: true, anyReady: false));
        Assert.Equal("you are moving (the horn is a cast)", Wait(moving: true, pressable: false));
        Assert.Equal("another press is still going out", Wait(pressable: false));
        Assert.Equal("you are down", Wait(dead: true, anyReady: false));
    }

    private static bool Holds(bool onBoard = true, bool degreeOrLegendary = true, bool keep = true, bool settled = false, double held = 2)
        => ArtemisFamiliarKeeper.HoldsThePull(onBoard, degreeOrLegendary, keep, settled, held);

    // The boss pull waits for the first beast and the pre-fight Borrow, which both need the player standing still.
    [Fact]
    public void ADegreePullWaitsForTheBeastAndTheBorrow() => Assert.True(Holds());

    [Fact]
    public void ItOpensTheMomentTheyAreReady() => Assert.False(Holds(settled: true));

    [Fact]
    public void AndAfterFifteenSecondsWhateverHasHappened()
    {
        Assert.True(Holds(held: ArtemisFamiliarKeeper.PullHoldSeconds - 0.1));
        Assert.False(Holds(held: ArtemisFamiliarKeeper.PullHoldSeconds));
    }

    // A levelling loop is hundreds of fights, so it does not wait.
    [Fact]
    public void OnlyOnADegreeOrLegendaryBoardWithTheKeeperOn()
    {
        Assert.False(Holds(degreeOrLegendary: false));
        Assert.False(Holds(onBoard: false));
        Assert.False(Holds(keep: false));
    }
}

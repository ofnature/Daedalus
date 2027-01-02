using System;
using Daedalus.Services.Consumables;
using Xunit;

namespace Daedalus.Tests.Services;

/// <summary>
/// A Phoenix Down attempt is followed by its cast bar: the use-item call can report a refusal for a
/// cast that starts.
/// </summary>
public sealed class PhoenixDownCastTrackerTests
{
    private DateTime _now = new(2026, 9, 25, 17, 53, 56, DateTimeKind.Utc);
    private readonly PhoenixDownCastTracker _tracker;

    public PhoenixDownCastTrackerTests() => _tracker = new PhoenixDownCastTracker(() => _now);

    private void Advance(double s) => _now = _now.AddSeconds(s);

    [Fact]
    public void TheCastBarAppearing_IsTheStart()
    {
        _tracker.BeginAttempt("Xray Delta");
        Advance(0.005);

        Assert.Equal(PhoenixDownAttemptOutcome.Started, _tracker.Observe(true, 0.005f, 8f));
        Assert.Equal("Xray Delta", _tracker.TargetName);
    }

    [Fact]
    public void StartedIsReportedOnce()
    {
        _tracker.BeginAttempt("Xray Delta");
        _tracker.Observe(true, 0.1f, 8f);

        for (var t = 0.2f; t < 7f; t += 0.5f)
            Assert.Equal(PhoenixDownAttemptOutcome.None, _tracker.Observe(true, t, 8f));
    }

    // Only a cast that runs to the end uses the item and starts the recast.
    [Fact]
    public void ACastThatRunsToTheEnd_Completed()
    {
        _tracker.BeginAttempt("Xray Delta");
        _tracker.Observe(true, 0.1f, 8f);
        _tracker.Observe(true, 7.98f, 8f);

        Assert.Equal(PhoenixDownAttemptOutcome.Completed, _tracker.Observe(false, 0f, 0f));
        Assert.False(_tracker.InFlight);
    }

    // A cast cancelled a second from the end spends nothing.
    [Fact]
    public void ACastThatStopsEarly_WasCancelled()
    {
        _tracker.BeginAttempt("Xray Delta");
        _tracker.Observe(true, 0.1f, 8f);
        _tracker.Observe(true, 6.5f, 8f);

        Assert.Equal(PhoenixDownAttemptOutcome.Cancelled, _tracker.Observe(false, 0f, 0f));
    }

    [Fact]
    public void NoCastBarWithinTheWindow_WasRefused()
    {
        _tracker.BeginAttempt("Xray Delta");
        Advance(PhoenixDownCastTracker.ConfirmWindowSeconds - 0.1);
        Assert.Equal(PhoenixDownAttemptOutcome.None, _tracker.Observe(false, 0f, 0f));

        Advance(0.2);
        Assert.Equal(PhoenixDownAttemptOutcome.Refused, _tracker.Observe(false, 0f, 0f));
        Assert.False(_tracker.InFlight);
    }

    [Fact]
    public void WithNoAttemptThereIsNothingToReport()
        => Assert.Equal(PhoenixDownAttemptOutcome.None, _tracker.Observe(true, 3f, 8f));
}

/// <summary>
/// Who goes first when several toons decide in the same second: all of them see the last healer fall
/// on the same tick.
/// </summary>
public sealed class PhoenixDownStaggerTests
{
    private static readonly uint[] Party = [3001, 1002, 2003];   // living non-tanks, any order

    [Theory]
    [InlineData(1002u, 0)]
    [InlineData(2003u, 1)]
    [InlineData(3001u, 2)]
    public void TheOrderIsByEntityId_SoEveryToonAgrees(uint self, int expectedRank)
        => Assert.Equal(expectedRank, PhoenixDownStagger.RankOf(self, selfIsTank: false, Party));

    // A designated off-tank is in no one else's list, so it goes after all of them. Its id is the
    // smallest so that sorting alone cannot put it last.
    [Fact]
    public void ATankThatMayCast_GoesLast()
        => Assert.Equal(Party.Length, PhoenixDownStagger.RankOf(1, selfIsTank: true, Party));

    [Theory]
    [InlineData(0, 0.0, true)]    // first in line goes at once
    [InlineData(1, 0.0, false)]
    [InlineData(1, PhoenixDownStagger.StaggerSeconds - 0.1, false)]
    [InlineData(1, PhoenixDownStagger.StaggerSeconds, true)]
    [InlineData(2, PhoenixDownStagger.StaggerSeconds * 2, true)]
    public void EachTurnWaitsForTheOnesBefore(int rank, double sinceDown, bool mayFire)
        => Assert.Equal(mayFire, PhoenixDownStagger.MayFire(rank, sinceDown));

    // A same-machine claim arrives in milliseconds.
    [Fact]
    public void TheSpacingIsWorthASecondAtLeast()
        => Assert.InRange(PhoenixDownStagger.StaggerSeconds, 1.0, 3.0);

    // The nearest non-tank walks first.
    [Theory]
    [InlineData(5f, 0)]
    [InlineData(15f, 1)]
    [InlineData(30f, 2)]
    public void TheWalkGoesToTheNearestFirst(float selfDistance, int expectedRank)
        => Assert.Equal(expectedRank, PhoenixDownStagger.ApproachRankOf(selfDistance, selfIsTank: false, [10f, 20f]));

    [Fact]
    public void ATankWalksAfterEveryNonTank()
        => Assert.Equal(2, PhoenixDownStagger.ApproachRankOf(1f, selfIsTank: true, [10f, 20f]));

    // A walk takes seconds, so the next in line waits until the nearest could have arrived and claimed.
    [Theory]
    [InlineData(0, 0.0, true)]
    [InlineData(1, PhoenixDownStagger.StaggerSeconds, false)]
    [InlineData(1, PhoenixDownStagger.ApproachStaggerSeconds - 0.1, false)]
    [InlineData(1, PhoenixDownStagger.ApproachStaggerSeconds, true)]
    public void EachWalkWaitsForTheOneBefore(int rank, double sinceDown, bool mayWalk)
        => Assert.Equal(mayWalk, PhoenixDownStagger.MayApproach(rank, sinceDown));
}

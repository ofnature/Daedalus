using System;
using Daedalus.Rotation.NikeCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.NikeCore.Helpers;

// Out-of-melee priority: Gyoten, else let an arriving melee hit land, else Enpi.
public sealed class NikeOutOfMeleePolicyTests
{
    private const float Gcd = 2.5f;

    private static NikeOutOfMeleeAction Decide(
        bool inMelee = false, bool gyoten = false, bool closing = false,
        float secondsToMelee = 10f, float held = 0f, bool enpi = true)
        => NikeOutOfMeleePolicy.Decide(new NikeOutOfMeleeSituation(
            InMelee: inMelee, GyotenUsable: gyoten, Closing: closing,
            SecondsToMelee: secondsToMelee, GcdSeconds: Gcd,
            SecondsAlreadyHeld: held, EnpiUsable: enpi));

    [Fact]
    public void StuckOutOfRange_ThrowsEnpi()
        => Assert.Equal(NikeOutOfMeleeAction.Enpi, Decide());

    [Fact]
    public void InMelee_IsJustTheCombo()
        => Assert.Equal(NikeOutOfMeleeAction.Melee, Decide(inMelee: true, gyoten: true, closing: true));

    // Gyoten is an oGCD, so closing with it costs no GCD.
    [Fact]
    public void GyotenAvailable_DashesIn()
        => Assert.Equal(NikeOutOfMeleeAction.Gyoten, Decide(gyoten: true));

    [Fact]
    public void GyotenWinsEvenWhileAlreadyClosing()
        => Assert.Equal(NikeOutOfMeleeAction.Gyoten, Decide(gyoten: true, closing: true, secondsToMelee: 1f));

    [Theory]
    [InlineData(0.1f)]
    [InlineData(1.5f)]
    [InlineData(Gcd)]
    public void ClosingAndArrivingWithinAGcd_HoldsForTheMeleeHit(float secondsToMelee)
        => Assert.Equal(NikeOutOfMeleeAction.HoldForApproach, Decide(closing: true, secondsToMelee: secondsToMelee));

    [Fact]
    public void ClosingButTooFar_StillThrowsEnpi()
        => Assert.Equal(NikeOutOfMeleeAction.Enpi, Decide(closing: true, secondsToMelee: Gcd + 0.1f));

    // The hold is capped at one GCD per approach, so a bad estimate costs at most one GCD.
    [Theory]
    [InlineData(Gcd - 0.01f, NikeOutOfMeleeAction.HoldForApproach)]
    [InlineData(Gcd, NikeOutOfMeleeAction.Enpi)]
    [InlineData(10f, NikeOutOfMeleeAction.Enpi)]
    public void TheHoldNeverOutlastsOneGcd(float alreadyHeld, NikeOutOfMeleeAction expected)
        => Assert.Equal(expected, Decide(closing: true, secondsToMelee: 0.5f, held: alreadyHeld));

    [Fact]
    public void NotClosing_ThrowsEnpiEvenWhenNear()
        => Assert.Equal(NikeOutOfMeleeAction.Enpi, Decide(closing: false, secondsToMelee: 0.1f));

    // Without Enpi the combo is pushed; the scheduler holds it out of range.
    [Fact]
    public void NoEnpi_FallsBackToTheCombo()
        => Assert.Equal(NikeOutOfMeleeAction.Melee, Decide(enpi: false));
}

// Closing is measured from the distance itself, since a movement flag says nothing about direction.
public sealed class NikeApproachTrackerTests
{
    private DateTime _now = new(2026, 9, 24, 12, 0, 0, DateTimeKind.Utc);
    private readonly NikeApproachTracker _tracker;

    public NikeApproachTrackerTests() => _tracker = new NikeApproachTracker(() => _now);

    private void Advance(double s) => _now = _now.AddSeconds(s);

    [Fact]
    public void WalkingIn_ReadsAsClosingAtThatSpeed()
    {
        _tracker.Sample(1, distance: 15f);
        Advance(0.5);
        _tracker.Sample(1, distance: 12.5f);   // 2.5y in 0.5s

        Assert.Equal(5f, _tracker.ClosingSpeed, precision: 3);
        Assert.False(_tracker.DistanceIncreasing);
    }

    [Fact]
    public void BeingMovedAway_ReadsAsDistanceIncreasing()
    {
        _tracker.Sample(1, distance: 10f);
        Advance(0.5);
        _tracker.Sample(1, distance: 12.5f);

        Assert.True(_tracker.ClosingSpeed < 0f);
        Assert.True(_tracker.DistanceIncreasing);
    }

    [Fact]
    public void SamplesInsideTheWindowAreIgnored()
    {
        _tracker.Sample(1, distance: 10f);
        Advance(NikeApproachTracker.SampleSeconds / 3);
        _tracker.Sample(1, distance: 9f);

        Assert.Equal(0f, _tracker.ClosingSpeed);
    }

    [Fact]
    public void SwitchingTarget_ResetsEverything()
    {
        _tracker.Sample(1, distance: 15f);
        Advance(0.5);
        _tracker.Sample(1, distance: 12.5f);
        _tracker.NoteHolding(true);
        Advance(1);

        _tracker.Sample(2, distance: 12.5f);

        Assert.Equal(0f, _tracker.ClosingSpeed);
        Assert.Equal(0f, _tracker.SecondsHeld);
    }

    [Fact]
    public void HoldTimeAccumulatesAcrossFramesAndClearsWhenReleased()
    {
        _tracker.NoteHolding(true);
        Advance(0.8);
        _tracker.NoteHolding(true);
        Assert.Equal(0.8f, _tracker.SecondsHeld, precision: 3);

        _tracker.NoteHolding(false);
        Assert.Equal(0f, _tracker.SecondsHeld);
    }
}

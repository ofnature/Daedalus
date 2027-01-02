using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Helpers;
using Daedalus.Services.Beastmaster;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

public class ArtemisGaugeTests
{
    private static ArtemisGauge Gauge(
        int tp = 0, int petTp = 0, InstinctAffinity lit = InstinctAffinity.None, int chain = 0,
        int mastered = 0, int natural = 0)
        => new(tp, petTp, 0, 0, 0, lit, chain, 0, 0, natural, mastered);

    // At 50, three diamonds is exactly 250 TP, the amount that upgrades the axes.
    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    public void Rally_AtFiftyWaitsForAllThreeDiamonds(int mastered, bool expected)
        => Assert.Equal(expected, ArtemisCooldownRules.ShouldRallyFromGauge(true, true, tp: 0, mastered, level: 50, hasFamiliar: true, halfLit: true));

    // The tutorial's order: three diamonds, an intentional combo (lights half the Compass), Rally, the other half
    // within 7 s. Rallied with nothing lit, the 250-TP axe would be spent lighting the half.
    [Fact]
    public void Rally_AtFiftyWaitsForTheHalfTheIntentionalComboLights()
    {
        Assert.False(ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, 3, 50, hasFamiliar: true, halfLit: false));
        Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, 3, 50, hasFamiliar: true, halfLit: true));
    }

    [Fact]
    public void Rally_BelowFiftyIgnoresTheHalf()
        => Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, 2, 40, hasFamiliar: true, halfLit: false));

    [Fact]
    public void Window_OpensWithAHalfAndThreeDiamondsAndRallyReady()
        => Assert.True(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 0, lit: InstinctAffinity.Moonstalker, mastered: 3), rallyReady: true));

    [Fact]
    public void Window_StaysOpenWith250TpAfterRally()
        => Assert.True(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 250, lit: InstinctAffinity.Sunstrider), rallyReady: false));

    [Fact]
    public void Window_NotWithoutTheDiamondsOrTheTp()
        => Assert.False(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 0, lit: InstinctAffinity.Moonstalker, mastered: 2), rallyReady: true));

    [Fact]
    public void Window_NotWhenRallyCannotFire()
        => Assert.False(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 0, lit: InstinctAffinity.Moonstalker, mastered: 3), rallyReady: false));

    [Fact]
    public void Window_NeedsAHalfAndLevel50()
    {
        Assert.False(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 250, lit: InstinctAffinity.Rampant), rallyReady: true));
        Assert.False(ArtemisCooldownRules.InfinitiveWindowOpen(49, Gauge(tp: 250, lit: InstinctAffinity.Moonstalker), rallyReady: true));
    }

    // Below 50 there is no upgrade, so two diamonds (a full-strength axe) is enough.
    [Theory]
    [InlineData(1, false)]
    [InlineData(2, true)]
    public void Rally_BelowFiftyTakesTwo(int mastered, bool expected)
        => Assert.Equal(expected, ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, mastered, level: 40, hasFamiliar: true));

    // An axe spends the whole bar, so the refill comes after it.
    [Theory]
    [InlineData(99, true)]
    [InlineData(100, false)]
    [InlineData(250, false)]
    public void Rally_OnlyWhenNoAxeCanBeAfforded(int tp, bool expected)
        => Assert.Equal(expected, ArtemisCooldownRules.ShouldRallyFromGauge(true, true, tp, 3, 50, true, halfLit: true));

    [Fact]
    public void Rally_WithNoFamiliarDoesNotWaitForDiamonds()
        => Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, masteredInstinct: 0, 50, hasFamiliar: false));

    // The beast left on two diamonds; the next beast is coming.
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Rally_WithDiamondsBankedWaitsForTheNextFamiliar(int mastered)
        => Assert.False(ArtemisCooldownRules.ShouldRallyFromGauge(
            true, true, 0, mastered, 50, hasFamiliar: false, secondsWithoutFamiliar: 3));

    [Fact]
    public void Rally_WithDiamondsBankedGivesUpWhenNoFamiliarComes()
        => Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(
            true, true, 0, 2, 50, hasFamiliar: false,
            secondsWithoutFamiliar: ArtemisCooldownRules.RallyHoldForFamiliarSeconds));

    [Fact]
    public void Rally_WithNothingBankedDoesNotWaitForAFamiliar()
        => Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(
            true, true, 0, 0, 50, hasFamiliar: false, secondsWithoutFamiliar: 1));

    [Fact]
    public void Rally_HoldAppliesBelowFifty()
        => Assert.False(ArtemisCooldownRules.ShouldRallyFromGauge(
            true, true, 0, 2, 40, hasFamiliar: false, secondsWithoutFamiliar: 5));

    [Fact]
    public void Rally_FamiliarBackWithThreeAndAHalfLitGoes()
        => Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(
            true, true, 0, 3, 50, hasFamiliar: true, halfLit: true, secondsWithoutFamiliar: 0));

    [Fact]
    public void Rally_NotWhenOffOrOnCooldown()
    {
        Assert.False(ArtemisCooldownRules.ShouldRallyFromGauge(enabled: false, true, 0, 3, 50, true));
        Assert.False(ArtemisCooldownRules.ShouldRallyFromGauge(true, ready: false, 0, 3, 50, true));
    }

    [Theory]
    [InlineData(40, true, true)]
    [InlineData(100, true, false)] // the familiar can already afford a Trick
    [InlineData(40, false, false)] // nobody to cheer on
    public void RallyingCheer_WhenTheFamiliarCannotAffordATrick(int petTp, bool hasFamiliar, bool expected)
        => Assert.Equal(expected, ArtemisCooldownRules.ShouldRallyingCheerFromGauge(true, true, hasFamiliar, petTp));

    // Sun half lit: finish with Calamity through Gale Axe, the Moonstalker skill that does not rush.
    [Fact]
    public void Finisher_SunLitTakesTheMoonSkillThatDoesNotDash()
    {
        var axe = ArtemisCooldownRules.FinisherAxe(50, Gauge(tp: 250, lit: InstinctAffinity.Sunstrider));
        Assert.Equal(InstinctAffinity.Volant, axe);
        Assert.Same(BSTActions.GaleAxe, BSTActions.InstinctualFor(axe));
    }

    // Moon half lit: finish with Risen Fall through Spinning Axe.
    [Fact]
    public void Finisher_MoonLitTakesTheSunSkillThatDoesNotDash()
    {
        var axe = ArtemisCooldownRules.FinisherAxe(50, Gauge(tp: 250, lit: InstinctAffinity.Moonstalker));
        Assert.Equal(InstinctAffinity.Eldritch, axe);
        Assert.Same(BSTActions.SpinningAxe, BSTActions.InstinctualFor(axe));
    }

    // The upgraded skills cost a flat 250.
    [Fact]
    public void Finisher_NeedsTheFullBar()
        => Assert.Equal(InstinctAffinity.None,
            ArtemisCooldownRules.FinisherAxe(50, Gauge(tp: 249, lit: InstinctAffinity.Sunstrider)));

    [Fact]
    public void Finisher_NeedsLevelFifty()
        => Assert.Equal(InstinctAffinity.None,
            ArtemisCooldownRules.FinisherAxe(49, Gauge(tp: 250, lit: InstinctAffinity.Sunstrider)));

    [Theory]
    [InlineData(InstinctAffinity.None)]
    [InlineData(InstinctAffinity.Durant)]
    public void Finisher_NeedsAHalfLit(InstinctAffinity lit)
        => Assert.Equal(InstinctAffinity.None, ArtemisCooldownRules.FinisherAxe(50, Gauge(tp: 250, lit: lit)));

    [Fact]
    public void TheUpgradedSkillsCarryTheHalvesTheGameSays()
    {
        Assert.Equal(InstinctAffinity.Sunstrider, BSTActions.AffinityOf(44930));  // Brutal Rage
        Assert.Equal(InstinctAffinity.Moonstalker, BSTActions.AffinityOf(44931)); // Hawkish Talons
        Assert.Equal(InstinctAffinity.Sunstrider, BSTActions.AffinityOf(44932));  // Risen Fall
        Assert.Equal(InstinctAffinity.Moonstalker, BSTActions.AffinityOf(44933)); // Calamity
    }

    // The answer to the familiar's Trick is the clockwise neighbour of what is lit.
    [Theory]
    [InlineData(InstinctAffinity.Volant, InstinctAffinity.Rampant)]
    [InlineData(InstinctAffinity.Rampant, InstinctAffinity.Durant)]
    [InlineData(InstinctAffinity.Durant, InstinctAffinity.Eldritch)]
    [InlineData(InstinctAffinity.Eldritch, InstinctAffinity.Volant)]
    public void Answer_IsClockwiseOfTheLitHeart(InstinctAffinity lit, InstinctAffinity expected)
        => Assert.Equal(expected, ArtemisCooldownRules.AnswerFromGauge(Gauge(lit: lit)));

    [Theory]
    [InlineData(InstinctAffinity.None)]
    [InlineData(InstinctAffinity.Sunstrider)]
    public void Answer_NoneWithoutAHeart(InstinctAffinity lit)
        => Assert.Equal(InstinctAffinity.None, ArtemisCooldownRules.AnswerFromGauge(Gauge(lit: lit)));

    // The familiar's skill landing shows as the chain growing or the lit Heart changing.
    [Fact]
    public void TheFamiliarsTrickIsSeenLanding()
    {
        var atTrick = Gauge(lit: InstinctAffinity.Rampant, chain: 2);
        Assert.False(ArtemisCooldownRules.GaugeMovedSinceTrick(atTrick, atTrick));
        Assert.True(ArtemisCooldownRules.GaugeMovedSinceTrick(atTrick, Gauge(lit: InstinctAffinity.Rampant, chain: 3)));
        Assert.True(ArtemisCooldownRules.GaugeMovedSinceTrick(atTrick, Gauge(lit: InstinctAffinity.Durant, chain: 2)));
    }

    // Our own combo steps add TP every GCD, so TP moving is no sign of the Compass moving.
    [Fact]
    public void TpAloneIsNotTheTrickLanding()
        => Assert.False(ArtemisCooldownRules.GaugeMovedSinceTrick(Gauge(tp: 40, chain: 1), Gauge(tp: 68, chain: 1)));

    [Theory]
    [InlineData((byte)0, InstinctAffinity.None)]
    [InlineData((byte)1, InstinctAffinity.Volant)]
    [InlineData((byte)4, InstinctAffinity.Eldritch)]
    [InlineData((byte)5, InstinctAffinity.Sunstrider)]
    [InlineData((byte)6, InstinctAffinity.Moonstalker)]
    [InlineData((byte)7, InstinctAffinity.None)]   // a value neither side knows is not an affinity
    [InlineData((byte)255, InstinctAffinity.None)]
    public void TheGamesAffinityNumbersMapStraightAcross(byte raw, InstinctAffinity expected)
        => Assert.Equal(expected, BeastmasterGaugeReader.ToAffinity(raw));

    [Fact]
    public void HeartsAndHalvesAreToldApart()
    {
        Assert.True(Gauge(lit: InstinctAffinity.Durant).HasHeart);
        Assert.False(Gauge(lit: InstinctAffinity.Durant).HasHalf);
        Assert.True(Gauge(lit: InstinctAffinity.Moonstalker).HasHalf);
        Assert.False(Gauge(lit: InstinctAffinity.Moonstalker).HasHeart);
        Assert.False(Gauge().HasHeart);
    }

    [Fact]
    public void Rally_TheDiamondCountStepsUpAtFifty()
    {
        Assert.Equal(ArtemisCooldownRules.RallyMinMastered, ArtemisCooldownRules.RallyMinMasteredFor(49));
        Assert.Equal(ArtemisCooldownRules.MaxMastered, ArtemisCooldownRules.RallyMinMasteredFor(50));
        Assert.Equal(ArtemisCooldownRules.MaxMastered, ArtemisCooldownRules.RallyMinMasteredFor(100));
    }

    [Fact]
    public void Rally_FortyNineAndFiftyDisagreeOnTheSameGauge()
    {
        Assert.True(ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, 2, 49, hasFamiliar: true, halfLit: false));
        Assert.False(ArtemisCooldownRules.ShouldRallyFromGauge(true, true, 0, 2, 50, hasFamiliar: true, halfLit: false));
    }

    [Fact]
    public void Window_OneTpShortWithoutRallyIsShut()
        => Assert.False(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 249, lit: InstinctAffinity.Sunstrider, mastered: 3), rallyReady: false));

    [Fact]
    public void Window_NotOnAHeart()
        => Assert.False(ArtemisCooldownRules.InfinitiveWindowOpen(50, Gauge(tp: 0, lit: InstinctAffinity.Volant, mastered: 3), rallyReady: true));

    [Theory]
    [InlineData(InstinctAffinity.Volant)]
    [InlineData(InstinctAffinity.Rampant)]
    [InlineData(InstinctAffinity.Eldritch)]
    public void Finisher_NoneOnAnyHeart(InstinctAffinity lit)
        => Assert.Equal(InstinctAffinity.None, ArtemisCooldownRules.FinisherAxe(50, Gauge(tp: 250, lit: lit)));
}

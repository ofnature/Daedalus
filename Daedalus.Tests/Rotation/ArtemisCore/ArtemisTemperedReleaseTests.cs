using System.Linq;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.ArtemisCore.Abilities;
using Daedalus.Rotation.ArtemisCore.Modules;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

/// <summary>Tempered Release orders the familiar's signature move.</summary>
public class ArtemisTemperedReleaseTests
{
    private const int Behemoth = 50;

    // Seconds since the last try: none recent.
    private const double Long = 3600d;

    [Fact]
    public void FiresWhenTheGameSaysItIsReady()
        => Assert.True(DamageModule.ShouldTemperedRelease(
            enabled: true, ready: true, Behemoth, partingBlowEnabled: false, selfHpPct: 1f, Long));

    // Ready covers level, combat and One with Nature (the once-per-summon token).
    [Fact]
    public void NotWhenTheGameSaysItIsNot()
        => Assert.False(DamageModule.ShouldTemperedRelease(true, ready: false, Behemoth, false, 1f, Long));

    [Fact]
    public void NotWhenTurnedOff()
        => Assert.False(DamageModule.ShouldTemperedRelease(enabled: false, true, Behemoth, false, 1f, Long));

    // Final Sting sends the familiar away like Parting Blow, so it shares that setting.
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void WespeFollowsThePartingBlowSetting(bool partingBlowEnabled, bool expected)
        => Assert.Equal(expected, DamageModule.ShouldTemperedRelease(
            true, true, DamageModule.WespeBestiaryNo, partingBlowEnabled, 1f, Long));

    [Fact]
    public void FinalStingFinishesALowTargetInTheCrucible()
    {
        Assert.True(DamageModule.ShouldTemperedRelease(true, true, DamageModule.WespeBestiaryNo, false, 1f, Long, stingFinisher: true));
        Assert.False(DamageModule.ShouldTemperedRelease(true, true, DamageModule.WespeBestiaryNo, false, 1f, Long, stingFinisher: false));
        Assert.False(DamageModule.ShouldTemperedRelease(true, ready: false, DamageModule.WespeBestiaryNo, false, 1f, Long, stingFinisher: true));
    }

    // Borrow would spend the charge the Crucible keeps for the sting.
    [Fact]
    public void AWespeOnABoardKeepsItsChargeForTheSting()
    {
        Assert.True(DamageModule.SavesFinalSting(onBoard: true, DamageModule.WespeBestiaryNo));
        Assert.False(DamageModule.SavesFinalSting(onBoard: false, DamageModule.WespeBestiaryNo));
        Assert.False(DamageModule.SavesFinalSting(onBoard: true, DamageModule.SabotenderBestiaryNo));
        Assert.False(DamageModule.SavesFinalSting(onBoard: true, bestiaryNo: null));
    }

    [Fact]
    public void TheFinisherFlagLeavesOtherBeastsAlone()
        => Assert.False(DamageModule.ShouldTemperedRelease(
            true, true, DamageModule.SabotenderBestiaryNo, false, 0.3f, Long, stingFinisher: true));

    // Hypodermic Hustle puts a DoT on the beastmaster.
    [Theory]
    [InlineData(0.90f, true)]
    [InlineData(0.50f, true)]
    [InlineData(0.30f, false)]
    public void SabotenderWaitsForHealthyHp(float selfHp, bool expected)
        => Assert.Equal(expected, DamageModule.ShouldTemperedRelease(
            true, true, DamageModule.SabotenderBestiaryNo, false, selfHp, Long));

    [Fact]
    public void OtherBeastsIgnoreOwnHp()
        => Assert.True(DamageModule.ShouldTemperedRelease(true, true, Behemoth, false, selfHpPct: 0.10f, Long));

    [Fact]
    public void AnUnidentifiedFamiliarStillGetsTheOrder()
        => Assert.True(DamageModule.ShouldTemperedRelease(true, true, bestiaryNo: null, false, 1f, Long));

    [Fact]
    public void TheTwoExceptionsAreTheBeastsTheyClaimToBe()
    {
        Assert.Equal("Wespe", BstFamiliars.All.Single(b => b.BestiaryNo == DamageModule.WespeBestiaryNo).Name);
        Assert.Equal("Sabotender",
            BstFamiliars.All.Single(b => b.BestiaryNo == DamageModule.SabotenderBestiaryNo).Name);
    }

    // The game can report ready and still refuse the press; a refusal buys a pause before the next try.
    [Theory]
    [InlineData(0.03, false)]
    [InlineData(1.0, false)]
    [InlineData(2.0, true)]
    public void ARefusedPressIsNotRepeatedEveryFrame(double secondsSinceLastTry, bool expected)
        => Assert.Equal(expected, DamageModule.ShouldTemperedRelease(
            true, true, Behemoth, false, 1f, secondsSinceLastTry));

    // Sent at the enemy, as the hotbar button is: at the player a Ziz's cone release is refused. The buff-type
    // releases fall back to the player on their own.
    [Fact]
    public void TheOrderGoesToTheEnemyNotToTheBeastmaster()
    {
        Assert.Equal(ActionTargetType.SingleEnemy, BSTActions.TemperedRelease.TargetType);
        Assert.Equal(30f, BSTActions.TemperedRelease.Range);
    }

    [Fact]
    public void TheActionIsTheGames()
    {
        Assert.Equal(44890u, BSTActions.TemperedRelease.ActionId);
        Assert.Equal(18, BSTActions.TemperedRelease.MinLevel);
        Assert.Same(BSTActions.TemperedRelease, ArtemisAbilities.TemperedRelease.Action);
    }

    [Fact]
    public void OnByDefault() => Assert.True(new BeastmasterConfig().EnableTemperedRelease);
}

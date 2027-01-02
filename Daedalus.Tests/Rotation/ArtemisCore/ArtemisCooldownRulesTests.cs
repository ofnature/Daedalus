using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.ArtemisCore.Abilities;
using Daedalus.Rotation.ArtemisCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

public class ArtemisCooldownRulesTests
{
    private const double Starved = ArtemisCooldownRules.StarvedSeconds;

    // The axes spend the whole bar, so the refill goes in right after one has emptied it.
    [Fact]
    public void Rally_WhenTheAxesHaveRunDryAndDiamondsAreBanked()
        => Assert.True(ArtemisCooldownRules.ShouldRally(true, true, Starved, pairing: true, masteredEstimate: 2));

    [Fact]
    public void Rally_NotWhileAnAxeCanStillBeUsed()
        => Assert.False(ArtemisCooldownRules.ShouldRally(true, true, axeStarvedSeconds: 0, true, 3));

    // Any animation lock makes an action unusable for a moment; that is not an empty bar.
    [Fact]
    public void Rally_NotOnAMomentaryRefusal()
        => Assert.False(ArtemisCooldownRules.ShouldRally(true, true, axeStarvedSeconds: 0.3, true, 3));

    // 40 TP for a two-minute button: let the combos bank something first.
    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    public void Rally_WaitsForDiamondsWhileCombosAreBeingPaired(int mastered, bool expected)
        => Assert.Equal(expected, ArtemisCooldownRules.ShouldRally(true, true, Starved, pairing: true, mastered));

    [Fact]
    public void Rally_WithoutPairingDoesNotWaitForDiamondsThatWillNeverCome()
        => Assert.True(ArtemisCooldownRules.ShouldRally(true, true, Starved, pairing: false, masteredEstimate: 0));

    [Fact]
    public void Rally_NotWhenOffOrNotReady()
    {
        Assert.False(ArtemisCooldownRules.ShouldRally(enabled: false, true, Starved, false, 3));
        Assert.False(ArtemisCooldownRules.ShouldRally(true, ready: false, Starved, false, 3));
    }

    [Theory]
    [InlineData(true, true, true, 1.0, true)]
    [InlineData(true, true, true, 0.2, false)]  // Trick still usable, or only just refused
    [InlineData(true, true, false, 1.0, false)] // no familiar to cheer on
    [InlineData(true, false, true, 1.0, false)] // on cooldown
    [InlineData(false, true, true, 1.0, false)] // turned off
    public void RallyingCheer(bool enabled, bool ready, bool hasFamiliar, double trickStarved, bool expected)
        => Assert.Equal(expected,
            ArtemisCooldownRules.ShouldRallyingCheer(enabled, ready, hasFamiliar, trickStarved));

    private static ShieldChargeUse Charge(int charges, float edge, bool dashSafe = true, bool gapClose = true)
        => ArtemisCooldownRules.DecideShieldCharge(true, gapClose, true, charges, edge, rangeYalms: 20f, dashSafe);

    // A target 5-20 y off is closed with the rush, even on the last charge.
    [Theory]
    [InlineData(1, 8f)]
    [InlineData(3, 15f)]
    [InlineData(1, 20f)]
    public void ShieldCharge_ClosesAGap(int charges, float edge)
        => Assert.Equal(ShieldChargeUse.GapClose, Charge(charges, edge));

    // Unsafe: dodge in progress, bad landing, not the target, moving away.
    [Fact]
    public void ShieldCharge_NoGapCloseWhenTheDashIsUnsafe()
        => Assert.Equal(ShieldChargeUse.None, Charge(3, 10f, dashSafe: false));

    [Fact]
    public void ShieldCharge_NotBeyondItsRange() => Assert.Equal(ShieldChargeUse.None, Charge(3, 25f));

    [Theory]
    [InlineData(3, ShieldChargeUse.Damage)]
    [InlineData(2, ShieldChargeUse.Damage)]
    [InlineData(1, ShieldChargeUse.None)]
    public void ShieldCharge_InMeleeBanksOneCharge(int charges, ShieldChargeUse expected)
        => Assert.Equal(expected, Charge(charges, 1.5f));

    // 3-5 y is a step, left to the movement code.
    [Fact]
    public void ShieldCharge_NotForAStep() => Assert.Equal(ShieldChargeUse.None, Charge(3, 4f));

    [Fact]
    public void ShieldCharge_NotWhenOffOrOutOfCharges()
    {
        Assert.Equal(ShieldChargeUse.None, ArtemisCooldownRules.DecideShieldCharge(false, true, true, 3, 1f, 20f, true));
        Assert.Equal(ShieldChargeUse.None, ArtemisCooldownRules.DecideShieldCharge(true, true, false, 3, 10f, 20f, true));
        Assert.Equal(ShieldChargeUse.None, Charge(0, 10f));
        Assert.Equal(ShieldChargeUse.None, Charge(3, 10f, gapClose: false));
    }

    [Fact]
    public void Borrow_OnceTheReleaseIsSpent()
        => Assert.True(ArtemisCooldownRules.ShouldBorrow(true, true, hasFamiliar: true, releaseOwed: false));

    // Both need One with Nature; the familiar's own move goes first.
    [Fact]
    public void Borrow_NeverAheadOfATemperedReleaseStillOwed()
        => Assert.False(ArtemisCooldownRules.ShouldBorrow(true, true, true, releaseOwed: true));

    [Fact]
    public void Borrow_NeedsAFamiliarToBorrowFrom()
        => Assert.False(ArtemisCooldownRules.ShouldBorrow(true, true, hasFamiliar: false, false));

    private static BeastModeUse Mode(uint id, float hp = 1f, float distance = 2f, bool debuff = false)
        => ArtemisCooldownRules.DecideBeastMode(true, id, hp, distance, debuff);

    [Fact]
    public void BeastMode_NothingToPressWithoutAKinship()
        => Assert.Equal(BeastModeUse.None, Mode(BSTActions.BeastMode.ActionId));

    // +5% critical hit rate is damage, so it does not wait to be hit.
    [Fact]
    public void Beastskin_OnCooldown() => Assert.Equal(BeastModeUse.Self, Mode(BSTActions.BeastskinId));

    [Theory]
    [InlineData(BSTActions.VileskinId)]
    [InlineData(BSTActions.ScaleskinId)]
    public void TheDefensiveSkinsWaitUntilWeAreHurt(uint id)
    {
        Assert.Equal(BeastModeUse.None, Mode(id, hp: 1f));
        Assert.Equal(BeastModeUse.Self, Mode(id, hp: 0.60f));
    }

    [Fact]
    public void Seedsower_NeedsEnemiesInItsSixYalms()
    {
        Assert.Equal(BeastModeUse.Self, Mode(BSTActions.SeedsowerId, distance: 5f));
        Assert.Equal(BeastModeUse.None, Mode(BSTActions.SeedsowerId, distance: 12f));
    }

    // The one Kinship action aimed at the enemy.
    [Fact]
    public void SoulCrush_GoesAtTheEnemyInMelee()
    {
        Assert.Equal(BeastModeUse.Enemy, Mode(BSTActions.SoulCrushId, distance: 2f));
        Assert.Equal(BeastModeUse.None, Mode(BSTActions.SoulCrushId, distance: 10f));
    }

    // It costs 10% HP and 100 TP.
    [Fact]
    public void ScouringAsh_OnlyWithSomethingToCleanse()
    {
        Assert.Equal(BeastModeUse.None, Mode(BSTActions.ScouringAshId, debuff: false));
        Assert.Equal(BeastModeUse.Self, Mode(BSTActions.ScouringAshId, debuff: true));
    }

    // A dash in a chosen direction, and a GCD spell that loses to the axe combo: left to the player.
    [Theory]
    [InlineData(BSTActions.CloudSkimId)]
    [InlineData(BSTActions.QuellingWaveId)]
    public void CloudSkimAndQuellingWaveAreNeverPressed(uint id)
        => Assert.Equal(BeastModeUse.None, Mode(id, hp: 0.10f, distance: 1f, debuff: true));

    [Fact]
    public void BeastMode_NotWhenTurnedOff()
        => Assert.Equal(BeastModeUse.None,
            ArtemisCooldownRules.DecideBeastMode(false, BSTActions.BeastskinId, 1f, 1f, false));

    [Fact]
    public void ShieldCharge_TheGapStartsAtExactlyFiveYalms()
        => Assert.Equal(ShieldChargeUse.GapClose, Charge(1, ArtemisCooldownRules.ShieldChargeGapYalms));

    [Fact]
    public void ShieldCharge_MeleeEndsAtThreeYalms()
    {
        Assert.Equal(ShieldChargeUse.Damage, Charge(2, ArtemisCooldownRules.MeleeYalms));
        Assert.Equal(ShieldChargeUse.None, Charge(2, ArtemisCooldownRules.MeleeYalms + 0.01f));
    }

    [Fact]
    public void ShieldCharge_GapCloseOffStillHitsInMelee()
        => Assert.Equal(ShieldChargeUse.Damage, Charge(3, 1f, gapClose: false));

    [Fact]
    public void ShieldCharge_NoGapCloseWhenItsRangeIsShorterThanTheGap()
        => Assert.Equal(ShieldChargeUse.None, ArtemisCooldownRules.DecideShieldCharge(true, true, true, 3, 6f, rangeYalms: 4f, dashSafe: true));

    [Fact]
    public void ShieldCharge_NegativeChargesAreNone()
        => Assert.Equal(ShieldChargeUse.None, Charge(-1, 1f));

    // Strictly under 80% HP.
    [Theory]
    [InlineData(BSTActions.VileskinId)]
    [InlineData(BSTActions.ScaleskinId)]
    public void TheDefensiveSkinsStartJustUnderEightyPercent(uint id)
    {
        Assert.Equal(BeastModeUse.None, Mode(id, hp: ArtemisCooldownRules.SkinHpPct));
        Assert.Equal(BeastModeUse.Self, Mode(id, hp: ArtemisCooldownRules.SkinHpPct - 0.01f));
    }

    // Seedsower reaches 6 y, Soul Crush 3 y.
    [Fact]
    public void BeastMode_RangesAreInclusive()
    {
        Assert.Equal(BeastModeUse.Self, Mode(BSTActions.SeedsowerId, distance: ArtemisCooldownRules.SeedsowerYalms));
        Assert.Equal(BeastModeUse.None, Mode(BSTActions.SeedsowerId, distance: ArtemisCooldownRules.SeedsowerYalms + 0.01f));
        Assert.Equal(BeastModeUse.Enemy, Mode(BSTActions.SoulCrushId, distance: ArtemisCooldownRules.MeleeYalms));
        Assert.Equal(BeastModeUse.None, Mode(BSTActions.SoulCrushId, distance: ArtemisCooldownRules.MeleeYalms + 0.01f));
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    public void BeastMode_AnUnknownIdPressesNothing(uint id)
        => Assert.Equal(BeastModeUse.None, Mode(id, hp: 0.1f, distance: 1f, debuff: true));

    [Fact]
    public void TheActionsAreTheGames()
    {
        Assert.Equal((44905u, 28), (BSTActions.Rally.ActionId, (int)BSTActions.Rally.MinLevel));
        Assert.Equal((44904u, 40), (BSTActions.RallyingCheer.ActionId, (int)BSTActions.RallyingCheer.MinLevel));
        Assert.Equal((44893u, 24), (BSTActions.ShieldCharge.ActionId, (int)BSTActions.ShieldCharge.MinLevel));
        Assert.Equal((44895u, 22), (BSTActions.Borrow.ActionId, (int)BSTActions.Borrow.MinLevel));
        Assert.Equal((44886u, 22), (BSTActions.BeastMode.ActionId, (int)BSTActions.BeastMode.MinLevel));
        Assert.Equal(ActionTargetType.SingleEnemy, BSTActions.ShieldCharge.TargetType);
        Assert.Equal(ActionTargetType.SingleEnemy, BSTActions.BeastModeAtEnemy.TargetType);
    }

    // The game substitutes the Kinship action for the base id.
    [Fact]
    public void BeastModeIsSentByItsBaseId()
    {
        Assert.Equal(BSTActions.BeastMode.ActionId, ArtemisAbilities.BeastMode.ReplacementBaseId);
        Assert.Equal(BSTActions.BeastMode.ActionId, ArtemisAbilities.BeastModeAtEnemy.ReplacementBaseId);
        Assert.Equal(BSTActions.BeastMode.ActionId, BSTActions.BeastModeAtEnemy.ActionId);
    }

    [Fact]
    public void AllOnByDefault()
    {
        var cfg = new BeastmasterConfig();
        Assert.True(cfg.EnableRally);
        Assert.True(cfg.EnableShieldCharge);
        Assert.True(cfg.EnableBorrow);
    }
}

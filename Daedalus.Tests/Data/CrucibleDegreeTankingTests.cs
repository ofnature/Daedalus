using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Data;

/// <summary>On a degree a beast no later battle needs does the tanking; one a later battle needs is kept out of it.</summary>
public class CrucibleDegreeTankingTests
{
    private const int Wespe = 10, IceGolem = 47, Behemoth = 50, Mandragora = 12, OpoOpo = 5, Colibri = 32, Damselfly = 44,
        Megalocrab = 9, Geshunpest = 13, Coeurl = 33;

    [Fact]
    public void TheBeastmasterTanksForABeastALaterBattleNeeds()
        => Assert.True(ArtemisCooldownRules.BeastmasterTanksOnDegree(3, beastNeededLater: true));

    [Fact]
    public void ABeastNoLaterBattleNeedsDoesTheTanking()
        => Assert.False(ArtemisCooldownRules.BeastmasterTanksOnDegree(3, beastNeededLater: false));

    [Fact]
    public void OffADegreeTheFamiliarTanksAsBefore()
        => Assert.False(ArtemisCooldownRules.BeastmasterTanksOnDegree(0, beastNeededLater: true));

    [Fact]
    public void ABeastALaterBattleNeedsDoesNotTakeTheBuster()
        => Assert.False(ArtemisCooldownRules.FamiliarTakesTheBusterOnDegree(true, true, 1f, neededLater: true, anotherHornReady: true));

    [Fact]
    public void ABeastNoLaterBattleNeedsTakesIt()
        => Assert.True(ArtemisCooldownRules.FamiliarTakesTheBusterOnDegree(true, true, 1f, neededLater: false, anotherHornReady: true));

    [Fact]
    public void ButNotTheLastBeastStanding()
        => Assert.False(ArtemisCooldownRules.FamiliarTakesTheBusterOnDegree(true, true, 1f, neededLater: false, anotherHornReady: false));

    [Fact]
    public void AndNotWithNoneOut()
        => Assert.False(ArtemisCooldownRules.FamiliarTakesTheBusterOnDegree(true, false, 0f, neededLater: false, anotherHornReady: true));

    // The Banemite is battle 4; the Geshunpest is on neither the Ogre's nor Pas de Seul's team.
    [Fact]
    public void AtTheBanemiteTheGeshunpestIsNotNeededLater()
    {
        var later = CrucibleDegreeTeams.NeededLater(3, 1, 4);
        Assert.DoesNotContain(Geshunpest, later);
        Assert.Contains(Wespe, later);       // the Ogre and Pas de Seul
        Assert.Contains(Behemoth, later);    // Pas de Seul
        Assert.Contains(Colibri, later);
    }

    [Fact]
    public void AtTheFirstBattleTheWespeIsNeededAndItsTeammatesAreNot()
    {
        var later = CrucibleDegreeTeams.NeededLater(3, 1, 1);
        Assert.Contains(Wespe, later);
        Assert.DoesNotContain(Mandragora, later);
        Assert.DoesNotContain(OpoOpo, later);
        Assert.Equal(Wespe, CrucibleDegreeTeams.For(3, 1)![0]); // first out: it stings the Bishop at once and leaves whole
    }

    // The Piscodemon is on the fork not taken, so its beasts are not needed later.
    [Fact]
    public void AtTheOgreOnlyPasDeSeulsBeastsAreNeededLater()
    {
        var later = CrucibleDegreeTeams.NeededLater(3, 1, 5);
        Assert.DoesNotContain(Damselfly, later);
        Assert.DoesNotContain(Megalocrab, later);
        Assert.Equal([Wespe, Behemoth, Colibri], later);
    }

    [Fact]
    public void ABattleBehindIsNotLater()
    {
        var later = CrucibleDegreeTeams.NeededLater(3, 1, 4);
        Assert.DoesNotContain(IceGolem, later);
        Assert.DoesNotContain(Coeurl, later);
    }

    // At the Arch Demon the Geshunpest's battle (the Banemite) is still ahead.
    [Fact]
    public void AtTheArchDemonTheGeshunpestIsStillToCome()
    {
        Assert.Contains(Geshunpest, CrucibleDegreeTeams.NeededLater(3, 1, 2));
        Assert.DoesNotContain(Geshunpest, CrucibleDegreeTeams.For(3, 2)!);
        Assert.DoesNotContain(IceGolem, CrucibleDegreeTeams.NeededLater(3, 1, 2));
    }

    [Fact]
    public void TheOtherSideOfTheForkIsNotLater()
    {
        Assert.DoesNotContain(16, CrucibleDegreeTeams.NeededLater(3, 1, 2)); // Mantis, the Piscodemon's
        Assert.DoesNotContain(IceGolem, CrucibleDegreeTeams.NeededLater(3, 1, 3)); // the Arch Demon's
    }

    [Fact]
    public void AtTheFinalBattleNothingIsNeededLater()
        => Assert.Empty(CrucibleDegreeTeams.NeededLater(3, 1, 6));

    [Fact]
    public void OffADegreeOrOnABoardWithNoTeamsNothingIsListed()
    {
        Assert.Empty(CrucibleDegreeTeams.NeededLater(0, 1, 1));
        Assert.Empty(CrucibleDegreeTeams.NeededLater(3, 2, 7));
    }

    // The Arch Demon's Dismember is a 4.2 s cast that always leaves Damage Down.
    [Fact]
    public void DismemberIsTheFamiliars() => Assert.Contains(46879u, ArtemisCooldownRules.FamiliarTakesCastIds);

    // Deadly Thrust is a tankbuster: 60-81% of a familiar's HP on Third Degree.
    [Fact]
    public void DeadlyThrustIsNot() => Assert.DoesNotContain(46906u, ArtemisCooldownRules.FamiliarTakesCastIds);

    [Fact]
    public void TheFamiliarIsSnarledIntoADebuffCast()
        => Assert.True(ArtemisCooldownRules.ShouldSnarlForDebuffCast(true, true, true, 0.8f, 0.35f, casterOnFamiliar: false));

    [Fact]
    public void NotAFallingOneAndNotOneAlreadyHoldingTheCaster()
    {
        Assert.False(ArtemisCooldownRules.ShouldSnarlForDebuffCast(true, true, true, 0.3f, 0.35f, casterOnFamiliar: false));
        Assert.False(ArtemisCooldownRules.ShouldSnarlForDebuffCast(true, true, true, 0.8f, 0.35f, casterOnFamiliar: true));
    }

    [Fact]
    public void WithTwoOnTheBeastmasterTheFamiliarTakesOne()
        => Assert.True(ArtemisCooldownRules.ShouldSnarlToHoldOne(true, true, true, 0.9f, 0.35f, familiarHoldsOne: false, anotherOnBeastmaster: true));

    [Fact]
    public void OneIsEnoughForIt()
        => Assert.False(ArtemisCooldownRules.ShouldSnarlToHoldOne(true, true, true, 0.9f, 0.35f, familiarHoldsOne: true, anotherOnBeastmaster: true));

    [Fact]
    public void WithOneEnemyTheBeastmasterHoldsIt()
        => Assert.False(ArtemisCooldownRules.ShouldSnarlToHoldOne(true, true, true, 0.9f, 0.35f, familiarHoldsOne: false, anotherOnBeastmaster: false));

    [Fact]
    public void ACoverWithNothingLeftToTakeIsEnded()
        => Assert.True(ArtemisCooldownRules.CoverNoLongerWanted(30f, float.MaxValue, debuffCastGoing: false, selfHpPct: 0.8f));

    [Fact]
    public void NotWhileAWispWalksInOrADebuffCastGoesOrTheBeastmasterIsCritical()
    {
        Assert.False(ArtemisCooldownRules.CoverNoLongerWanted(30f, 4f, false, 0.8f));
        Assert.False(ArtemisCooldownRules.CoverNoLongerWanted(30f, float.MaxValue, true, 0.8f));
        Assert.False(ArtemisCooldownRules.CoverNoLongerWanted(30f, float.MaxValue, false, 0.2f));
        Assert.False(ArtemisCooldownRules.CoverNoLongerWanted(0f, float.MaxValue, false, 0.8f));
    }

    private const int Offset = CrucibleAutoPilotRules.CrucibleItemIconOffset;

    [Fact]
    public void PoisonedAndHurtTheSerumIsDrunkInAnyBattle()
        => Assert.True(CrucibleAutoPilotRules.ShouldCurePoison(legendary: false, useItems: true, poisoned: true, selfHpPct: 0.22f));

    [Fact]
    public void NotWhileHealthyNorUnpoisonedNorOnLegendary()
    {
        Assert.False(CrucibleAutoPilotRules.ShouldCurePoison(false, true, poisoned: true, selfHpPct: 0.9f));
        Assert.False(CrucibleAutoPilotRules.ShouldCurePoison(false, true, poisoned: false, selfHpPct: 0.2f));
        Assert.False(CrucibleAutoPilotRules.ShouldCurePoison(true, true, poisoned: true, selfHpPct: 0.2f));
        Assert.False(CrucibleAutoPilotRules.ShouldCurePoison(false, false, poisoned: true, selfHpPct: 0.2f));
    }

    [Fact]
    public void TheBetterSerumGoesFirst()
    {
        Assert.Equal(1, CrucibleAutoPilotRules.PickAntipoison([(uint)(86 + Offset), (uint)(87 + Offset)]));
        Assert.Equal(0, CrucibleAutoPilotRules.PickAntipoison([(uint)(86 + Offset), 0]));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickAntipoison([(uint)(95 + Offset), 243137]));
    }

    [Fact]
    public void ThePoisonIsTheOneDeadlyThrustLeaves() => Assert.Equal(5140u, CrucibleAutoPilotRules.CruciblePoisonStatusId);

    [Fact]
    public void AtPasDeSeulTheBeastIsKeptUntilTheSuccubiHaveComeAndDied()
    {
        Assert.True(ArtemisCooldownRules.KeepsBeastForSuccubi(3, pasDeSeulFight: true, succubiSeen: false, succubiUp: 0));
        Assert.True(ArtemisCooldownRules.KeepsBeastForSuccubi(3, true, succubiSeen: true, succubiUp: 2));
        Assert.False(ArtemisCooldownRules.KeepsBeastForSuccubi(3, true, succubiSeen: true, succubiUp: 0));
    }

    [Fact]
    public void NotInAnotherFightAndNotOffADegree()
    {
        Assert.False(ArtemisCooldownRules.KeepsBeastForSuccubi(3, pasDeSeulFight: false, false, 0));
        Assert.False(ArtemisCooldownRules.KeepsBeastForSuccubi(0, true, false, 0));
    }

    // The Meteor waits for the succubi to come, then for them to close in, nine seconds at most.
    [Fact]
    public void TheMeteorWaitsForTheSuccubi()
    {
        bool Hold(bool seen, int up, bool bunched, double secondsUp, bool falling = false, int beast = Behemoth, int degree = 3) =>
            ArtemisCooldownRules.HoldMeteorForSuccubi(degree, beast, true, seen, up, bunched, secondsUp, falling);

        Assert.True(Hold(seen: false, up: 0, bunched: false, secondsUp: 0));      // not here yet
        Assert.True(Hold(seen: true, up: 3, bunched: false, secondsUp: 4));       // setting off
        Assert.False(Hold(seen: true, up: 3, bunched: true, secondsUp: 4));       // closed in
        Assert.False(Hold(seen: true, up: 3, bunched: false, secondsUp: 9));      // long enough
        Assert.False(Hold(seen: true, up: 0, bunched: false, secondsUp: 0));      // dead: Meteor goes on Pas de Seul
        Assert.False(Hold(seen: false, up: 0, bunched: false, secondsUp: 0, falling: true));
        Assert.False(Hold(seen: false, up: 0, bunched: false, secondsUp: 0, beast: Colibri));
        Assert.False(Hold(seen: false, up: 0, bunched: false, secondsUp: 0, degree: 0));
        Assert.False(ArtemisCooldownRules.HoldMeteorForSuccubi(3, Behemoth, pasDeSeulFight: false, false, 0, false, 0, false));
    }

    // A tankbuster cast at the beastmaster is met with Tome of the Impervious (Blink) or Crucible Tannin.

    private const uint DeadlyThrust = 46906, ColdCaress = 46935, BloodSword = 46934;
    private const int Tome = CrucibleAutoPilotRules.TomeOfTheImperviousRow, Tannin = CrucibleAutoPilotRules.CrucibleTanninRow;

    // Under Blink, Deadly Thrust does 0 and leaves no Poison.
    [Fact]
    public void DeadlyThrustIsAnsweredWithTheTome()
        => Assert.Equal(1, CrucibleAutoPilotRules.PickBusterGuard([(uint)(Tannin + Offset), (uint)(Tome + Offset)], DeadlyThrust));

    [Fact]
    public void WithNoTomeTheTanninGoes()
        => Assert.Equal(0, CrucibleAutoPilotRules.PickBusterGuard([(uint)(Tannin + Offset), 243137], DeadlyThrust));

    // Cold Caress and Blood Sword are magic: Blink does nothing against them.
    [Theory]
    [InlineData(ColdCaress)]
    [InlineData(BloodSword)]
    public void AMagicTankbusterGetsTheTanninNeverTheTome(uint cast)
    {
        Assert.Equal(-1, CrucibleAutoPilotRules.PickBusterGuard([(uint)(Tome + Offset)], cast));
        Assert.Equal(1, CrucibleAutoPilotRules.PickBusterGuard([(uint)(Tome + Offset), (uint)(Tannin + Offset)], cast));
    }

    [Fact]
    public void NothingWithoutACastOrWithoutEitherItem()
    {
        Assert.Equal(-1, CrucibleAutoPilotRules.PickBusterGuard([(uint)(Tome + Offset)], 0));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickBusterGuard([243137, 0], DeadlyThrust));
    }

    [Fact]
    public void TheGuardNeedsACastItemsOnAndNotLegendary()
    {
        Assert.True(CrucibleAutoPilotRules.ShouldGuardBuster(legendary: false, useItems: true, DeadlyThrust));
        Assert.False(CrucibleAutoPilotRules.ShouldGuardBuster(false, true, 0));
        Assert.False(CrucibleAutoPilotRules.ShouldGuardBuster(false, false, DeadlyThrust));
        Assert.False(CrucibleAutoPilotRules.ShouldGuardBuster(true, true, DeadlyThrust));
    }

    // A familiar's Cover takes a buster cast at the beastmaster.
    [Fact]
    public void ATankbusterTheBeastTakesIsNotHersToAnswer()
    {
        Assert.False(ArtemisCooldownRules.BusterIsTheBeastmasters(true, coverLeft: 8f, beastOut: true, beastOutIsKept: false));
        Assert.False(ArtemisCooldownRules.BusterIsTheBeastmasters(true, coverLeft: 0f, beastOut: true, beastOutIsKept: false)); // Snarl is coming
        Assert.False(ArtemisCooldownRules.BusterIsTheBeastmasters(true, coverLeft: 3f, beastOut: true, beastOutIsKept: true));
        Assert.False(ArtemisCooldownRules.BusterIsTheBeastmasters(false, 0f, false, true));
    }

    [Fact]
    public void WithAKeptBeastOutOrNoneTheTankbusterIsHers()
    {
        Assert.True(ArtemisCooldownRules.BusterIsTheBeastmasters(true, 0f, beastOut: true, beastOutIsKept: true));
        Assert.True(ArtemisCooldownRules.BusterIsTheBeastmasters(true, 0f, beastOut: false, beastOutIsKept: true));
    }

    [Fact]
    public void TheThreeFirstBoardTankbustersAreKnownAndOnlyDeadlyThrustIsPhysical()
    {
        Assert.Equal(new uint[] { DeadlyThrust, BloodSword, ColdCaress }, CrucibleAutoPilotRules.TankbusterCastIds.Order().ToArray());
        Assert.Equal(new[] { DeadlyThrust }, CrucibleAutoPilotRules.PhysicalBusterCastIds.ToArray());
    }

    // The First Board's only shop is before Pas de Seul.
    [Fact]
    public void AtTheShopTheTanninIsKeptAndTheTomeSold()
    {
        Assert.True(CrucibleAutoPilotRules.UsesItem(Tannin, board: 1));
        Assert.False(CrucibleAutoPilotRules.UsesItem(Tannin, board: 2));
        Assert.False(CrucibleAutoPilotRules.UsesItem(Tome, board: 1));
    }

    [Fact]
    public void TheCastHintIsOnlyTrustedWhileFresh()
    {
        var now = new System.DateTime(2026, 11, 15, 18, 0, 0, System.DateTimeKind.Utc);
        var (id, at) = (Daedalus.Services.Beastmaster.CrucibleHints.BusterCastOnMe, Daedalus.Services.Beastmaster.CrucibleHints.BusterCastUtc);
        try
        {
            Daedalus.Services.Beastmaster.CrucibleHints.BusterCastOnMe = DeadlyThrust;
            Daedalus.Services.Beastmaster.CrucibleHints.BusterCastUtc = now;
            Assert.Equal(DeadlyThrust, Daedalus.Services.Beastmaster.CrucibleHints.BusterCastNow(now.AddSeconds(0.5)));
            Assert.Equal(0u, Daedalus.Services.Beastmaster.CrucibleHints.BusterCastNow(now.AddSeconds(2)));
        }
        finally
        {
            Daedalus.Services.Beastmaster.CrucibleHints.BusterCastOnMe = id;
            Daedalus.Services.Beastmaster.CrucibleHints.BusterCastUtc = at;
        }
    }

    // The Crucible Antidote cures the poison and heals a quarter.

    private const int Antidote = CrucibleAutoPilotRules.CrucibleAntidoteRow;

    [Fact]
    public void TheLastShopsAntidoteIsBoughtOnTheFirstBoard()
    {
        CrucibleShopOffer[] offers = [new(0, 76, 70, false), new(1, Antidote, 70, false), new(2, 137, 140, false)];
        Assert.Equal(new[] { 1 }, CrucibleAutoPilotRules.ShopBuysForAntidote(offers, 398, itemsHeld: 1, board: 1));
    }

    [Fact]
    public void NoAntidoteWhenGearAnswersPoisonOrItCannotBeBoughtOrOnAnotherBoard()
    {
        CrucibleShopOffer[] offers = [new(1, Antidote, 70, false)];
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForAntidote(offers, 398, 1, board: 1, coveredByGear: ["Poison"]));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForAntidote(offers, 69, 1, board: 1));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForAntidote(offers, 398, CrucibleAutoPilotRules.MaxCrucibleItemsHeld, board: 1));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForAntidote([new(1, Antidote, 70, true)], 398, 1, board: 1));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForAntidote(offers, 398, 1, board: 4)); // Toxicosis: an Antidote does not cure it
    }

    [Fact]
    public void TheAntidoteIsKeptOnTheFirstBoardOnly()
    {
        Assert.True(CrucibleAutoPilotRules.UsesItem(Antidote, board: 1));
        Assert.False(CrucibleAutoPilotRules.UsesItem(Antidote, board: 2));
    }

    [Fact]
    public void PoisonedTheAntidoteGoesBeforeASerum()
        => Assert.Equal(1, CrucibleAutoPilotRules.PickAntipoison([(uint)(87 + Offset), (uint)(Antidote + Offset)]));

    [Fact]
    public void HurtAndWithAKeptBeastOutASpareIsWantedForTheBuster()
        => Assert.True(ArtemisCooldownRules.WantsSpareForBuster(3, busterSoon: true, beastOutIsKept: true, selfHpPct: 0.52f));

    [Fact]
    public void AHealthyBeastmasterTakesItAndTheBeastStays()
        => Assert.False(ArtemisCooldownRules.WantsSpareForBuster(3, true, true, selfHpPct: 0.97f));

    [Fact]
    public void NoSpareWithoutABusterOrOffADegreeOrWhenTheBeastOutCanBeSpentItself()
    {
        Assert.False(ArtemisCooldownRules.WantsSpareForBuster(3, busterSoon: false, true, 0.5f));
        Assert.False(ArtemisCooldownRules.WantsSpareForBuster(0, true, true, 0.5f));
        Assert.False(ArtemisCooldownRules.WantsSpareForBuster(3, true, beastOutIsKept: false, 0.5f));
    }

    // At the Banemite a Deadly Thrust hits 430-473 and its Poison ticks 81-96 every 3 s for 18 s: together two thirds
    // of 1,470 HP. The Geshunpest's Scouring Ash (an Ashkin's card) cleanses it.

    private const BeastClassification Ash = BeastClassification.Ashkin, Beast = BeastClassification.Beastkin;

    [Fact]
    public void TheGeshunpestAndTheIceGolemTradedBattles()
    {
        Assert.Equal([Wespe, IceGolem, Coeurl], CrucibleDegreeTeams.For(3, 2));
        Assert.Equal([Wespe, Geshunpest, Behemoth], CrucibleDegreeTeams.For(3, 4));
    }

    [Fact]
    public void TheBanemitesCardBeastIsTheGeshunpestOnADegreeOnly()
    {
        Assert.Equal(Geshunpest, CrucibleDegreeTeams.CardBeast(3, 4));
        Assert.Equal(Geshunpest, CrucibleDegreeTeams.CardBeast(1, 4));
        Assert.Null(CrucibleDegreeTeams.CardBeast(0, 4));
        Assert.Null(CrucibleDegreeTeams.CardBeast(3, 2));
        Assert.Null(CrucibleDegreeTeams.CardBeast(3, 6));
    }

    [Fact]
    public void TheCardBeastsSummonGoesOnBorrow()
        => Assert.True(ArtemisCooldownRules.BorrowsInPlaceOfRelease(true, Geshunpest, Geshunpest, Ash, BSTActions.BeastMode.ActionId));

    [Fact]
    public void NotOnceItsCardIsOnTheButtonNorForAnotherBeastNorWithBorrowOff()
    {
        Assert.False(ArtemisCooldownRules.BorrowsInPlaceOfRelease(true, Geshunpest, Geshunpest, Ash, BSTActions.ScouringAshId));
        Assert.False(ArtemisCooldownRules.BorrowsInPlaceOfRelease(true, Geshunpest, Behemoth, Beast, BSTActions.BeastMode.ActionId));
        Assert.False(ArtemisCooldownRules.BorrowsInPlaceOfRelease(true, null, Geshunpest, Ash, BSTActions.BeastMode.ActionId));
        Assert.False(ArtemisCooldownRules.BorrowsInPlaceOfRelease(false, Geshunpest, Geshunpest, Ash, BSTActions.BeastMode.ActionId));
        Assert.False(ArtemisCooldownRules.BorrowsInPlaceOfRelease(true, Geshunpest, null, null, BSTActions.BeastMode.ActionId));
    }

    // The Behemoth is out at the second Thrust, a tankbuster is coming, the beastmaster is under the skin line.
    [Fact]
    public void NoSkinReplacesAHeldScouringAsh()
    {
        Assert.True(ArtemisCooldownRules.KeepsKinshipCard(true, BSTActions.ScouringAshId, Beast, 0.5f, hitComing: true));
        Assert.True(ArtemisCooldownRules.KeepsKinshipCard(true, BSTActions.ScouringAshId, BeastClassification.Vilekin, 0.3f));
    }

    [Fact]
    public void AnAshkinMayGiveTheSameCardBackAndOffABoardNothingIsKept()
    {
        Assert.False(ArtemisCooldownRules.KeepsKinshipCard(true, BSTActions.ScouringAshId, Ash, 0.9f));
        Assert.False(ArtemisCooldownRules.KeepsKinshipCard(false, BSTActions.ScouringAshId, Beast, 0.9f));
    }

    [Fact]
    public void ScouringAshWaitsForSomethingToCleanse()
    {
        Assert.Equal(BeastModeUse.None, ArtemisCooldownRules.DecideBeastMode(true, BSTActions.ScouringAshId, 0.5f, 1f, false));
        Assert.Equal(BeastModeUse.Self, ArtemisCooldownRules.DecideBeastMode(true, BSTActions.ScouringAshId, 0.5f, 1f, true));
    }

    [Fact]
    public void BeastskinWaitsOutACoverOnABoard()
    {
        Assert.Equal(BeastModeUse.None,
            ArtemisCooldownRules.DecideBeastMode(true, BSTActions.BeastskinId, 1f, 1f, false, coveredOnBoard: true));
        Assert.Equal(BeastModeUse.Self,
            ArtemisCooldownRules.DecideBeastMode(true, BSTActions.BeastskinId, 1f, 1f, false, coveredOnBoard: false));
    }

    [Theory]
    [InlineData(BeastClassification.Ashkin, BSTActions.ScouringAshId)]
    [InlineData(BeastClassification.Beastkin, BSTActions.BeastskinId)]
    [InlineData(BeastClassification.Wavekin, BSTActions.QuellingWaveId)]
    [InlineData(BeastClassification.Soulkin, BSTActions.SoulCrushId)]
    public void EachKinGivesItsCard(BeastClassification kin, uint card)
        => Assert.Equal(card, ArtemisCooldownRules.KinshipCard(kin));

    private static int Spare(int outSlot, bool[] usable, bool[] spare, bool canAct = true, double sinceTry = 60)
        => ArtemisFamiliarKeeper.PickSpareHorn(true, canAct, sinceTry, outSlot, usable, spare);

    // Wespe, Ice Golem, Behemoth on the horns, the Behemoth out; the Ice Golem's horn is ready.
    [Fact]
    public void TheReadyHornOfABeastThatCanBeSpentIsBlown()
        => Assert.Equal(1, Spare(outSlot: 2, usable: [true, true, false], spare: [false, true, false]));

    [Fact]
    public void AKeptBeastIsNeverTheSpare()
        => Assert.Equal(ArtemisFamiliarKeeper.None, Spare(outSlot: 2, usable: [true, false, false], spare: [false, true, false]));

    [Fact]
    public void NotWhileMovingNorRightAfterAnotherHorn()
    {
        Assert.Equal(ArtemisFamiliarKeeper.None, Spare(2, [true, true, false], [false, true, false], canAct: false));
        Assert.Equal(ArtemisFamiliarKeeper.None, Spare(2, [true, true, false], [false, true, false], sinceTry: 1));
    }
}

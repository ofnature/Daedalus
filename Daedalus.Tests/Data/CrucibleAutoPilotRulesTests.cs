using System;
using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Data;

public class CrucibleAutoPilotRulesTests
{
    [Theory]
    [InlineData(true, false, false, CrucibleLootStep.TakeItem)]
    [InlineData(true, true, false, CrucibleLootStep.TakeTokens)]
    [InlineData(false, false, false, CrucibleLootStep.TakeTokens)]
    [InlineData(false, false, true, CrucibleLootStep.Leave)]
    [InlineData(true, true, true, CrucibleLootStep.Leave)]
    public void LootIsItemThenTokensThenLeave(bool takeItems, bool itemTried, bool tokensTried, CrucibleLootStep expected)
        => Assert.Equal(expected, CrucibleAutoPilotRules.NextLootStep(takeItems, itemTried, tokensTried));

    [Theory]
    [InlineData("Take 203 territory tokens?", "Take ", true)]
    [InlineData("Some loot remains unclaimed. Leave it behind?", "Some loot remains unclaimed.", true)]
    [InlineData("Conclude purchasing and leave the shop? / You cannot return to the shop after leaving.", "Conclude purchasing and leave", true)]
    [InlineData("Rest and recover 45% of HP for you and your: / ・ Damselfly / Proceed?", "Rest ", true)]
    [InlineData("Rest alone while your familiars keep watch and recover 90% of HP?", "Rest ", true)]
    [InlineData("Take 203 territory tokens?", null, false)]                        // nothing expected
    [InlineData("Forfeit the board?", "Take ", false)]                             // a different prompt
    [InlineData("Discard changes and return to board selection?", "Discard", false)] // not a known prompt
    [InlineData("Purchase the g3 beast potion?", "Purchase the ", true)]
    [InlineData("Purchase the lily simular and feed it to your buffalo?", "Purchase the ", false)] // a feed picks a beast
    public void OnlyItsOwnPromptsAreConfirmed(string prompt, string? expected, bool confirm)
        => Assert.Equal(confirm, CrucibleAutoPilotRules.ShouldConfirm(prompt, expected));

    private static bool IsGear(int id) => id is 2 or 37; // Ring of Sacrifice, Astral Wristlet

    [Fact]
    public void MoreGearOnOfferIsTakenToo()
        => Assert.False(CrucibleAutoPilotRules.LootGearDone(gearOffered: true, takes: 1, lastTakeRefused: false));

    [Fact]
    public void NoGearLeftEndsTheGear()
        => Assert.True(CrucibleAutoPilotRules.LootGearDone(gearOffered: false, takes: 2, lastTakeRefused: false));

    // A full gear inventory refuses the take: nothing is added.
    [Fact]
    public void ARefusedTakeEndsTheGear()
        => Assert.True(CrucibleAutoPilotRules.LootGearDone(gearOffered: true, takes: 1, lastTakeRefused: true));

    [Fact]
    public void TheGearTakesAreCapped()
        => Assert.True(CrucibleAutoPilotRules.LootGearDone(gearOffered: true, takes: CrucibleAutoPilotRules.MaxGearTakes, lastTakeRefused: false));

    // A taken piece stays listed at its row.
    [Fact]
    public void ATakenRowIsSkipped()
        => Assert.Equal(2, CrucibleAutoPilotRules.PickGear([2, 78, 37], IsGear, new System.Collections.Generic.HashSet<int> { 0 }));

    [Fact]
    public void AllGearTakenLeavesNothingToPick()
        => Assert.Equal(-1, CrucibleAutoPilotRules.PickGear([2, 78, 37], IsGear, new System.Collections.Generic.HashSet<int> { 0, 2 }));

    [Fact]
    public void HeldGearFlagsAreFiveApartFrom78()
    {
        Assert.Equal(78, CrucibleAutoPilotRules.HeldGearFlagIndex(0));
        Assert.Equal(83, CrucibleAutoPilotRules.HeldGearFlagIndex(1));
    }

    [Fact]
    public void TheGearRowIsTakenNotTheFirstRow()
        => Assert.Equal(1, CrucibleAutoPilotRules.PickGear([78, 37], IsGear));

    [Fact]
    public void NoGearOfferedMeansNoItem()
        => Assert.Equal(-1, CrucibleAutoPilotRules.PickGear([78, 129], IsGear));

    [Fact]
    public void AnEmptyRowIsNotAnOffer()
        => Assert.Equal(1, CrucibleAutoPilotRules.PickGear([0, 2], IsGear));

    // 77 is a G2 beast potion, 10 a twisted headband. The values from 78 on are held gear, not offers.
    [Fact]
    public void OffersAreTheIdsAt9And14()
    {
        Assert.Equal(9, CrucibleAutoPilotRules.LootItemIdIndex(0));
        Assert.Equal(14, CrucibleAutoPilotRules.LootItemIdIndex(1));
        Assert.Equal(1, CrucibleAutoPilotRules.PickGear([77, 10], id => id == 10));
    }

    [Fact]
    public void TheMostHurtStandingBeastRests()
        => Assert.Equal(2, CrucibleAutoPilotRules.CampsitePick([(500, 535), (0, 535), (100, 757), (700, 700)]));

    // Resting alone recovers 90% of HP, sharing the rest 45%.
    [Fact]
    public void UnderHalfHpYouRestAlone()
        => Assert.Equal(-1, CrucibleAutoPilotRules.CampsitePick([(500, 535), (100, 757)], selfHpPct: 0.13f));

    [Fact]
    public void AtHalfHpOrMoreTheMostHurtBeastShares()
        => Assert.Equal(1, CrucibleAutoPilotRules.CampsitePick([(500, 535), (100, 757)], selfHpPct: 0.6f));

    [Fact]
    public void NobodyStandingMeansNoCampsitePick()
        => Assert.Equal(-1, CrucibleAutoPilotRules.CampsitePick([(0, 535), (0, 757)]));

    [Fact]
    public void TheBattleStartsOnceTheHornsHaveStood()
    {
        Assert.True(CrucibleAutoPilotRules.ShouldStartBattle(7, 7, TimeSpan.FromSeconds(2), alreadyStarted: 0));
        Assert.False(CrucibleAutoPilotRules.ShouldStartBattle(7, 7, TimeSpan.FromSeconds(0.5), alreadyStarted: 0)); // too soon
        Assert.False(CrucibleAutoPilotRules.ShouldStartBattle(7, 0, TimeSpan.FromSeconds(9), alreadyStarted: 0));   // horns not set
        Assert.False(CrucibleAutoPilotRules.ShouldStartBattle(7, 6, TimeSpan.FromSeconds(9), alreadyStarted: 0));   // set for another battle
        Assert.False(CrucibleAutoPilotRules.ShouldStartBattle(7, 7, TimeSpan.FromSeconds(9), alreadyStarted: 7));   // already started
        Assert.False(CrucibleAutoPilotRules.ShouldStartBattle(0, 0, TimeSpan.FromSeconds(9), alreadyStarted: 0));   // no battle shown
    }

    // Effect texts from XBMItem column 12.
    private const string Belt = "Maximum HP +20%";
    private const string GenjiGreatshield = "Block Strength +30%\nEvasion +10%";
    private const string AstralWristlet = "Rapid Recast +15%\nMagic Vulnerability -8%";
    private const string RingOfCuring = "Recovers 25% of maximum HP at the end of battles.";
    private const string ThunderAxe = "Damage Dealt +30%\n5% chance to inflict Stun on self upon suffering damage.\nDuration: 3s";
    private const string IceShield = "Damage Taken -30%\nSlow +10%\n30% chance to absorb ice damage as HP.";
    private const string DemonicHelm = "Damage Dealt +20%\nTP Accumulation +20%\n1% chance to inflict Doom on self upon suffering damage.\nDuration: 2s";

    [Fact]
    public void TheCofferRanksSurvivalAboveTheRest()
    {
        var effects = new System.Collections.Generic.Dictionary<int, string>
            { [20] = GenjiGreatshield, [1] = Belt, [37] = AstralWristlet };
        Assert.Equal(1, CrucibleAutoPilotRules.PickTreasure([20, 1, 37, 0], id => effects.GetValueOrDefault(id)));
    }

    [Fact]
    public void TreasureScoresReadTheEffectText()
    {
        Assert.Equal(20f, CrucibleAutoPilotRules.TreasureScore(Belt), 3);
        Assert.Equal(45f, CrucibleAutoPilotRules.TreasureScore(IceShield), 3);
        Assert.Equal(30f, CrucibleAutoPilotRules.TreasureScore(RingOfCuring), 3);
        Assert.True(CrucibleAutoPilotRules.TreasureScore(ThunderAxe) < CrucibleAutoPilotRules.TreasureScore(Belt));
        Assert.True(CrucibleAutoPilotRules.TreasureScore(AstralWristlet) > CrucibleAutoPilotRules.TreasureScore(GenjiGreatshield));
        Assert.Equal(0f, CrucibleAutoPilotRules.TreasureScore(""));
        Assert.Equal(0f, CrucibleAutoPilotRules.TreasureScore(null));
    }

    [Fact]
    public void TheSecondPickSkipsWhatWasTaken()
    {
        var effects = new System.Collections.Generic.Dictionary<int, string>
            { [20] = GenjiGreatshield, [1] = Belt, [37] = AstralWristlet };
        string? Of(int id) => effects.GetValueOrDefault(id);
        Assert.Equal(2, CrucibleAutoPilotRules.PickTreasure([20, 1, 37, 0], Of, new System.Collections.Generic.HashSet<int> { 1 }));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickTreasure([20, 1, 37, 0], Of, new System.Collections.Generic.HashSet<int> { 0, 1, 2 }));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickTreasure([0, 0, 0, 0], Of));
    }

    private const string CrimsonRibbon = "Petrification Resistance +100%\nBlind Resistance +100%\nParalysis Resistance +100%";
    private const string AngelRobe = "Damage Taken -7%\nPoison Resistance +100%\n5% chance to grant one stack of Rehabilitation upon suffering damage.";

    // Board 3's Guttler paralyses with an uncleansable Thunderbolt, so a Crimson Ribbon outranks the Belt there.
    [Fact]
    public void TheBoardsResistanceOutranksPlainHp()
    {
        var effects = new System.Collections.Generic.Dictionary<int, string> { [1] = Belt, [18] = CrimsonRibbon };
        string? Of(int id) => effects.GetValueOrDefault(id);
        Assert.Equal(1, CrucibleAutoPilotRules.PickTreasure([1, 18, 0, 0], Of, null, CrucibleAutoPilotRules.WantedResistances(3)));
        Assert.Equal(0, CrucibleAutoPilotRules.PickTreasure([1, 18, 0, 0], Of, null, CrucibleAutoPilotRules.WantedResistances(1)));
        Assert.Equal(35f, CrucibleAutoPilotRules.TreasureScore(CrimsonRibbon, CrucibleAutoPilotRules.WantedResistances(3)), 3);
        Assert.Equal(0f, CrucibleAutoPilotRules.TreasureScore(CrimsonRibbon), 3);
    }

    // Poison resistance makes First Master's Borgny trivial.
    [Fact]
    public void PoisonResistanceCountsOnTheFirstMastersBoard()
    {
        Assert.Equal(10.5f + 35f, CrucibleAutoPilotRules.TreasureScore(AngelRobe, CrucibleAutoPilotRules.WantedResistances(4)), 3);
        Assert.Equal(10.5f, CrucibleAutoPilotRules.TreasureScore(AngelRobe, CrucibleAutoPilotRules.WantedResistances(3)), 3);
        Assert.Empty(CrucibleAutoPilotRules.WantedResistances(0)); // unknown board
        Assert.Contains("Doom", CrucibleAutoPilotRules.WantedResistances(2));
        Assert.Contains("Doom", CrucibleAutoPilotRules.WantedResistances(5));
    }

    [Fact]
    public void UnknownOffersStillGetAPick()
    {
        Assert.Equal(0, CrucibleAutoPilotRules.PickTreasure([25, 30, 9, 32], _ => null));
        Assert.Equal(6, CrucibleAutoPilotRules.TreasureItemIdIndex(0));
        Assert.Equal(21, CrucibleAutoPilotRules.TreasureItemIdIndex(3));
    }

    [Fact]
    public void GearStillComesFirstAfterTheTokens()
        => Assert.Equal(CrucibleLootStep.TakeItem, CrucibleAutoPilotRules.NextLootStep(takeItems: true, gearDone: false, tokensTried: true));

    [Fact]
    public void WithItemsOffTheGearStateIsIgnored()
    {
        Assert.Equal(CrucibleLootStep.TakeTokens, CrucibleAutoPilotRules.NextLootStep(takeItems: false, gearDone: true, tokensTried: false));
        Assert.Equal(CrucibleLootStep.Leave, CrucibleAutoPilotRules.NextLootStep(takeItems: false, gearDone: true, tokensTried: true));
    }

    // A Chemist's Satchel potion offers no tokens.
    [Fact]
    public void NoTokensOfferedSkipsTheTokensStep()
    {
        Assert.Equal(CrucibleLootStep.Leave, CrucibleAutoPilotRules.NextLootStep(false, true, tokensTried: false, tokensOffered: false));
        Assert.Equal(CrucibleLootStep.Leave, CrucibleAutoPilotRules.NextLootStep(true, gearDone: true, false, tokensOffered: false));
        Assert.Equal(CrucibleLootStep.TakeTokens, CrucibleAutoPilotRules.NextLootStep(true, gearDone: true, false, tokensOffered: true));
    }

    [Fact]
    public void NoTokensOfferedStillTakesTheGear()
        => Assert.Equal(CrucibleLootStep.TakeItem, CrucibleAutoPilotRules.NextLootStep(true, gearDone: false, false, tokensOffered: false));

    [Fact]
    public void OnlyTheZeroTokenPromptIsAnsweredNo()
    {
        Assert.True(CrucibleAutoPilotRules.IsEmptyTokenPrompt("Take 0 territory tokens?"));
        Assert.False(CrucibleAutoPilotRules.IsEmptyTokenPrompt("Take 203 territory tokens?"));
        Assert.False(CrucibleAutoPilotRules.IsEmptyTokenPrompt("Take the astral wristlet?"));
        Assert.False(CrucibleAutoPilotRules.IsEmptyTokenPrompt("Some loot remains unclaimed. Leave it behind?"));
    }

    [Fact]
    public void TheTokensOfferedAreValueFour()
        => Assert.Equal(4, CrucibleAutoPilotRules.LootTokensIndex);

    [Fact]
    public void TheGearGuardIsAtTheCap()
    {
        Assert.False(CrucibleAutoPilotRules.LootGearDone(gearOffered: true, takes: CrucibleAutoPilotRules.MaxGearTakes - 1, lastTakeRefused: false));
        Assert.True(CrucibleAutoPilotRules.LootGearDone(gearOffered: true, takes: CrucibleAutoPilotRules.MaxGearTakes + 1, lastTakeRefused: false));
    }

    [Fact]
    public void GearOnOfferBeforeAnyTakeIsNotDone()
        => Assert.False(CrucibleAutoPilotRules.LootGearDone(gearOffered: true, takes: 0, lastTakeRefused: false));

    [Fact]
    public void NoOffersMeansNoGearPick()
        => Assert.Equal(-1, CrucibleAutoPilotRules.PickGear([], IsGear));

    [Fact]
    public void AnEmptyRowIsNeverLookedUp()
        => Assert.Equal(2, CrucibleAutoPilotRules.PickGear([0, 0, 37], id =>
        {
            Assert.NotEqual(0, id);
            return IsGear(id);
        }));

    [Fact]
    public void NoTakenRowsIsTheSameAsNone()
        => Assert.Equal(0, CrucibleAutoPilotRules.PickGear([2, 37], IsGear, new System.Collections.Generic.HashSet<int>()));

    [Fact]
    public void AtExactlyHalfHpABeastStillShares()
        => Assert.Equal(1, CrucibleAutoPilotRules.CampsitePick([(500, 535), (100, 757)], selfHpPct: CrucibleAutoPilotRules.RestAloneBelowSelfHpPct));

    [Fact]
    public void EquallyHurtBeastsGoInListOrder()
        => Assert.Equal(0, CrucibleAutoPilotRules.CampsitePick([(100, 200), (50, 100), (300, 300)]));

    [Fact]
    public void ABeastWithUnknownMaxHpIsPassedOver()
    {
        Assert.Equal(1, CrucibleAutoPilotRules.CampsitePick([(100, 0), (500, 1000)]));
        Assert.Equal(-1, CrucibleAutoPilotRules.CampsitePick([(100, 0)]));
    }

    [Fact]
    public void AnEmptyTeamHasNoCampsitePick()
        => Assert.Equal(-1, CrucibleAutoPilotRules.CampsitePick([]));

    [Fact]
    public void TheBattleStartsAtExactlyTheWait()
    {
        var wait = CrucibleAutoPilotRules.StartBattleAfter;
        Assert.True(CrucibleAutoPilotRules.ShouldStartBattle(7, 7, wait, alreadyStarted: 0));
        Assert.False(CrucibleAutoPilotRules.ShouldStartBattle(7, 7, wait - TimeSpan.FromTicks(1), alreadyStarted: 0));
    }

    [Fact]
    public void AnEarlierBattleDoesNotBlockTheNext()
        => Assert.True(CrucibleAutoPilotRules.ShouldStartBattle(8, 8, TimeSpan.FromSeconds(2), alreadyStarted: 7));

    [Fact]
    public void CrLfEffectTextScoresLikeLf()
        => Assert.Equal(
            CrucibleAutoPilotRules.TreasureScore("Maximum HP +20%\nDamage Taken -10%"),
            CrucibleAutoPilotRules.TreasureScore("Maximum HP +20%\r\nDamage Taken -10%"), 3);

    [Fact]
    public void SurroundingSpacesAreTrimmed()
        => Assert.Equal(20f, CrucibleAutoPilotRules.TreasureScore("  Maximum HP +20%  "), 3);

    [Fact]
    public void StatsAreMatchedByTheirWholeName()
    {
        Assert.Equal(5f, CrucibleAutoPilotRules.TreasureScore("Physical Damage Dealt +10%"), 3);
        Assert.Equal(1.5f, CrucibleAutoPilotRules.TreasureScore("Magic Damage Dealt +10%"), 3);
        Assert.Equal(6f, CrucibleAutoPilotRules.TreasureScore("Damage Dealt +10%"), 3);
    }

    [Fact]
    public void AnUnknownStatScoresNothing() => Assert.Equal(0f, CrucibleAutoPilotRules.TreasureScore("Slow +10%"));

    [Fact]
    public void MoreDamageTakenCosts() => Assert.Equal(-15f, CrucibleAutoPilotRules.TreasureScore("Damage Taken +10%"), 3);

    [Fact]
    public void EachChanceOnSelfCosts()
        => Assert.Equal(-16f, CrucibleAutoPilotRules.TreasureScore(
            "5% chance to inflict Stun on self upon suffering damage.\n5% chance to inflict Bind on self upon suffering damage."), 3);

    [Fact]
    public void TheReviveScoresFlat()
        => Assert.Equal(40f, CrucibleAutoPilotRules.TreasureScore("Revives beastmaster once upon being KO'd."), 3);

    [Fact]
    public void AnEmptyWantedListIsLikeNone()
        => Assert.Equal(0f, CrucibleAutoPilotRules.TreasureScore(CrimsonRibbon, []), 3);

    [Fact]
    public void ALoweredWantedResistanceCosts()
        => Assert.Equal(-17.5f, CrucibleAutoPilotRules.TreasureScore("Paralysis Resistance -50%", ["Paralysis"]), 3);

    [Fact]
    public void EachBoardsWantedResistances()
    {
        Assert.Equal(["Doom"], CrucibleAutoPilotRules.WantedResistances(2));
        Assert.Equal(["Paralysis"], CrucibleAutoPilotRules.WantedResistances(3));
        Assert.Equal(["Poison", "Paralysis"], CrucibleAutoPilotRules.WantedResistances(4));
        Assert.Equal(["Paralysis", "Doom", "Petrification"], CrucibleAutoPilotRules.WantedResistances(5));
        Assert.Empty(CrucibleAutoPilotRules.WantedResistances(0));
        Assert.Empty(CrucibleAutoPilotRules.WantedResistances(6));
        Assert.Empty(CrucibleAutoPilotRules.WantedResistances(-1));
    }

    [Fact]
    public void ATreasureTieGoesToTheFirstOffer()
        => Assert.Equal(1, CrucibleAutoPilotRules.PickTreasure([0, 1, 2], _ => Belt));

    [Fact]
    public void ANegativeOfferIsStillPickedWhenAlone()
        => Assert.Equal(0, CrucibleAutoPilotRules.PickTreasure([5], _ => "5% chance to inflict Stun on self upon suffering damage."));

    [Fact]
    public void NoOffersMeansNoTreasurePick()
        => Assert.Equal(-1, CrucibleAutoPilotRules.PickTreasure([], _ => Belt));

    [Fact]
    public void ATakenRowOutsideTheOffersIsIgnored()
        => Assert.Equal(0, CrucibleAutoPilotRules.PickTreasure([1], _ => Belt, new System.Collections.Generic.HashSet<int> { 7 }));

    [Fact]
    public void LegendaryPicksNonGearFromACoffer()
    {
        var effects = new System.Collections.Generic.Dictionary<int, string> { [1] = Belt, [37] = AstralWristlet };
        string? Of(int id) => effects.GetValueOrDefault(id);
        bool IsGear(int id) => id is 1 or 37;
        Assert.Equal(2, CrucibleAutoPilotRules.PickTreasureAvoidingGear([1, 37, 136, 0], IsGear, Of)); // 136: a potion
        Assert.Equal(0, CrucibleAutoPilotRules.PickTreasureAvoidingGear([1, 37, 0, 0], IsGear, Of));   // only gear: the Belt
    }

    [Fact]
    public void LegendaryTakesNoGear()
        => Assert.False(CrucibleAutoPilotRules.LegendaryTakesGear);

    // Legendary drinks at 20% while Economic Ethos holds, at 45% once an item has been used.
    [Fact]
    public void LegendaryDrinksEarlierOnceEthosIsGone()
    {
        Assert.Equal(CrucibleAutoPilotRules.LegendaryPotionAtHpPct, CrucibleAutoPilotRules.LegendaryDrinkAtHpPct(itemUsedOnBoard: false));
        Assert.Equal(0.45f, CrucibleAutoPilotRules.LegendaryDrinkAtHpPct(itemUsedOnBoard: true));
        uint[] held = [243139];
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(held, 0.40f, CrucibleAutoPilotRules.LegendaryDrinkAtHpPct(false)));
        Assert.Equal(0, CrucibleAutoPilotRules.PickPotion(held, 0.40f, CrucibleAutoPilotRules.LegendaryDrinkAtHpPct(true)));
    }

    [Fact]
    public void TheFinalBossTopOffWaitsForEthosAndHoarder()
    {
        Assert.True(CrucibleAutoPilotRules.TopsOffForTheEnd(true, finalBoss: true, itemUsedOnBoard: true, hoarderPays: true, itemsHeld: 8));
        Assert.True(CrucibleAutoPilotRules.TopsOffForTheEnd(true, true, true, hoarderPays: false, itemsHeld: 10));
        Assert.False(CrucibleAutoPilotRules.TopsOffForTheEnd(true, true, true, hoarderPays: true, itemsHeld: 10));
        Assert.False(CrucibleAutoPilotRules.TopsOffForTheEnd(true, true, itemUsedOnBoard: false, false, 5));
        Assert.False(CrucibleAutoPilotRules.TopsOffForTheEnd(true, finalBoss: false, true, false, 5));
        Assert.False(CrucibleAutoPilotRules.TopsOffForTheEnd(legendary: false, true, true, false, 5));
    }

    // G4 heals 50%, G3 36%: G4 at 45% HP, G3 at 60%, none at 90%.
    [Fact]
    public void TopOffNeverOverheals()
    {
        uint[] held = [243137, 243138, 243139]; // G2 23%, G3 36%, G4 50%
        Assert.Equal(2, CrucibleAutoPilotRules.PickTopOff(held, 0.45f));
        Assert.Equal(1, CrucibleAutoPilotRules.PickTopOff(held, 0.60f));
        Assert.Equal(0, CrucibleAutoPilotRules.PickTopOff(held, 0.75f));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickTopOff(held, 0.90f));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickTopOff(held, 0f));
    }

    [Fact]
    public void SpoilsTakeGearThenPotionsUpToTen()
    {
        bool Gear(int id) => id == 1;
        bool Item(int id) => id is 136 or 140;
        Assert.Equal(1, CrucibleAutoPilotRules.PickLoot([136, 1, 140, 0], Gear, Item, takeGear: true, takeItems: true, itemsHeld: 0));
        Assert.Equal(0, CrucibleAutoPilotRules.PickLoot([136, 1, 140, 0], Gear, Item, takeGear: false, takeItems: true, itemsHeld: 0));
        Assert.Equal(2, CrucibleAutoPilotRules.PickLoot([136, 1, 140, 0], Gear, Item, false, true, 0, new System.Collections.Generic.HashSet<int> { 0 }));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickLoot([136, 1, 140, 0], Gear, Item, false, true, itemsHeld: 10));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickLoot([136, 0, 0, 0], Gear, Item, true, false, 0));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickLoot([999, 0, 0, 0], Gear, Item, true, true, 0)); // feed: neither
    }

    [Fact]
    public void HeldItemSlotsAreEveryFifthValueFrom30()
    {
        Assert.Equal(30, CrucibleAutoPilotRules.HeldItemRowIndex(0));
        Assert.Equal(75, CrucibleAutoPilotRules.HeldItemRowIndex(9));
    }

    [Fact]
    public void PotionsAreDrunkAtFortyPercentStrongestFirst()
    {
        uint[] held = [0, 243136, 0, 243138, 243141, 0, 0, 0, 0, 0]; // G1 potion, G3 potion, G2 ash
        Assert.Equal(3, CrucibleAutoPilotRules.PickPotion(held, 0.23f));   // G3 (36%) over G2 ash (25%)
        Assert.Equal(3, CrucibleAutoPilotRules.PickPotion(held, 0.40f));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(held, 0.41f));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(held, 0f));    // dead: nothing to drink for
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion([0, 243204, 0], 0.2f)); // no potion (another item) held
    }

    [Fact]
    public void APotionCountsOnlyOnceItLeavesTheHud()
    {
        uint[] held = [243138, 0, 243138, 243141];
        Assert.Equal(2, CrucibleAutoPilotRules.CountHeld(held, 243138));
        Assert.Equal(0, CrucibleAutoPilotRules.CountHeld(held, 243136));
        Assert.True(CrucibleAutoPilotRules.PotionOutcome(2, 1, 0.4));    // gone: drunk
        Assert.Null(CrucibleAutoPilotRules.PotionOutcome(2, 2, 1.0));    // still there: wait
        Assert.False(CrucibleAutoPilotRules.PotionOutcome(2, 2, 2.5));   // never went off: try again
        Assert.True(CrucibleAutoPilotRules.PotionOutcome(1, 0, 9.0));    // late but gone still counts
    }

    // HUD values: usable flag at 10 + 5k, gear held at 60 + 5k; campsite feed counter per row.
    [Fact]
    public void HudAndCampIndices()
    {
        Assert.Equal(10, CrucibleAutoPilotRules.HudItemUsableIndex(0));
        Assert.Equal(55, CrucibleAutoPilotRules.HudItemUsableIndex(9));
        Assert.Equal(60, CrucibleAutoPilotRules.HudGearHeldIndex(0));
        Assert.Equal(105, CrucibleAutoPilotRules.HudGearHeldIndex(9));
        Assert.Equal(78, CrucibleAutoPilotRules.PetPartyFedIndex(0));
        Assert.Equal(155, CrucibleAutoPilotRules.PetPartyFedIndex(1));
    }

    [Fact]
    public void TokensAreReadAndOnlyAFallIsSpent()
    {
        Assert.Equal(1234, CrucibleAutoPilotRules.ParseTokens("1,234"));
        Assert.Equal(0, CrucibleAutoPilotRules.ParseTokens("0"));
        Assert.Null(CrucibleAutoPilotRules.ParseTokens(""));
        Assert.Equal(0, CrucibleAutoPilotRules.TokensSpent(null, 500));  // first reading
        Assert.Equal(0, CrucibleAutoPilotRules.TokensSpent(500, 900));   // spoils paid out
        Assert.Equal(300, CrucibleAutoPilotRules.TokensSpent(900, 600)); // a shop purchase
    }

    [Fact]
    public void AnUnusableSlotIsNotPicked()
    {
        uint[] held = [243138, 0, 243137];
        var both = CrucibleAutoPilotRules.UsableOnly(held, [true, true, true]);
        Assert.Equal(0, CrucibleAutoPilotRules.PickPotion(both, 0.3f));
        var firstBusy = CrucibleAutoPilotRules.UsableOnly(held, [false, true, true]);
        Assert.Equal(2, CrucibleAutoPilotRules.PickPotion(firstBusy, 0.3f));      // the usable G2 instead
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(
            CrucibleAutoPilotRules.UsableOnly(held, [false, true, false]), 0.3f)); // none usable: wait
    }

    [Fact]
    public void LegendaryDrinksOnlyAsALastResort()
    {
        uint[] held = [0, 243138, 0];
        var at = CrucibleAutoPilotRules.LegendaryPotionAtHpPct;
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(held, 0.38f, at)); // Clear would drink here
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(held, 0.21f, at));
        Assert.Equal(1, CrucibleAutoPilotRules.PickPotion(held, 0.20f, at));
        Assert.Equal(1, CrucibleAutoPilotRules.PickPotion(held, 0.06f, at));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickPotion(held, 0f, at));
    }

    // HUD item slots: id at 11 + 5k, row right after.
    [Fact]
    public void HudItemSlotsStartAtEleven()
    {
        Assert.Equal(11, CrucibleAutoPilotRules.HudItemIdIndex(0));
        Assert.Equal(12, CrucibleAutoPilotRules.HudItemRowIndex(0));
        Assert.Equal(56, CrucibleAutoPilotRules.HudItemIdIndex(9));
    }

    [Fact]
    public void ACofferOfOnlyGearIsClosedForNameday()
    {
        bool Gear(int id) => id is 1 or 37;
        Assert.True(CrucibleAutoPilotRules.CloseCofferForNameday([1, 37, 0, 0], Gear));
        Assert.False(CrucibleAutoPilotRules.CloseCofferForNameday([1, 37, 136, 0], Gear));
        Assert.False(CrucibleAutoPilotRules.CloseCofferForNameday([0, 0, 0, 0], Gear));
        Assert.True(CrucibleAutoPilotRules.CloseCofferForNameday([136, 1, 0, 0], Gear, new System.Collections.Generic.HashSet<int> { 0 }));
        Assert.Contains("Close the coffer", CrucibleAutoPilotRules.KnownPrompts);
    }

    private static (ulong, System.Numerics.Vector2) At(ulong id, float x, float z) => (id, new System.Numerics.Vector2(x, z));

    // Fire hits for 2,500, ice for 2,000; the Vampiric Fang is held for healing.
    [Fact]
    public void PickFangTakesTheStrongest()
    {
        Assert.Equal(2, CrucibleAutoPilotRules.PickFang([243137, 243194, 243188, 243189]));
        Assert.Equal(0, CrucibleAutoPilotRules.PickFang([243189, 0, 243194]));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickFang([243137, 243197, 0]));
    }

    [Fact]
    public void TheVampiricFangIsNeverSpentOnAdds()
        => Assert.Equal(-1, CrucibleAutoPilotRules.PickFang([0, CrucibleAutoPilotRules.VampiricFangItemId]));

    [Fact]
    public void TheVampiricFangIsKeptAtTheShop()
        => Assert.True(CrucibleAutoPilotRules.UsesItem(
            (int)(CrucibleAutoPilotRules.VampiricFangItemId - CrucibleAutoPilotRules.CrucibleItemIconOffset), board: 1));

    [Fact]
    public void APotionComesBeforeTheVampiricFang()
    {
        uint[] held = [CrucibleAutoPilotRules.VampiricFangItemId, 243137];
        var potion = CrucibleAutoPilotRules.PickPotion(held, 0.3f);
        Assert.Equal(1, potion);
        Assert.Equal(-1, CrucibleAutoPilotRules.PickVampiricFangHeal(held, 0.3f, 0.4f, potion, enemyTargeted: true));
    }

    [Fact]
    public void WithNoPotionTheVampiricFangHealsBelowTheLine()
    {
        uint[] held = [0, CrucibleAutoPilotRules.VampiricFangItemId];
        Assert.Equal(1, CrucibleAutoPilotRules.PickVampiricFangHeal(held, 0.3f, 0.4f, potionPick: -1, enemyTargeted: true));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickVampiricFangHeal(held, 0.5f, 0.4f, -1, true));
    }

    [Fact]
    public void TheVampiricFangNeedsAnEnemyToHit()
        => Assert.Equal(-1, CrucibleAutoPilotRules.PickVampiricFangHeal(
            [CrucibleAutoPilotRules.VampiricFangItemId], 0.2f, 0.4f, -1, enemyTargeted: false));

    // Summon's spawn: the crawler 21 y from the far shambling.
    [Fact]
    public void FangWaitsWhileTheAddsAreSpread()
    {
        (ulong, System.Numerics.Vector2)[] adds =
            [At(1, 120f, -410f), At(2, 127.1f, -412.9f), At(3, 109.4f, -409.4f), At(4, 130f, -420f)];
        Assert.Equal(0ul, CrucibleAutoPilotRules.FangAim(adds, adds, hardTarget: 3));
    }

    [Fact]
    public void FangKeepsAHardTargetThatCoversThemAll()
    {
        (ulong, System.Numerics.Vector2)[] adds = [At(1, 113f, -418f), At(2, 114f, -419f), At(3, 112f, -417f)];
        Assert.Equal(2ul, CrucibleAutoPilotRules.FangAim(adds, adds, hardTarget: 2));
    }

    [Fact]
    public void FangMovesTheAimOntoTheBunch()
    {
        (ulong, System.Numerics.Vector2)[] adds = [At(1, 100f, -400f), At(2, 108f, -400f)];
        (ulong, System.Numerics.Vector2)[] candidates = [At(1, 100f, -400f), At(2, 108f, -400f), At(9, 130f, -430f)];
        Assert.Equal(1ul, CrucibleAutoPilotRules.FangAim(adds, candidates, hardTarget: 9));
    }

    // Parting Blow reaches 8 y, the Fang 12 y: adds 9 y apart are a Fang but no Blow.
    [Fact]
    public void PartingBlowNeedsATighterBunch()
    {
        (ulong, System.Numerics.Vector2)[] adds = [At(1, 100f, -400f), At(2, 109f, -400f)];
        Assert.Equal(1ul, CrucibleAutoPilotRules.FangAim(adds, adds, hardTarget: 1));
        Assert.Equal(0ul, CrucibleAutoPilotRules.FangAim(adds, adds, hardTarget: 1, CrucibleAutoPilotRules.PartingBlowReachYalms));
    }

    // Four Seedlings on an arc in front of the Morbol: the Morbol (12 y off) catches none, the westernmost Seedling has the other three within 7 y.
    [Fact]
    public void TheMorbolsFirstSeedlingWaveIsBunchedAsItSpawns()
    {
        (ulong, System.Numerics.Vector2)[] seedlings =
            [At(1, 117.172f, -422.828f), At(2, 116f, -420f), At(3, 120f, -416f), At(4, 117.172f, -417.172f)];
        (ulong, System.Numerics.Vector2)[] candidates = [.. seedlings, At(9, 120f, -428f)];
        Assert.Equal(2ul, CrucibleAutoPilotRules.FangAim(seedlings, candidates, hardTarget: 9, CrucibleAutoPilotRules.PartingBlowReachYalms));
    }

    [Fact]
    public void PartingBlowCatchesABunchOnTheFamiliar()
    {
        (ulong, System.Numerics.Vector2)[] adds =
            [At(1, 115f, -418f), At(2, 116f, -419f), At(3, 114f, -417f), At(4, 117f, -416f), At(5, 115f, -421f)];
        Assert.Equal(3ul, CrucibleAutoPilotRules.FangAim(adds, adds, hardTarget: 3, CrucibleAutoPilotRules.PartingBlowReachYalms));
    }

    [Fact]
    public void FangIsNotSpentOnASingleAdd()
        => Assert.Equal(0ul, CrucibleAutoPilotRules.FangAim([At(1, 0f, 0f)], [At(1, 0f, 0f)], hardTarget: 1));

    // XBMItem rows: 77 G2 Beast Potion, 78 G3, 79 G4, 81 G2 Crucible Ash,
    // 108 Potion of Tempered Intensity (20), 110 Tempered Evasion (21), 166 Lily Simular (feed), 1 Belt of Constitution (gear).
    private static bool IsItem(int row) => row is >= 76 and <= 143;

    private static CrucibleShopOffer Offer(int row, int item, int price, bool sold = false) => new(row, item, price, sold);

    [Theory]
    [InlineData("130", 130)]
    [InlineData("64 (-50%)", 64)]
    [InlineData("1,200", 1200)]
    [InlineData("", null)]
    public void ShopPriceReadsTheNumberBeforeTheDiscount(string text, int? price)
        => Assert.Equal(price, CrucibleAutoPilotRules.ParsePrice(text));

    // G1 Beast Potion and Steelsting Tome are the two ends of the table.
    [Fact]
    public void CrucibleItemRowsMapToTheirIcons()
    {
        Assert.Equal(243136, 76 + CrucibleAutoPilotRules.CrucibleItemIconOffset);
        Assert.Equal(243203, 143 + CrucibleAutoPilotRules.CrucibleItemIconOffset);
        Assert.Equal(50, CrucibleAutoPilotRules.ShopRestorePct(79));
        Assert.Equal(0, CrucibleAutoPilotRules.ShopRestorePct(166));
    }

    // Shop layout: row 0's item at [4], its price at [5], sold at [7]; held rows at [157 + 5k].
    [Fact]
    public void ShopIndicesMatchTheRecording()
    {
        Assert.Equal(4, CrucibleAutoPilotRules.ShopItemIdIndex(0));
        Assert.Equal(5, CrucibleAutoPilotRules.ShopPriceIndex(0));
        Assert.Equal(7, CrucibleAutoPilotRules.ShopSoldIndex(0));
        Assert.Equal(79, CrucibleAutoPilotRules.ShopItemIdIndex(15));
        Assert.Equal(157, CrucibleAutoPilotRules.ShopHeldItemRowIndex(0));
    }

    [Fact]
    public void PotionsAreBoughtStrongestFirst()
    {
        CrucibleShopOffer[] offers =
            [Offer(0, 166, 10), Offer(1, 1, 10), Offer(2, 77, 72), Offer(3, 79, 158), Offer(4, 78, 113, sold: true), Offer(5, 81, 158), Offer(6, 108, 20)];
        Assert.Equal([3, 5, 2], CrucibleAutoPilotRules.ShopBuysForPotions(offers, tokens: 1000, itemsHeld: 0, IsItem));
        Assert.Equal([3], CrucibleAutoPilotRules.ShopBuysForPotions(offers, tokens: 1000, itemsHeld: 9, IsItem));
        Assert.Equal([2], CrucibleAutoPilotRules.ShopBuysForPotions(offers, tokens: 100, itemsHeld: 0, IsItem));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForPotions(offers, tokens: 1000, itemsHeld: 10, IsItem));
    }

    private static readonly System.Collections.Generic.Dictionary<int, string> GearEffects = new()
        { [1] = Belt, [2] = IceShield, [3] = RingOfCuring, [4] = ThunderAxe };

    private static bool IsShopGear(int id) => GearEffects.ContainsKey(id);

    // Scores: Ice Shield 45, Ring of Curing 30, Belt 20.
    [Fact]
    public void GearIsBoughtMostUsefulFirst()
    {
        CrucibleShopOffer[] offers = [Offer(0, 1, 300), Offer(1, 2, 500), Offer(2, 3, 400), Offer(3, 79, 158), Offer(4, 2, 100, sold: true)];
        Assert.Equal([1, 2, 0], CrucibleAutoPilotRules.ShopBuysForGear(offers, 1500, 0, IsShopGear, GearEffects.GetValueOrDefault));
    }

    [Fact]
    public void GearSkipsWhatItCannotAfford()
    {
        CrucibleShopOffer[] offers = [Offer(0, 1, 300), Offer(1, 2, 900), Offer(2, 3, 400)];
        Assert.Equal([2, 0], CrucibleAutoPilotRules.ShopBuysForGear(offers, 800, 0, IsShopGear, GearEffects.GetValueOrDefault));
    }

    [Fact]
    public void GearStopsAtTenHeld()
    {
        CrucibleShopOffer[] offers = [Offer(0, 1, 300), Offer(1, 2, 500), Offer(2, 3, 400)];
        Assert.Equal([1], CrucibleAutoPilotRules.ShopBuysForGear(offers, 1500, 9, IsShopGear, GearEffects.GetValueOrDefault));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForGear(offers, 1500, 10, IsShopGear, GearEffects.GetValueOrDefault));
        Assert.Equal(3, CrucibleAutoPilotRules.ShopBuysForGear(offers, 1500, null, IsShopGear, GearEffects.GetValueOrDefault).Count);
    }

    [Fact]
    public void GearThatHurtsIsNeverBought()
    {
        CrucibleShopOffer[] offers = [Offer(0, 5, 100)];
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForGear(offers, 1500, 0, _ => true, _ => "Damage Taken +10%"));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForGear(offers, 1500, 0, _ => true, _ => null));
    }

    // Fang rows: Fire 128, Ice 129, Vampiric 134, strongest first.
    [Fact]
    public void AFangIsBoughtForTheSiren()
    {
        CrucibleShopOffer[] offers = [Offer(0, 134, 68), Offer(1, 129, 45), Offer(2, 128, 45), Offer(3, 79, 158)];
        Assert.Equal([2, 3], CrucibleAutoPilotRules.ShopBuysForPotions(offers, 1000, 0, IsItem, wantFang: true));
        Assert.Equal([3], CrucibleAutoPilotRules.ShopBuysForPotions(offers, 1000, 0, IsItem, wantFang: false));
        Assert.Equal([1], CrucibleAutoPilotRules.ShopBuysForPotions([Offer(0, 128, 45, sold: true), Offer(1, 129, 45)], 50, 0, IsItem, wantFang: true));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForPotions(offers, 1000, 10, IsItem, wantFang: true));
    }

    // The slugs spawn spread over about 20 y, then crawl in to within 8 y of one slug.
    [Fact]
    public void TheTreantSlugsGetAFangOnceTheyHaveCrawledIn()
    {
        (ulong, System.Numerics.Vector2)[] spawned =
        [
            At(1, 126.9f, -416f), At(2, 120f, -428f), At(3, 135.5f, -415.9f),
            At(4, 104.5f, -424.1f), At(5, 133.9f, -428f), At(6, 104f, -420f),
        ];
        Assert.Equal(0ul, CrucibleAutoPilotRules.FangAim(spawned, spawned, hardTarget: 1));

        (ulong, System.Numerics.Vector2)[] crawledIn =
        [
            At(1, 120f, -424f), At(2, 121f, -426f), At(3, 124f, -421f),
            At(4, 115f, -423f), At(5, 126f, -427f),
        ];
        Assert.Equal(1ul, CrucibleAutoPilotRules.FangAim(crawledIn, crawledIn, hardTarget: 1));
    }

    [Fact]
    public void ALoneTreantSlugGetsNoFang()
    {
        (ulong, System.Numerics.Vector2)[] last = [At(1, 120f, -424f)];
        Assert.Equal(0ul, CrucibleAutoPilotRules.FangAim(last, last, hardTarget: 1));
    }

    // Slugs stall 8 y apart: a Fang reaches them all, a Parting Blow's 7 y does not.
    [Fact]
    public void SlugsAtEightYalmsAreAFangsNotAPartingBlows()
    {
        (ulong, System.Numerics.Vector2)[] slugs = [At(1, 120f, -424f), At(2, 128f, -424f), At(3, 112f, -424f)];
        Assert.Equal(1ul, CrucibleAutoPilotRules.FangAim(slugs, slugs, hardTarget: 1));
        Assert.Equal(0ul, CrucibleAutoPilotRules.FangAim(slugs, slugs, hardTarget: 1, CrucibleAutoPilotRules.PartingBlowReachYalms));
    }

    // BNpcName 14618 is the Treant, 14619 its slugs.
    [Fact]
    public void TreantAndSlugNameIds()
    {
        Assert.Equal(14618u, Daedalus.Rotation.ArtemisCore.Helpers.ArtemisCooldownRules.TreantPieceNameId);
        Assert.Equal(14619u, Daedalus.Rotation.ArtemisCore.Helpers.ArtemisCooldownRules.SlugPieceNameId);
    }

    // Never in the final boss's battle: its win ends the board.
    [Fact]
    public void EyesAreForBattlesThatPaySpoils()
    {
        var trash = new CrucibleEnemy(14564, "cavalier piece", 2, false, default, [], []);
        var boss = new CrucibleEnemy(14592, "guttler", 1, true, default, [], []);
        Assert.True(CrucibleAutoPilotRules.ShouldUseEyes(legendary: false, trash));
        Assert.False(CrucibleAutoPilotRules.ShouldUseEyes(legendary: true, trash));
        Assert.False(CrucibleAutoPilotRules.ShouldUseEyes(legendary: false, boss));
        Assert.False(CrucibleAutoPilotRules.ShouldUseEyes(legendary: false, null));
    }

    // A refused Eye ("Cannot execute at this time.") stays on the HUD.
    [Fact]
    public void ARefusedEyeIsPressedAgain()
    {
        Assert.Null(CrucibleAutoPilotRules.PotionOutcome(heldWhenPressed: 1, heldNow: 1, secondsSincePress: 0.5));
        Assert.False(CrucibleAutoPilotRules.PotionOutcome(1, 1, CrucibleAutoPilotRules.PotionConfirmSeconds));
        Assert.True(CrucibleAutoPilotRules.PotionOutcome(1, 0, 0.5));
        Assert.True(CrucibleAutoPilotRules.EyeMaxTries >= 2);
    }

    // 243160 is the Thief's Eye, 243161 the Merchant's.
    [Fact]
    public void EachEyeOnceABattle()
    {
        uint[] held = [243138, 243161, 0, 243160, 243160];
        Assert.Equal(1, CrucibleAutoPilotRules.PickEye(held, new System.Collections.Generic.HashSet<uint>()));
        Assert.Equal(3, CrucibleAutoPilotRules.PickEye(held, new System.Collections.Generic.HashSet<uint> { 243161 }));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickEye(held, new System.Collections.Generic.HashSet<uint> { 243160, 243161 }));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickEye([243138, 243188], new System.Collections.Generic.HashSet<uint>()));
    }

    // Habitual Hoarder pays 1,000, Coin Clutcher 500.
    [Fact]
    public void HoarderBuysTheCheapestAtTheLastShop()
    {
        CrucibleShopOffer[] offers = [Offer(0, 166, 5), Offer(1, 79, 158), Offer(2, 108, 20), Offer(3, 110, 21), Offer(4, 77, 72)];
        Assert.Equal([2, 3], CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 1500, itemsHeld: 8, IsItem, shopAhead: false, 1000, 500, 500));
    }

    [Fact]
    public void HoarderWaitsAndNeverBuysHalfway()
    {
        CrucibleShopOffer[] offers = [Offer(0, 108, 20), Offer(1, 110, 21)];
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 1500, 8, IsItem, shopAhead: true, 1000, 500, 500));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 1500, 7, IsItem, shopAhead: false, 1000, 500, 500));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 30, 8, IsItem, shopAhead: false, 1000, 500, 500));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 1500, 10, IsItem, shopAhead: false, 1000, 500, 500));
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 1500, 8, IsItem, shopAhead: false, 0, 500, 500)); // board pays no Hoarder
    }

    // Dropping under 2,000 tokens also loses Rolling in Riches.
    [Fact]
    public void HoarderWeighsRollingInRiches()
    {
        CrucibleShopOffer[] offers = [Offer(0, 108, 20), Offer(1, 110, 21)];
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 2030, 8, IsItem, shopAhead: false, 1000, 500, 500));
        Assert.Equal([0, 1], CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 2030, 8, IsItem, shopAhead: false, 1000, 0, 500));
        Assert.Equal([0, 1], CrucibleAutoPilotRules.ShopBuysForHoarder(offers, 2100, 8, IsItem, shopAhead: false, 1000, 500, 500));
    }

    // Board 3's shops are on moves 3, 7R and 11.
    [Fact]
    public void OnlyTheLastShopHasNoShopAhead()
    {
        CrucibleStage[] route =
        [
            new(3, 0, CrucibleStageType.Shop, 0, []),
            new(7, 1, CrucibleStageType.Treasure, 0, []), new(7, 2, CrucibleStageType.Shop, 0, []),
            new(10, 1, CrucibleStageType.Random, 0, [new(CrucibleStageType.Enemy, 5), new(CrucibleStageType.Treasure, 0)]),
            new(11, 0, CrucibleStageType.Shop, 0, []),
            new(12, 0, CrucibleStageType.Boss, 1, []),
        ];
        Assert.True(CrucibleAutoPilotRules.ShopAhead(route, 3));
        Assert.True(CrucibleAutoPilotRules.ShopAhead(route, 7));
        Assert.False(CrucibleAutoPilotRules.ShopAhead(route, 11));
        Assert.False(CrucibleAutoPilotRules.ShopAhead(route, 10)); // short of the shop's row: it is the one on 11
        Assert.True(CrucibleAutoPilotRules.ShopAhead([], 11));
        Assert.True(CrucibleAutoPilotRules.ShopAhead(
            [new(4, 0, CrucibleStageType.Shop, 0, []), new(6, 0, CrucibleStageType.Random, 0, [new(CrucibleStageType.Shop, 0)])], 4));
    }

    // Guttler's board: G2 Antiparalysis over G1.
    [Fact]
    public void TheBossSerumIsTheBoardsResistance()
    {
        Assert.Equal([89, 88], CrucibleAutoPilotRules.BossSerumRows(3));
        Assert.Equal(87, CrucibleAutoPilotRules.BossSerumRows(4)[0]);
        Assert.Empty(CrucibleAutoPilotRules.BossSerumRows(2)); // the Second Board's boss needs none
    }

    [Fact]
    public void TheBestHeldSerumIsPickedOnceAFight()
    {
        uint g1 = 88 + CrucibleAutoPilotRules.CrucibleItemIconOffset, g2 = 89 + CrucibleAutoPilotRules.CrucibleItemIconOffset;
        Assert.Equal(2, CrucibleAutoPilotRules.PickBossSerum([243136, g1, g2], 3, new System.Collections.Generic.HashSet<uint>()));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickBossSerum([243136, g1, g2], 3, new System.Collections.Generic.HashSet<uint> { g2 }));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickBossSerum([g1, g2], 2, new System.Collections.Generic.HashSet<uint>()));
    }

    [Fact]
    public void OneSerumIsBoughtForTheBossWhenNoneIsHeld()
    {
        CrucibleShopOffer[] offers = [Offer(0, 88, 100), Offer(1, 89, 300), Offer(2, 79, 158)];
        Assert.Equal([1], CrucibleAutoPilotRules.ShopBuysForBossSerums(offers, 1000, [], 3));
        Assert.Equal([0], CrucibleAutoPilotRules.ShopBuysForBossSerums(offers, 200, [], 3));   // G2 too dear: G1
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForBossSerums(offers, 1000, [88], 3));     // one held already
        Assert.Empty(CrucibleAutoPilotRules.ShopBuysForBossSerums(offers, 1000, [], 1));       // Board 1's serums aren't on offer
    }

    [Fact]
    public void TheSerumGoesAtTheFinalBossOffLegendary()
    {
        var boss = new CrucibleEnemy(14592, "Guttler the Gutter", 1, true, CrucibleElement.None, [5, 5, 5, 5, 5], []);
        Assert.True(CrucibleAutoPilotRules.ShouldUseBossSerum(false, true, boss));
        Assert.False(CrucibleAutoPilotRules.ShouldUseBossSerum(true, true, boss));
        Assert.False(CrucibleAutoPilotRules.ShouldUseBossSerum(false, false, boss));
        Assert.False(CrucibleAutoPilotRules.ShouldUseBossSerum(false, true, boss with { IsFinalBoss = false }));
    }

    private const string BlackCowl = "Maximum HP +6%\nEvasion +8%\nSleep Resistance +100%";
    private const string HerosCrown = "Maximum HP +30%\nDamage Dealt +18%\nGrants Excellence upon completing a combo with a beastmaster instinctual skill.";

    [Fact]
    public void TheFirstBoardWantsSleepAndPoisonResistanceForPasDeSeul()
    {
        Assert.Equal(["Sleep", "Poison"], CrucibleAutoPilotRules.WantedResistances(1));
        Assert.Equal([95, 94, 87, 86], CrucibleAutoPilotRules.BossSerumRows(1)); // G2, G1 Antisleep; G2, G1 Antipoison
    }

    [Fact]
    public void GearResistancesAreRead()
    {
        Assert.Equal(["Petrification", "Blind", "Paralysis"], CrucibleAutoPilotRules.ResistancesOf(CrimsonRibbon));
        Assert.Equal(["Sleep"], CrucibleAutoPilotRules.ResistancesOf(BlackCowl));
        Assert.Empty(CrucibleAutoPilotRules.ResistancesOf(HerosCrown));
        Assert.Empty(CrucibleAutoPilotRules.ResistancesOf(null));
    }

    [Fact]
    public void AResistanceAlreadyHeldIsNoLongerWanted()
    {
        Assert.Equal(["Poison"], CrucibleAutoPilotRules.WantedResistancesLeft(1, [BlackCowl, HerosCrown]));
        Assert.Empty(CrucibleAutoPilotRules.WantedResistancesLeft(1, [BlackCowl, AngelRobe]));
        Assert.Equal(["Sleep", "Poison"], CrucibleAutoPilotRules.WantedResistancesLeft(1, []));
    }

    [Fact]
    public void TheFinalBossResistanceOutscoresAPlainStatPiece()
    {
        var wanted = CrucibleAutoPilotRules.WantedResistances(1);
        Assert.True(CrucibleAutoPilotRules.TreasureScore(BlackCowl, wanted) > CrucibleAutoPilotRules.TreasureScore(HerosCrown, wanted));
        Assert.True(CrucibleAutoPilotRules.TreasureScore(AngelRobe, wanted) > CrucibleAutoPilotRules.TreasureScore(HerosCrown, wanted));
    }

    [Fact]
    public void TheShopBuysEachResistanceOnce()
    {
        // Two sleep pieces on offer: the second scores as plain stats once the first is bought.
        var effects = new System.Collections.Generic.Dictionary<int, string>
        {
            [1] = BlackCowl, [2] = "Maximum HP +1%\nSleep Resistance +100%", [3] = AngelRobe,
        };
        CrucibleShopOffer[] offers = [Offer(0, 1, 100), Offer(1, 2, 100), Offer(2, 3, 100)];
        var buys = CrucibleAutoPilotRules.ShopBuysForGear(offers, 200, 0, effects.ContainsKey, effects.GetValueOrDefault,
            CrucibleAutoPilotRules.WantedResistances(1));
        Assert.Equal([2, 0], buys); // Angel Robe, Black Cowl; the second sleep piece is left
    }

    // Temporal Sand sells for 315 tokens; every item nothing uses is sold too.

    [Fact]
    public void TemporalSandIsSoldFromItsSlot()
        => Assert.Equal(2, CrucibleAutoPilotRules.ShopSellSlot([78, 128, CrucibleAutoPilotRules.TemporalSandRow, 115, 0, 0, 0, 0, 0, 0], 1));

    [Fact]
    public void AnItemNothingUsesIsSold()
    {
        Assert.Equal(3, CrucibleAutoPilotRules.ShopSellSlot([78, 128, 0, 115, 0, 0, 0, 0, 0, 0], 1)); // Crucible Feather
        Assert.Equal(-1, CrucibleAutoPilotRules.ShopSellSlot([78, 128, 0, 0, 0, 0, 0, 0, 0, 0], 1));
        Assert.Equal(-1, CrucibleAutoPilotRules.ShopSellSlot([], 1));
    }

    [Fact]
    public void TheSellPromptIsConfirmedOnlyWhenWeSold()
    {
        const string prompt = "Sell the pinch of temporal sand for 315 territory tokens?";
        Assert.True(CrucibleAutoPilotRules.ShouldConfirm(prompt, "Sell the "));
        Assert.False(CrucibleAutoPilotRules.ShouldConfirm(prompt, "Purchase the "));
        Assert.False(CrucibleAutoPilotRules.ShouldConfirm(prompt, null));
    }

    // Doom-on-self gear (the Demonic Helm) is never taken or bought.

    [Fact]
    public void TheDemonicHelmIsDoomOnSelfAndOtherSelfEffectsAreNot()
    {
        Assert.True(CrucibleAutoPilotRules.InflictsDoomOnSelf(DemonicHelm));
        Assert.False(CrucibleAutoPilotRules.InflictsDoomOnSelf(ThunderAxe));
        Assert.False(CrucibleAutoPilotRules.InflictsDoomOnSelf("Maximum HP +10%\nDamage Taken -5%\nDoom Resistance +100%"));
        Assert.False(CrucibleAutoPilotRules.InflictsDoomOnSelf(null));
    }

    [Fact]
    public void DoomOnSelfGearIsNeverBought()
    {
        var effects = new System.Collections.Generic.Dictionary<int, string> { [1] = Belt, [5] = DemonicHelm };
        CrucibleShopOffer[] offers = [Offer(0, 5, 100), Offer(1, 1, 300)];
        Assert.Equal([1], CrucibleAutoPilotRules.ShopBuysForGear(offers, 5000, 0, effects.ContainsKey, effects.GetValueOrDefault));
    }

    [Fact]
    public void ACofferNeverPicksDoomOnSelfGear()
    {
        Assert.Equal(1, CrucibleAutoPilotRules.PickTreasure([5, 6], id => id == 5 ? DemonicHelm : ThunderAxe));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickTreasure([5], _ => DemonicHelm));
    }

    [Fact]
    public void ACofferOfOnlyDoomOnSelfGearIsClosed()
    {
        bool Doom(int id) => CrucibleAutoPilotRules.InflictsDoomOnSelf(id == 5 ? DemonicHelm : Belt);
        Assert.True(CrucibleAutoPilotRules.CloseCofferForNameday([5, 0], Doom));
        Assert.True(CrucibleAutoPilotRules.CloseCofferForNameday([1, 5], Doom, new System.Collections.Generic.HashSet<int> { 0 }));
        Assert.False(CrucibleAutoPilotRules.CloseCofferForNameday([1, 5], Doom));
    }

    [Fact]
    public void SpoilsLeaveDoomOnSelfGear()
    {
        bool TakeableGear(int id) => id is 1 or 5 && !CrucibleAutoPilotRules.InflictsDoomOnSelf(id == 5 ? DemonicHelm : Belt);
        Assert.Equal(1, CrucibleAutoPilotRules.PickLoot([5, 1], TakeableGear, _ => false, takeGear: true, takeItems: false, itemsHeld: 0));
        Assert.Equal(-1, CrucibleAutoPilotRules.PickLoot([5], TakeableGear, _ => false, takeGear: true, takeItems: true, itemsHeld: 0));
    }
}

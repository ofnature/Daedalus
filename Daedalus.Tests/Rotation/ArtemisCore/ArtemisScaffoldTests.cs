using System;
using System.Linq;
using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

public sealed class ArtemisScaffoldTests
{
    // 20 actions read off ClassJob 43; the Lv41-50 actions are not in the catalog yet.
    [Fact]
    public void TheCatalogMatchesWhatTheClientReported()
    {
        Assert.Equal(20, BSTActions.All.Count);
        Assert.All(BSTActions.All, a => Assert.NotEqual(0u, a.ActionId));
        Assert.All(BSTActions.All, a => Assert.False(string.IsNullOrWhiteSpace(a.Name)));
    }

    [Fact]
    public void NoPotencyInTheCatalogIsAGuess()
    {
        Assert.Equal(100, BSTActions.ById(44879)!.Value.Potency);  // Smash Axe
        Assert.Equal(220, BSTActions.ById(44893)!.Value.Potency);  // Shield Charge

        // The tooltips hold two potencies behind a level check: from level 38 they are 160 and 300.
        // The First Board syncs to 30, the Second to 40.
        Assert.Equal(100, BSTActions.ById(44879)!.Value.PotencyAt(37));
        Assert.Equal(160, BSTActions.ById(44879)!.Value.PotencyAt(38));
        Assert.Equal(220, BSTActions.ById(44893)!.Value.PotencyAt(30));
        Assert.Equal(300, BSTActions.ById(44893)!.Value.PotencyAt(40));
        Assert.Equal(500, BSTActions.ById(44883)!.Value.ComboPotency);            // no level check on the rest
        Assert.Equal(260, BSTActions.ById(44883)!.Value.PotencyAt(50));

        // Shield Charge is a 20 y forward rush with a 6 y burst: a dash, so it must go through the leap safety.
        var charge = BSTActions.ById(44893)!.Value;
        Assert.Equal(BstArchetype.GapCloser, charge.Archetype);
        Assert.Equal(20f, charge.RangeYalms);
        Assert.Equal(6f, charge.EffectRadiusYalms);
    }

    [Fact]
    public void EveryClassificationResolvesToAKinshipEffect()
    {
        foreach (var c in Enum.GetValues<BeastClassification>())
        {
            var effect = BSTActions.KinshipEffectFor(c);
            if (c == BeastClassification.Unknown)
                Assert.Equal("unknown", effect);
            else
                Assert.NotEqual("unknown", effect);
        }
    }

    [Fact]
    public void TheComboChainGrantsTheTpThatGatesInstinctualSkills()
    {
        Assert.Equal(0, BSTActions.ById(44879)!.Value.ComboTpGain);    // Smash Axe, the starter
        Assert.Equal(13, BSTActions.ById(44883)!.Value.ComboTpGain);   // Axeblade Bite
        Assert.Equal(15, BSTActions.ById(44885)!.Value.ComboTpGain);   // Shieldsplitter

        // Nothing outside the combo chain generates TP this way.
        Assert.All(
            BSTActions.All.Where(a => a.Archetype != BstArchetype.ComboWeaponskill),
            a => Assert.Equal(0, a.ComboTpGain));
    }

    // Instinctual skills share no recast with other actions: their 5 s recast runs beside the 2.5 s chain,
    // so they are dispatched like oGCDs.
    [Fact]
    public void InstinctualSkillsDoNotConsumeTheGcd()
    {
        Assert.All(
            BSTActions.All.Where(a => a.Archetype == BstArchetype.Instinctual),
            a =>
            {
                Assert.True(a.IndependentRecast);
                Assert.Equal(5f, a.RecastSeconds);
            });

        // The combo chain is ordinary 2.5 s GCDs on the global recast.
        Assert.All(
            BSTActions.All.Where(a => a.Archetype == BstArchetype.ComboWeaponskill),
            a =>
            {
                Assert.False(a.IndependentRecast);
                Assert.Equal(2.5f, a.RecastSeconds);
            });
    }

    // The combo chain feeds the player's TP (13/15), Parting Blow the familiar's (24); Trick spends the familiar's.
    [Fact]
    public void ThePlayerAndFamiliarTpGainsAreDistinct()
    {
        Assert.Equal(24, BSTActions.PartingBlowFamiliarTpGain);
        Assert.NotEqual(BSTActions.PartingBlowFamiliarTpGain, BSTActions.ById(44885)!.Value.ComboTpGain);
    }

    [Fact]
    public void ThePetOrdersAreRangedNotMelee()
    {
        Assert.Equal(30f, BSTActions.ById(47093)!.Value.RangeYalms);   // Trick
        Assert.Equal(25f, BSTActions.ById(44891)!.Value.RangeYalms);   // Parting Blow
        Assert.Equal(8f, BSTActions.ById(44891)!.Value.EffectRadiusYalms);

        Assert.All(
            BSTActions.All.Where(a => a.Archetype is BstArchetype.ComboWeaponskill or BstArchetype.Instinctual),
            a => Assert.Equal(3f, a.RangeYalms));
    }

    [Fact]
    public void EachAffinityHasExactlyOneInstinctualSkill()
    {
        foreach (var affinity in new[]
                 {
                     InstinctAffinity.Volant, InstinctAffinity.Rampant,
                     InstinctAffinity.Durant, InstinctAffinity.Eldritch,
                 })
        {
            var matches = BSTActions.All
                .Where(a => a.Archetype == BstArchetype.Instinctual && a.Affinity == affinity)
                .ToList();
            Assert.True(matches.Count == 1, $"{affinity}: expected 1 skill, found {matches.Count}");
        }
    }

    // Three separate Battlehorn actions, unlocking at 1, 10 and 20.
    [Fact]
    public void ThereAreThreeBattlehornActions()
    {
        var horns = BSTActions.All
            .Where(a => a.Archetype == BstArchetype.Battlehorn)
            .OrderBy(a => a.MinLevel)
            .ToList();

        Assert.Equal(3, horns.Count);
        Assert.Equal(new byte[] { 1, 10, 20 }, horns.Select(h => h.MinLevel).ToArray());
    }

    [Fact]
    public void BeastmasterIsRegisteredAsALimitedJob()
    {
        Assert.Equal(43u, JobRegistry.Beastmaster);
        Assert.True(JobRegistry.IsLimitedJob(JobRegistry.Beastmaster));
        Assert.True(JobRegistry.IsLimitedJob(JobRegistry.BlueMage));
        Assert.False(JobRegistry.IsLimitedJob(JobRegistry.Samurai));
    }

    // Kept out of IsMeleeDps on purpose: it gates positional and boundary-camp logic for content this job cannot enter.
    [Fact]
    public void BeastmasterIsNotTreatedAsAnOrdinaryMeleeDps()
    {
        Assert.False(JobRegistry.IsMeleeDps(JobRegistry.Beastmaster));
        Assert.False(JobRegistry.IsDps(JobRegistry.Beastmaster));
    }

    [Theory]
    [InlineData(JobRegistry.Beastmaster)]
    [InlineData(JobRegistry.BlueMage)]
    public void LimitedJobs_SuppressContentAutomation(uint jobId)
    {
        Assert.True(LimitedJobContentPolicy.IsContentRestricted(jobId));
        Assert.False(LimitedJobContentPolicy.AllowsDutyAutomation(jobId));
        Assert.False(LimitedJobContentPolicy.AllowsContentOverrides(jobId));
        Assert.False(LimitedJobContentPolicy.AllowsRoleActions(jobId));
        Assert.False(LimitedJobContentPolicy.AllowsPartyCoordination(jobId));
        Assert.NotEqual(string.Empty, LimitedJobContentPolicy.DescribeSuppression(jobId));
    }

    [Theory]
    [InlineData(JobRegistry.Samurai)]
    [InlineData(JobRegistry.WhiteMage)]
    [InlineData(999u)]
    public void EverythingElse_IsUnrestricted(uint jobId)
    {
        Assert.False(LimitedJobContentPolicy.IsContentRestricted(jobId));
        Assert.True(LimitedJobContentPolicy.AllowsDutyAutomation(jobId));
        Assert.Equal(string.Empty, LimitedJobContentPolicy.DescribeSuppression(jobId));
    }

    // The cycle from the tooltips: Volant, Rampant, Durant, Eldritch, then Volant again.
    [Theory]
    [InlineData(InstinctAffinity.Volant, InstinctAffinity.Rampant)]
    [InlineData(InstinctAffinity.Rampant, InstinctAffinity.Durant)]
    [InlineData(InstinctAffinity.Durant, InstinctAffinity.Eldritch)]
    [InlineData(InstinctAffinity.Eldritch, InstinctAffinity.Volant)]
    public void TheCycleFollowsTheTooltipsAndWraps(InstinctAffinity from, InstinctAffinity to)
        => Assert.Equal(to, BSTActions.NextInCycle(from));

    // Rampant after Volant and Eldritch after Durant are Sunstrider; Durant after Rampant and
    // Volant after Eldritch are Moonstalker.
    [Theory]
    [InlineData(InstinctAffinity.Volant, InstinctAffinity.Rampant, IntentionalCombo.Sunstrider)]
    [InlineData(InstinctAffinity.Durant, InstinctAffinity.Eldritch, IntentionalCombo.Sunstrider)]
    [InlineData(InstinctAffinity.Rampant, InstinctAffinity.Durant, IntentionalCombo.Moonstalker)]
    [InlineData(InstinctAffinity.Eldritch, InstinctAffinity.Volant, IntentionalCombo.Moonstalker)]
    public void TheTwoCombosAlternate(InstinctAffinity from, InstinctAffinity to, IntentionalCombo expected)
        => Assert.Equal(expected, BSTActions.ComboFor(from, to));

    [Fact]
    public void OffCycleScoresNoIntentionalCombo()
        => Assert.Equal(IntentionalCombo.None,
            BSTActions.ComboFor(InstinctAffinity.Volant, InstinctAffinity.Eldritch));

    private static ArtemisInstinctTracker Tracker(out Action<double> advance)
    {
        var now = new DateTime(2026, 9, 8, 12, 0, 0, DateTimeKind.Utc);
        var t = new ArtemisInstinctTracker { UtcNow = () => now };
        advance = seconds => now = now.AddSeconds(seconds);
        return t;
    }

    [Fact]
    public void AFreshChainWantsNothingInParticular()
    {
        var t = Tracker(out _);
        Assert.False(t.IsWindowOpen);
        Assert.Equal(InstinctAffinity.None, t.PreferredNext);
        // Opening a chain is not an Intentional Combo: there is nothing to chain from.
        Assert.False(t.WouldBeIntentional(InstinctAffinity.Volant));
    }

    [Fact]
    public void ClockwiseScoresTheIntentionalCombo()
    {
        var t = Tracker(out var advance);
        t.Record(InstinctAffinity.Volant);
        advance(1.0);

        Assert.True(t.IsWindowOpen);
        Assert.Equal(InstinctAffinity.Rampant, t.PreferredNext);
        Assert.True(t.WouldBeIntentional(InstinctAffinity.Rampant));
    }

    [Fact]
    public void OffOrderStillCombos()
    {
        var t = Tracker(out var advance);
        t.Record(InstinctAffinity.Volant);
        advance(1.0);

        Assert.False(t.WouldBeIntentional(InstinctAffinity.Durant));
        Assert.True(t.WouldCombo(InstinctAffinity.Durant));
    }

    [Fact]
    public void TheWindowLapses()
    {
        var t = Tracker(out var advance);
        t.Record(InstinctAffinity.Volant);
        advance(ArtemisInstinctTracker.WindowSeconds + 0.1);

        Assert.False(t.IsWindowOpen);
        Assert.Equal(InstinctAffinity.None, t.LastAffinity);
        Assert.False(t.WouldCombo(InstinctAffinity.Rampant));
    }

    // Every Heart tooltip states "Duration: 7s".
    [Fact]
    public void TheWindowLengthComesFromTheData()
    {
        Assert.True(ArtemisInstinctTracker.WindowSecondsIsConfirmed);
        Assert.Equal(BSTActions.HeartDurationSeconds, ArtemisInstinctTracker.WindowSeconds);
    }

    // An unread roster is unknown, a separate state from an empty one.
    [Fact]
    public void AnUnreadRosterSaysUnknownRatherThanEmpty()
    {
        var state = new ArtemisBattlehornState();
        Assert.False(state.IsPopulatedFromGame);
        Assert.Contains("unknown", state.Describe("Ziz", true), StringComparison.OrdinalIgnoreCase);
    }

    private static ArtemisBattlehornState ReadRoster()
    {
        var state = new ArtemisBattlehornState();
        state.SetRoster(
            new BattlehornSlot(21, string.Empty, BeastClassification.Unknown),
            BattlehornSlot.Empty, BattlehornSlot.Empty);
        return state;
    }

    // The state only learns of a summon by seeing the Battlehorn cast; the readout goes by what is in the world.
    [Fact]
    public void TheReadoutNamesTheFamiliarThatIsOutWithoutEverSeeingItSummoned()
    {
        var line = ReadRoster().Describe("Ziz", oneWithNature: true);
        Assert.Contains("Ziz out", line);
        Assert.Contains("ready", line);
        Assert.DoesNotContain("none out", line);
    }

    [Fact]
    public void TheReadoutSaysSpentOnceOneWithNatureIsGone()
        => Assert.Contains("spent", ReadRoster().Describe("Ziz", oneWithNature: false));

    [Fact]
    public void TheReadoutSaysNoneOutOnlyWhenNothingIsOut()
    {
        var line = ReadRoster().Describe(null, oneWithNature: false);
        Assert.Contains("none out", line);
        Assert.DoesNotContain("spent", line);
    }

    [Fact]
    public void AWitnessedSummonDoesNotOutliveTheFamiliar()
    {
        var state = ReadRoster();
        state.OnSummoned(0);
        Assert.Contains("none out", state.Describe(null, oneWithNature: false));
    }

    [Fact]
    public void SummoningRefreshesTheOncePerSummonBudget()
    {
        var state = new ArtemisBattlehornState();
        state.SetRoster(
            new BattlehornSlot(1001, "Dodo", BeastClassification.Cloudkin),
            BattlehornSlot.Empty,
            BattlehornSlot.Empty);

        state.OnSummoned(0);
        Assert.True(state.TemperedReleaseAvailable);
        Assert.True(state.BorrowAvailable);

        state.MarkTemperedReleaseUsed();
        state.MarkBorrowUsed();
        Assert.False(state.TemperedReleaseAvailable);
        Assert.False(state.BorrowAvailable);

        // A swap is a rotational decision precisely because it refreshes the budget.
        state.OnSummoned(0);
        Assert.True(state.TemperedReleaseAvailable);
        Assert.True(state.BorrowAvailable);
    }

    [Fact]
    public void RetreatingClearsTheActiveBeastAndItsBudget()
    {
        var state = new ArtemisBattlehornState();
        state.SetRoster(
            new BattlehornSlot(1001, "Dodo", BeastClassification.Cloudkin),
            BattlehornSlot.Empty,
            BattlehornSlot.Empty);
        state.OnSummoned(0);
        Assert.NotNull(state.Active);

        state.OnRetreated();

        Assert.Null(state.Active);
        Assert.False(state.TemperedReleaseAvailable);
        Assert.False(state.BorrowAvailable);
    }

    [Fact]
    public void ClassificationTravelsWithTheSlot()
    {
        var state = new ArtemisBattlehornState();
        state.SetRoster(
            new BattlehornSlot(2002, "Coeurl", BeastClassification.Beastkin),
            BattlehornSlot.Empty,
            BattlehornSlot.Empty);
        state.OnSummoned(0);

        // Classification selects the Borrow action.
        Assert.Equal(BeastClassification.Beastkin, state.Active!.Value.Classification);
    }
}

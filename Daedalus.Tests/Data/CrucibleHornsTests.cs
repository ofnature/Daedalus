using System.Linq;
using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Data;

public class CrucibleHornsTests
{
    private static CrucibleEnemy Enemy(uint nameId, string name, int battle, CrucibleElement weakness) =>
        new(nameId, name, battle, battle == 6, weakness, [1, 1, 1, 1, 1], []);

    private static readonly CrucibleBoard Board = new(
        1, 1088, 1339, "First Board of the Unbroken", 30, [6, 1, 2, 5], null,
        [
            new CrucibleStage(1, 0, CrucibleStageType.Enemy, 1, []),
            new CrucibleStage(2, 1, CrucibleStageType.Enemy, 2, []),
            new CrucibleStage(6, 0, CrucibleStageType.Elite, 5, []),
            new CrucibleStage(9, 0, CrucibleStageType.Boss, 6, []),
        ],
        RosterCap: 10);

    private static readonly CrucibleIndex Index = new(
        [Board],
        [
            Enemy(14531, "bone knight", 1, CrucibleElement.Blunt),
            Enemy(14533, "arch demon piece", 2, CrucibleElement.Lightning),
            Enemy(14538, "ogre piece", 5, CrucibleElement.Wind),
            Enemy(14539, "wisp piece", 5, CrucibleElement.Water),
            Enemy(14541, "Pas de Seul", 6, CrucibleElement.Piercing),
        ]);

    private static CrucibleTeamMember M(int petId, bool alive = true, int rank = 0, float health = 1f) => new(petId, alive, rank, health);

    // A team of five, in the order the horn screen lists it: Goobbue (blunt), Buffalo (blunt), Opo-opo (blunt),
    // Coblyn (lightning), Vulture (wind).
    private static readonly CrucibleTeamMember[] Team = [M(30), M(26), M(5), M(7), M(11)];

    [Fact]
    public void TheBattlesWeaknessGetsTheHorns()
    {
        var picks = CrucibleHornPlan.Pick(Index, Board, 1, Team);
        Assert.Equal(3, picks.Count);
        Assert.All(picks, p => Assert.Equal(CrucibleElement.Blunt, BstFamiliarAttacks.Of(Team[p].PetId)));
    }

    [Fact]
    public void TheMatchGoesFirstAndTheHornsAreStillFilled()
    {
        var picks = CrucibleHornPlan.Pick(Index, Board, 2, Team);
        Assert.Equal(3, picks[0]); // Coblyn's position
        Assert.Equal(3, picks.Count);
    }

    [Fact]
    public void AFallenFamiliarIsSkipped()
    {
        CrucibleTeamMember[] team = [M(30), M(26, alive: false), M(5), M(7), M(11)];
        Assert.DoesNotContain(1, CrucibleHornPlan.Pick(Index, Board, 1, team));
    }

    [Fact]
    public void NobodyLeftMeansNoPicks()
        => Assert.Empty(CrucibleHornPlan.Pick(Index, Board, 1, [M(30, false), M(26, false)]));

    [Fact]
    public void TheFinalBossGetsTheBugTeamInHornOrder()
    {
        CrucibleTeamMember[] team = [M(10), M(30), M(44), M(16)]; // Wespe, Goobbue, Damselfly, Mantis
        Assert.Equal([2, 3, 0], CrucibleHornPlan.Pick(Index, Board, 6, team)); // Damselfly > Mantis > Wespe
    }

    [Fact]
    public void WithoutTheWholeBugTeamTheWeaknessDecides()
    {
        CrucibleTeamMember[] team = [M(10), M(30), M(44), M(16, alive: false)];
        Assert.Equal(0, CrucibleHornPlan.Pick(Index, Board, 6, team)[0]);
    }

    // The weakness match goes first, the rest by rank.
    [Fact]
    public void HornsTheWeaknessCannotFillGoToTheHighestRanks()
    {
        CrucibleTeamMember[] team = [M(37, rank: 1), M(35, rank: 1), M(44, rank: 8), M(7, rank: 1), M(30, rank: 5)];
        Assert.Equal([3, 2, 4], CrucibleHornPlan.Pick(Index, Board, 2, team)); // Coblyn (lightning), Damselfly 8, Goobbue 5
    }

    // HP does not refill between battles. A familiar under 35% goes behind every healthy one, even a lower-rank one.
    [Fact]
    public void AmongEqualRanksTheHealthierGoesFirst()
    {
        CrucibleTeamMember[] team = [M(7), M(30, rank: 5, health: 0.2f), M(26, rank: 5, health: 0.9f), M(12, rank: 1)];
        Assert.Equal([0, 2, 3], CrucibleHornPlan.Pick(Index, Board, 2, team));
    }

    [Fact]
    public void TheWeaknessStillComesBeforeRank()
    {
        CrucibleTeamMember[] team = [M(44, rank: 25), M(7, rank: 1)];
        Assert.Equal(1, CrucibleHornPlan.Pick(Index, Board, 2, team)[0]);
    }

    private static readonly CrucibleBoard Board2Like = Board with { RankCap = 10 }; // recommended rank 6

    [Fact]
    public void TheRecommendedRankIsTheBottomOfTheBand()
    {
        Assert.Equal(6, Board2Like.RecommendedRank);
        Assert.Equal(1, (Board with { RankCap = 5 }).RecommendedRank);
        Assert.Equal(0, Board.RecommendedRank);
    }

    // The first horn tanks: an under-rank weakness match moves to horn two behind the strongest beast.
    [Fact]
    public void AnUnderRankMatchGivesTheFirstHornToTheStrongest()
    {
        CrucibleTeamMember[] team = [M(7, rank: 4), M(44, rank: 9), M(30, rank: 7)]; // Coblyn hits the arch demon's lightning
        Assert.Equal([1, 0, 2], CrucibleHornPlan.Pick(Index, Board2Like, 2, team));
    }

    [Fact]
    public void AMatchNearTheRecommendedRankKeepsTheFirstHorn()
    {
        CrucibleTeamMember[] team = [M(7, rank: 5), M(44, rank: 9), M(30, rank: 7)];
        Assert.Equal(0, CrucibleHornPlan.Pick(Index, Board2Like, 2, team)[0]);
    }

    [Fact]
    public void NoStrongerBeastMeansTheMatchLeads()
    {
        CrucibleTeamMember[] team = [M(7, rank: 4), M(44, rank: 4), M(30, rank: 3)];
        Assert.Equal(0, CrucibleHornPlan.Pick(Index, Board2Like, 2, team)[0]);
    }

    // Ranks sync to the board's cap: on board 1 a rank-9 and a rank-5 beast are equals.
    [Fact]
    public void RanksAreComparedAsTheBoardSyncsThem()
    {
        var board1Like = Board with { RankCap = 5 };
        Assert.Equal(5, CrucibleHornPlan.EffectiveRank(board1Like, M(44, rank: 9)));
        CrucibleTeamMember[] team = [M(12, rank: 5, health: 0.9f), M(44, rank: 9, health: 0.5f)];
        Assert.Equal(0, CrucibleHornPlan.Pick(Index, board1Like, 2, team)[0]); // equal at 5: the healthier leads
    }

    [Fact]
    public void AWornFamiliarGoesBehindTheHealthyOnes()
    {
        CrucibleTeamMember[] team = [M(7, rank: 5, health: 0.2f), M(44, rank: 4), M(30, rank: 4)]; // Coblyn hits it, but worn
        var picks = CrucibleHornPlan.Pick(Index, Board, 2, team);
        Assert.NotEqual(0, picks[0]);
        Assert.Equal(0, picks[2]);
    }

    [Fact]
    public void TheFirstHornTankIsHealthy()
    {
        CrucibleTeamMember[] team = [M(7, rank: 4), M(44, rank: 9, health: 0.1f), M(30, rank: 7)];
        Assert.Equal(2, CrucibleHornPlan.Pick(Index, Board2Like, 2, team)[0]); // Goobbue 7, not the worn Damselfly 9
    }

    [Fact]
    public void UnknownRanksLeaveTheWeaknessFirst()
    {
        CrucibleTeamMember[] team = [M(7), M(44), M(30)];
        Assert.Equal(0, CrucibleHornPlan.Pick(Index, Board2Like, 2, team)[0]);
    }

    [Fact]
    public void ThePlayersPicksGoFirst()
        => Assert.Equal([4, 3], CrucibleHornPlan.Pick(Index, Board, 1, Team, [11, 7]).Take(2));

    [Fact]
    public void AutoHornsAreFilledWithTheRecommendation()
    {
        var picks = CrucibleHornPlan.Pick(Index, Board, 1, Team, [11, 0, 0]);
        Assert.Equal(3, picks.Count);
        Assert.Equal(4, picks[0]); // Vulture, chosen
        Assert.All(picks.Skip(1), p => Assert.Equal(CrucibleElement.Blunt, BstFamiliarAttacks.Of(Team[p].PetId)));
    }

    [Fact]
    public void AFallenOrMissingPickIsPassedOver()
    {
        CrucibleTeamMember[] team = [M(30), M(26), M(5), M(7), M(11, alive: false)];
        var picks = CrucibleHornPlan.Pick(Index, Board, 1, team, [11, 44]);
        Assert.Equal(3, picks.Count);
        Assert.DoesNotContain(4, picks);
    }

    [Fact]
    public void ADuplicatePickTakesOneHorn()
        => Assert.Equal(3, CrucibleHornPlan.Pick(Index, Board, 1, Team, [7, 7, 7]).Distinct().Count());

    [Fact]
    public void NoPicksIsTheRecommendation()
        => Assert.Equal(CrucibleHornPlan.Recommend(Index, Board, 2, Team), CrucibleHornPlan.Pick(Index, Board, 2, Team, [0, 0, 0]));

    [Fact]
    public void WornPicksGiveWayToHealthyBeasts()
    {
        CrucibleTeamMember[] team = [M(44, health: 0.30f), M(16, health: 0.13f), M(30, health: 0.10f), M(26), M(5), M(7)];
        var picks = CrucibleHornPlan.Pick(Index, Board, 1, team, [44, 16, 30]);
        Assert.Equal(3, picks.Count);
        Assert.All(picks, p => Assert.True(team[p].Health >= CrucibleHornPlan.WornHealthPct));
    }

    [Fact]
    public void AHealthyPickStaysAndOnlyTheWornAreReplaced()
    {
        CrucibleTeamMember[] team = [M(44, health: 0.20f), M(16), M(30, health: 0.10f), M(26), M(5), M(7)];
        var picks = CrucibleHornPlan.Pick(Index, Board, 1, team, [44, 16, 30]);
        Assert.Equal(1, picks[0]); // Mantis, the healthy pick
        Assert.DoesNotContain(0, picks);
        Assert.DoesNotContain(2, picks);
    }

    [Fact]
    public void WithNoHealthySparesTheWornPicksStay()
    {
        CrucibleTeamMember[] team = [M(44, health: 0.30f), M(16, health: 0.13f), M(30, health: 0.10f)];
        Assert.Equal([0, 1, 2], CrucibleHornPlan.Pick(Index, Board, 1, team, [44, 16, 30]));
    }

    [Fact]
    public void HealthyPicksKeepTheirOrder()
        => Assert.Equal([4, 3], CrucibleHornPlan.Pick(Index, Board, 1, Team, [11, 7]).Take(2));

    [Fact]
    public void OneWornPickIsSwappedForAHealthySpare()
    {
        CrucibleTeamMember[] team = [M(44), M(16, health: 0.15f), M(30), M(26)];
        var picks = CrucibleHornPlan.Pick(Index, Board, 1, team, [44, 16, 30]);
        Assert.Equal(3, picks.Count);
        Assert.DoesNotContain(1, picks);
        Assert.Equal(0, picks[0]);
    }

    [Fact]
    public void PicksAreKeptPerBoardAndBattle()
        => Assert.NotEqual(CrucibleHornPlan.PickKey(Board, 1), CrucibleHornPlan.PickKey(Board with { Index = 2 }, 1));

    // AutoDuty picks its own horns; two pickers would undo each other.
    [Theory]
    [InlineData(true, "", true)]
    [InlineData(true, "Odysseus", true)]
    [InlineData(true, "AutoDuty", false)]
    [InlineData(false, "", false)]
    public void HornsYieldToAutoDuty(bool enabled, string source, bool expected)
        => Assert.Equal(expected, CrucibleHornPlan.ShouldSetHorns(enabled, source));

    [Fact]
    public void NothingToDoWhenTheHornsAlreadyMatch() => Assert.Empty(CrucibleHornPlan.Toggles([0, 1, 2], [0, 1, 2]));

    // Horn order is selection order.
    [Fact]
    public void AWrongSelectionIsClearedThenPickedInOrder()
        => Assert.Equal([0, 1, 2, 3, 4], CrucibleHornPlan.Toggles([1, 0], [2, 3, 4]));

    // Clicking a horn that is already selected takes it off.
    [Fact]
    public void ACorrectFirstHornIsKept()
        => Assert.Equal([2, 3], CrucibleHornPlan.Toggles([6], [6, 2, 3]));

    [Fact]
    public void OnlyTheWrongTailIsTakenOff()
        => Assert.Equal([5, 2, 3], CrucibleHornPlan.Toggles([6, 5], [6, 2, 3]));

    [Theory]
    [InlineData(new int[0], new[] { 6, 2, 3 })]
    [InlineData(new[] { 6 }, new[] { 6, 2, 3 })]
    [InlineData(new[] { 3, 2, 6 }, new[] { 6, 2, 3 })]
    [InlineData(new[] { 1, 4, 5 }, new[] { 6, 2, 3 })]
    [InlineData(new[] { 6, 2, 3 }, new[] { 6, 2 })]
    public void ClickingOneToggleAtATimeConverges(int[] start, int[] wanted)
    {
        var selected = start.ToList();
        for (var click = 0; click < 12; click++)
        {
            var toggles = CrucibleHornPlan.Toggles(selected, wanted);
            if (toggles.Count == 0)
                break;
            var position = toggles[0];
            if (!selected.Remove(position))
                selected.Add(position); // the game's toggle: off if on, else on at the end
        }

        Assert.Equal(wanted, selected);
    }

    [Fact]
    public void FromNothingItJustPicks() => Assert.Equal([3, 0, 1], CrucibleHornPlan.Toggles([], [3, 0, 1]));

    [Fact]
    public void TheRosterLeadsWithTheFinalBossTeam()
    {
        var captured = new System.Collections.Generic.HashSet<int> { 44, 16, 10, 30, 26, 5, 7, 11, 4 };
        var roster = CrucibleHornPlan.Roster(Index, Board, captured.Contains);
        Assert.Equal(["Damselfly", "Mantis", "Wespe"], roster.Take(3).Select(b => b.Name));
        Assert.Contains(roster, b => b.Name == "Coblyn"); // the arch demon's lightning
        Assert.True(roster.Count <= Board.RosterCap);
    }

    // Every battle's best match comes before any battle's second. The ogre needs none: the final team's Damselfly hits its wind.
    [Fact]
    public void TheRosterCoversEveryBattleBeforeGoingDeep()
    {
        var small = Board with { RosterCap = 5 };
        var captured = new System.Collections.Generic.HashSet<int> { 44, 16, 10, 30, 26, 5, 7, 11, 4 };
        var extra = CrucibleHornPlan.Roster(Index, small, captured.Contains).Skip(3).ToList();
        Assert.Contains(extra, b => b.Name == "Coblyn"); // arch demon: lightning
        Assert.Single(extra, b => BstFamiliarAttacks.Of(b.BestiaryNo) == CrucibleElement.Blunt); // bone knight
        Assert.DoesNotContain(extra, b => b.Name == "Vulture");
    }

    [Fact]
    public void SpareRoomGoesToSecondBeasts()
    {
        var captured = new System.Collections.Generic.HashSet<int> { 44, 16, 10, 30, 26, 5, 7, 11, 4 };
        var roster = CrucibleHornPlan.Roster(Index, Board with { RosterCap = 7 }, captured.Contains);
        Assert.Equal(7, roster.Count);
        Assert.True(roster.Count(b => BstFamiliarAttacks.Of(b.BestiaryNo) == CrucibleElement.Blunt) >= 2);
    }

    [Fact]
    public void TheRosterRespectsTheCap()
    {
        var small = Board with { RosterCap = 4 };
        var captured = new System.Collections.Generic.HashSet<int> { 44, 16, 10, 30, 26, 5, 7, 11, 4 };
        Assert.Equal(4, CrucibleHornPlan.Roster(Index, small, captured.Contains).Count);
    }

    [Fact]
    public void AnEmptyTeamGetsNoRecommendation() => Assert.Empty(CrucibleHornPlan.Recommend(Index, Board, 1, []));

    [Fact]
    public void FewerThanThreeStandingAllGoOn()
        => Assert.Equal([0], CrucibleHornPlan.Recommend(Index, Board, 1, [M(30), M(26, alive: false)]));

    [Fact]
    public void NeverMoreThanThreeHorns() => Assert.Equal(3, CrucibleHornPlan.Recommend(Index, Board, 1, Team).Count);

    [Fact]
    public void AnUnknownBattleIsFilledByRank()
    {
        CrucibleTeamMember[] team = [M(7, rank: 1), M(44, rank: 8), M(30, rank: 5), M(26, rank: 3)];
        Assert.Equal([1, 2, 3], CrucibleHornPlan.Recommend(Index, Board, 99, team));
    }

    // The later-caught beast has the stronger base: Goobbue (Lv12) over Buffalo (Lv9).
    [Fact]
    public void OnEqualRankAndHpTheLaterCaughtGoesFirst()
        => Assert.Equal([1, 0], CrucibleHornPlan.Recommend(Index, Board, 99, [M(26, rank: 5), M(30, rank: 5)]));

    [Fact]
    public void IdenticalMembersKeepTeamOrder()
        => Assert.Equal([0, 1], CrucibleHornPlan.Recommend(Index, Board, 99, [M(30), M(30)]));

    [Fact]
    public void ExactlyThirtyFivePercentIsNotWorn()
    {
        CrucibleTeamMember[] team = [M(7, rank: 5, health: CrucibleHornPlan.WornHealthPct), M(44, rank: 4), M(30, rank: 4)];
        Assert.Equal(0, CrucibleHornPlan.Recommend(Index, Board, 2, team)[0]);
    }

    [Fact]
    public void NoRankBandMeansNoFirstHornSwap()
    {
        CrucibleTeamMember[] team = [M(7, rank: 1), M(44, rank: 9)];
        Assert.Equal([0, 1], CrucibleHornPlan.Recommend(Index, Board, 2, team));
    }

    [Fact]
    public void WithEveryoneWornTheStrongestStillTanks()
    {
        CrucibleTeamMember[] team = [M(7, rank: 4, health: 0.2f), M(44, rank: 9, health: 0.1f), M(30, rank: 7, health: 0.3f)];
        Assert.Equal([1, 0, 2], CrucibleHornPlan.Recommend(Index, Board2Like, 2, team));
    }

    [Fact]
    public void ARankAboveTheCapCountsAsTheCap()
        => Assert.Equal(10, CrucibleHornPlan.EffectiveRank(Board2Like, M(44, rank: 25)));

    [Fact]
    public void NoCapLeavesTheRankAlone() => Assert.Equal(25, CrucibleHornPlan.EffectiveRank(Board, M(44, rank: 25)));

    [Fact]
    public void NothingCapturedMeansAnEmptyRoster() => Assert.Empty(CrucibleHornPlan.Roster(Index, Board, _ => false));

    [Fact]
    public void AnUnreadCapIsTenAndNoBeastTwice()
    {
        var roster = CrucibleHornPlan.Roster(Index, Board with { RosterCap = 0 }, _ => true);
        Assert.InRange(roster.Count, 1, 10);
        Assert.Equal(roster.Count, roster.Select(b => b.BestiaryNo).Distinct().Count());
    }

    [Fact]
    public void ARandomSpacesBattleIsCovered()
    {
        var board = Board with
        {
            Stages =
            [
                new CrucibleStage(1, 0, CrucibleStageType.Enemy, 1, []),
                new CrucibleStage(2, 0, CrucibleStageType.Random, 0,
                    [new CrucibleStageOption(CrucibleStageType.Treasure, 0), new CrucibleStageOption(CrucibleStageType.Enemy, 2)]),
                new CrucibleStage(9, 0, CrucibleStageType.Boss, 6, []),
            ],
        };
        var captured = new System.Collections.Generic.HashSet<int> { 44, 16, 10, 30, 7 };
        Assert.Contains(CrucibleHornPlan.Roster(Index, board, captured.Contains), b => b.Name == "Coblyn");
    }

    private static readonly System.Collections.Generic.HashSet<int> AllCaptured = [44, 16, 10, 30, 26, 5, 7, 11, 4];

    [Fact]
    public void TheClearRosterIsTheCoreThenCoverage()
    {
        int[] core = [26, 5, 44];
        var roster = CrucibleLevelPlan.ClearRoster(Index, Board, core, AllCaptured.Contains);
        Assert.Equal(core, roster.Take(3));
        Assert.Equal(roster.Count, roster.Distinct().Count());
        Assert.Contains(7, roster); // Coblyn, from the coverage picks
    }

    [Fact]
    public void OnADegreeTheDocumentedTeamLeadsTheRoster()
    {
        var roster = CrucibleLevelPlan.ClearRoster(Index, Board with { RosterCap = 5 }, [26, 5, 44], AllCaptured.Contains, [10, 16]);
        Assert.Equal([10, 16, 26, 5, 44], roster);
    }

    [Fact]
    public void TheClearRosterRespectsTheCap()
    {
        var roster = CrucibleLevelPlan.ClearRoster(Index, Board with { RosterCap = 4 }, [26, 5, 44], AllCaptured.Contains);
        Assert.Equal([26, 5, 44], roster.Take(3));
        Assert.Equal(4, roster.Count);
    }

    [Fact]
    public void ACapUnderTheCoreKeepsItsFirstPicks()
        => Assert.Equal([26, 5], CrucibleLevelPlan.ClearRoster(Index, Board with { RosterCap = 2 }, [26, 5, 44], AllCaptured.Contains));

    [Fact]
    public void AnUnreadClearCapIsTen()
        => Assert.InRange(CrucibleLevelPlan.ClearRoster(Index, Board with { RosterCap = 0 }, [26, 5, 44], _ => true).Count, 4, 10);

    [Fact]
    public void NoCoreIsJustTheCoverage()
        => Assert.Equal(
            CrucibleHornPlan.Roster(Index, Board, AllCaptured.Contains).Select(b => b.BestiaryNo),
            CrucibleLevelPlan.ClearRoster(Index, Board, [], AllCaptured.Contains));
}

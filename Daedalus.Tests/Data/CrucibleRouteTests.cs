using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Data;

public class CrucibleRouteTests
{
    // Board 1: XBMContentStageEvent subrows 1.0-1.12 (move, type, index), XBMContentBattle 1 = [6, 1, 2, 3, 4, 5].
    private static readonly CrucibleStageRow[] Board1Rows =
    [
        new(0, 1, -1), new(1, 2, 1), new(2, 2, 2), new(2, 2, 3), new(3, 6, 0), new(3, 7, 0), new(4, 2, 4),
        new(5, 7, 1), new(6, 3, 5), new(7, 7, 2), new(7, 6, 1), new(8, 5, 0), new(9, 4, 0),
    ];

    private static readonly int[] Board1Battles = [6, 1, 2, 3, 4, 5];

    // Board 2: rows 2.0-2.13; XBMContentBattle 2 = [13, 7, 8, 9, 10, 11, 12]; its random space (subrow 0) is
    // XBMRandomStageEvent 1 = [(2, 6), (6, 1)]: an enemy (battle subrow 6 = 12) or a campsite.
    private static readonly CrucibleStageRow[] Board2Rows =
    [
        new(0, 1, -1), new(1, 2, 1), new(2, 5, 0), new(3, 3, 2), new(3, 2, 3), new(4, 7, 0), new(4, 6, 0),
        new(5, 2, 4), new(6, 7, 1), new(7, 3, 5), new(8, 8, 0), new(8, 7, 2), new(9, 5, 1), new(10, 4, 0),
    ];

    private static readonly int[] Board2Battles = [13, 7, 8, 9, 10, 11, 12];

    private static readonly IReadOnlyList<IReadOnlyList<(byte Type, int Index)>> Board2Random =
        [new List<(byte, int)> { (2, 6), (6, 1) }];

    private static IReadOnlyList<CrucibleStage> Board1() => CrucibleRouteBuilder.Build(Board1Rows, Board1Battles, []);

    private static IReadOnlyList<CrucibleStage> Board2() => CrucibleRouteBuilder.Build(Board2Rows, Board2Battles, Board2Random);

    private static string Describe(CrucibleStage s) => $"{s.Move}{s.SideLabel}:{s.Type}{(s.Battle != 0 ? "#" + s.Battle : "")}";

    // Nine moves, forks at 2, 3 and 7, the boss last.
    [Fact]
    public void Board1MatchesThePublishedLayout()
        => Assert.Equal(
            [
                "1:Enemy#1", "2L:Enemy#2", "2R:Enemy#3", "3L:Campsite", "3R:Treasure", "4:Enemy#4", "5:Treasure",
                "6:Elite#5", "7L:Treasure", "7R:Campsite", "8:Shop", "9:Boss#6",
            ],
            Board1().Select(Describe));

    // The shop at 2, the elite or the wyvern at 3, and a random space at 8L.
    [Fact]
    public void Board2MatchesThePublishedLayout()
        => Assert.Equal(
            [
                "1:Enemy#7", "2:Shop", "3L:Elite#8", "3R:Enemy#9", "4L:Treasure", "4R:Campsite", "5:Enemy#10",
                "6:Treasure", "7:Elite#11", "8L:Random", "8R:Treasure", "9:Shop", "10:Boss#13",
            ],
            Board2().Select(Describe));

    // Board 2's random space: the demon pieces (battle 12) or a camp.
    [Fact]
    public void ARandomSpaceKnowsWhatItCanBe()
    {
        var random = Board2().Single(s => s.Type == CrucibleStageType.Random);
        Assert.Equal([new CrucibleStageOption(CrucibleStageType.Enemy, 12), new CrucibleStageOption(CrucibleStageType.Campsite, 0)], random.Options);
    }

    private static CrucibleEnemy Enemy(uint nameId, string name, int battle, CrucibleElement weakness) =>
        new(nameId, name, battle, battle == 6, weakness, [1, 1, 1, 1, 1], []);

    private static readonly CrucibleBoard Board1Board = new(1, 1088, 1339, "First Board of the Unbroken", 30, [6, 1, 2, 3, 4, 5], null, Board1());

    private static readonly CrucibleIndex Index = new(
        [Board1Board],
        [
            Enemy(14531, "bone knight", 1, CrucibleElement.Blunt),
            Enemy(14532, "bone bishop", 1, CrucibleElement.Blunt),
            Enemy(14533, "arch demon piece", 2, CrucibleElement.Lightning),
            Enemy(14535, "piscodemon piece", 3, CrucibleElement.Slashing),
            Enemy(14538, "ogre piece", 5, CrucibleElement.Wind),
            Enemy(14539, "wisp piece", 5, CrucibleElement.Water),
            Enemy(14541, "Pas de Seul", 6, CrucibleElement.Piercing),
        ]);

    private static CrucibleStage[] Fork(int move) => Board1().Where(s => s.Move == move).ToArray();

    // HP never refills on a board otherwise.
    [Fact]
    public void ACampsiteIsSuggestedOverATreasure()
    {
        Assert.Equal(1, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(3), _ => true)); // 3L campsite
        Assert.Equal(2, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(7), _ => true)); // 7R campsite
    }

    // Fork 2 is the arch demon even when only the piscodemon is covered: its Clear Mind can only be dispelled, and
    // nothing here dispels.
    [Fact]
    public void FirstBoardForkTwoIsTheArchDemon()
    {
        var onlyCoblyn = new HashSet<int> { 7 }; // Coblyn: lightning
        Assert.Equal(1, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(2), onlyCoblyn.Contains)); // arch demon
        var onlyMantis = new HashSet<int> { 16 }; // Mantis: slashing
        Assert.Equal(1, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(2), onlyMantis.Contains)); // still the arch demon
    }

    [Fact]
    public void AMoveWithOneSpaceIsNotAFork() => Assert.Equal(0, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(4), _ => true));

    // Bone knight and bishop are blunt-weak.
    [Fact]
    public void ABattlesTeamHitsItsWeakness()
    {
        var captured = new HashSet<int> { 3, 5, 12, 26, 16 }; // Lamb, Opo-opo, Mandragora, Buffalo (blunt), Mantis
        var team = CrucibleRoutePlan.TeamFor(Index, Board1Board, 1, captured.Contains);
        Assert.Equal(3, team.Count);
        Assert.All(team, b => Assert.Equal(CrucibleElement.Blunt, BstFamiliarAttacks.Of(b.BestiaryNo)));
    }

    // The ogre (wind) leads, so wind first; then the wisps' water.
    [Fact]
    public void TheLeadersWeaknessComesFirst()
    {
        var captured = new HashSet<int> { 4, 11 }; // Pugil (water), Vulture (wind)
        var team = CrucibleRoutePlan.TeamFor(Index, Board1Board, 5, captured.Contains);
        Assert.Equal(["Vulture", "Pugil"], team.Select(b => b.Name));
    }

    [Fact]
    public void TheFinalBossGetsTheBugTeam()
    {
        var captured = new HashSet<int> { 44, 16, 10 };
        Assert.Equal(["Damselfly", "Mantis", "Wespe"], CrucibleRoutePlan.TeamFor(Index, Board1Board, 6, captured.Contains).Select(b => b.Name));
    }

    // Resting costs Sleepless Survival.
    [Fact]
    public void LegendaryAvoidsCampsites()
    {
        Assert.Equal(2, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(3), _ => true, legendary: true)); // 3R treasure
        Assert.Equal(1, CrucibleRoutePlan.SuggestedSide(Index, Board1Board, Fork(7), _ => true, legendary: true)); // 7L treasure
    }

    // Board 3's move 4: the Zu piece elite (battle 16) or the catoblepas (battle 17).
    private static readonly CrucibleStage[] Board3Move4 =
    [
        new(4, 1, CrucibleStageType.Elite, 16, []),
        new(4, 2, CrucibleStageType.Enemy, 17, []),
    ];

    private static readonly CrucibleBoard Board3Board = new(3, 0, 0, "Third Board of the Unbroken", 50, [21, 14, 15, 16, 17, 18, 19]);

    private static readonly CrucibleIndex Board3Index = new(
        [Board3Board],
        [
            Enemy(14572, "zu piece", 16, CrucibleElement.Blunt),
            Enemy(14577, "catoblepas piece", 17, CrucibleElement.Blunt),
        ]);

    // The Legendary route counts on the Zu's 800 points.
    [Fact]
    public void LegendaryTakesTheZuElite()
        => Assert.Equal(1, CrucibleRoutePlan.SuggestedSide(Board3Index, Board3Board, Board3Move4, _ => true, legendary: true));

    [Fact]
    public void ClearAndLevelKeepTheCatoblepas()
        => Assert.Equal(2, CrucibleRoutePlan.SuggestedSide(Board3Index, Board3Board, Board3Move4, _ => true));

    [Fact]
    public void LegendaryTakesTheZuEvenUncovered()
    {
        var board3 = new CrucibleIndex(
            [Board3Board],
            [Enemy(14572, "zu piece", 16, CrucibleElement.Fire), Enemy(14577, "catoblepas piece", 17, CrucibleElement.Blunt)]);
        var bluntOnly = new HashSet<int> { 26 }; // Buffalo
        Assert.Equal(1, CrucibleRoutePlan.SuggestedSide(board3, Board3Board, Board3Move4, bluntOnly.Contains, legendary: true));
    }

    // Any other elite loses to a normal enemy on Legendary.
    [Fact]
    public void LegendarySkipsOtherElites()
    {
        var other = new CrucibleIndex(
            [Board3Board],
            [Enemy(14999, "other elite", 16, CrucibleElement.Blunt), Enemy(14577, "catoblepas piece", 17, CrucibleElement.Blunt)]);
        Assert.Equal(2, CrucibleRoutePlan.SuggestedSide(other, Board3Board, Board3Move4, _ => true, legendary: true));
    }

    [Fact]
    public void OnlyALearnedForkIsFlipped()
    {
        Assert.False(CrucibleWalkPlan.IsForkFlipped(CrucibleWalkPlan.ForkKey(1, 3), null));
        Assert.True(CrucibleWalkPlan.IsForkFlipped(CrucibleWalkPlan.ForkKey(2, 4), new List<string> { "2:4" }));
    }

    // From 2L (x -705, z -16.5) to 3R (x -695, z -25.5): across to the east lane halfway down first.
    [Fact]
    public void AnotherLaneIsReachedHalfwayDownFirst()
    {
        var wp = CrucibleWalkPlan.LaneWaypoint(new System.Numerics.Vector3(-705f, 0f, -16.5f), new System.Numerics.Vector3(-695f, 0f, -25.5f));
        Assert.Equal(-695f, wp.X, 2);
        Assert.Equal(-21f, wp.Z, 2);
        var same = new System.Numerics.Vector3(-705f, 0f, -25.5f);
        Assert.Equal(same, CrucibleWalkPlan.LaneWaypoint(new System.Numerics.Vector3(-705f, 0f, -16.5f), same)); // same lane: straight
    }

    // A wrong space opening near our own spot is a flipped fork; near the sibling's spot it was a crossing.
    [Fact]
    public void AWrongSpaceOnTheWayIsACrossingNotAFlip()
    {
        var treasure = new System.Numerics.Vector3(-695f, 0f, -25.5f);
        var camp = new System.Numerics.Vector3(-705f, 0f, -25.5f);
        Assert.False(CrucibleWalkPlan.OpenedAtTarget(new System.Numerics.Vector3(-704.4f, 0f, -24.5f), treasure, camp));
        Assert.True(CrucibleWalkPlan.OpenedAtTarget(new System.Numerics.Vector3(-695.5f, 0f, -25f), treasure, camp));
    }

    // Aimed for the treasure and its sibling campsite opened: the fork is the other way round.
    [Fact]
    public void AFlippedForkIsSeenFromTheSpaceThatOpened()
    {
        var fork = Fork(3); // 3L campsite, 3R treasure
        var treasure = fork.First(s => s.Type == CrucibleStageType.Treasure);
        Assert.True(CrucibleWalkPlan.ForkIsFlipped(Board1(), treasure, CrucibleStageType.Campsite));
        Assert.False(CrucibleWalkPlan.ForkIsFlipped(Board1(), treasure, CrucibleStageType.Treasure));
        Assert.False(CrucibleWalkPlan.ForkIsFlipped(Board1(), treasure, CrucibleStageType.Shop));
    }

    // Coffer, shop, or the team screen without the battle list (camp).
    [Fact]
    public void TheOpenedScreenNamesTheSpace()
    {
        Assert.Equal(CrucibleStageType.Treasure, CrucibleWalkPlan.OpenedSpace(true, false, false, false));
        Assert.Equal(CrucibleStageType.Shop, CrucibleWalkPlan.OpenedSpace(false, true, false, false));
        Assert.Equal(CrucibleStageType.Campsite, CrucibleWalkPlan.OpenedSpace(false, false, true, false));
        Assert.Null(CrucibleWalkPlan.OpenedSpace(false, false, true, true)); // the horn screen before a battle
    }

    // Ids checked against BNpcName; Board 2's Taurus stays out.
    [Fact]
    public void MastersBoardElitesAreOnTheLegendaryRoute()
    {
        foreach (var nameId in new uint[] { 14572, 14617, 14633, 14663, 14688 })
            Assert.Contains(nameId, CrucibleRoutePlan.LegendaryElites);
        Assert.DoesNotContain(14546u, CrucibleRoutePlan.LegendaryElites); // taurus piece
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>What a space on a Crucible board is (XBMContentStageEvent column 1).</summary>
public enum CrucibleStageType : byte
{
    Start = 1,
    Enemy = 2,
    Elite = 3,
    Boss = 4,
    Shop = 5,
    Campsite = 6,
    Treasure = 7,
    Random = 8,
}

/// <summary>One thing a random space can turn out to be (XBMRandomStageEvent subrow).</summary>
/// <param name="Battle">The XBMBattleDetail row, for an enemy; 0 otherwise.</param>
public sealed record CrucibleStageOption(CrucibleStageType Type, int Battle);

/// <summary>One space on a board.</summary>
/// <param name="Move">The move it is on (1 = first after the start).</param>
/// <param name="Side">0 = the only space on that move, else its place on the move from the left (1 = left).</param>
/// <param name="Battle">The XBMBattleDetail row for an enemy, elite or boss space; 0 otherwise.</param>
/// <param name="Options">What a random space can be; empty for the others.</param>
/// <param name="At">Position from the board's layout (<see cref="CrucibleBoardLayout"/>); null when unknown.</param>
/// <param name="Node">Its subrow in the board's XBMContentStageEvent, the node id the map uses (0 = the start).</param>
/// <param name="Next">The nodes it leads to (XBMContentStageEventMap); null when there is no map.</param>
/// <param name="Spaces">How many spaces its move has (3 on some moves of the Second Master's Board).</param>
public sealed record CrucibleStage(
    int Move, int Side, CrucibleStageType Type, int Battle, IReadOnlyList<CrucibleStageOption> Options,
    System.Numerics.Vector3? At = null, int Node = 0, IReadOnlyList<int>? Next = null, int Spaces = 1)
{
    public bool IsBattle => Type is CrucibleStageType.Enemy or CrucibleStageType.Elite or CrucibleStageType.Boss;

    public string SideLabel => (Side, Spaces) switch
    {
        (0, _) => "",
        (1, _) => "L",
        (2, 3) => "M",
        (2, _) or (3, 3) => "R",
        _ => Side.ToString(),
    };
}

/// <summary>A row of XBMContentStageEvent, as read.</summary>
public readonly record struct CrucibleStageRow(int Move, byte Type, int Index);

/// <summary>
/// A row of XBMContentStageEventMap, a grid cell of the drawn board (<paramref name="X"/> grows east,
/// <paramref name="Y"/> south). <paramref name="Kind"/>: 1 = the space <paramref name="Node"/> itself, 4-10 = a path
/// from <paramref name="Node"/> to <paramref name="Next"/>, 0 = padding. Nodes are XBMContentStageEvent subrows, 0 =
/// the start.
/// </summary>
public readonly record struct CrucibleMapRow(int X, int Y, int Kind, int Node, int Next);

/// <summary>
/// Turns a board's raw stage rows into its route. XBMContentStageEvent column 0 is the move, column 1 the type
/// (<see cref="CrucibleStageType"/>), column 2 an index: for a battle the subrow of the board's XBMContentBattle (0 is
/// the final boss), for a random space the subrow of its XBMContentRandomStageEvent. Several rows on one move are a
/// fork, left first.
/// </summary>
public static class CrucibleRouteBuilder
{
    /// <param name="battles">The board's XBMContentBattle values, by subrow (subrow 0 = the final boss).</param>
    /// <param name="randomPools">The board's random spaces, by subrow: what each can turn out to be.</param>
    /// <param name="map">XBMContentStageEventMap rows; without them no space knows where it leads.</param>
    public static IReadOnlyList<CrucibleStage> Build(
        IEnumerable<CrucibleStageRow> rows, IReadOnlyList<int> battles,
        IReadOnlyList<IReadOnlyList<(byte Type, int Index)>> randomPools, IReadOnlyList<CrucibleMapRow>? map = null)
    {
        int BattleAt(int index) => index >= 0 && index < battles.Count ? battles[index] : 0;
        var links = map is { Count: > 0 }
            ? map.Where(m => m.Kind > 1).GroupBy(m => m.Node).ToDictionary(g => g.Key, g => g.Select(m => m.Next).Distinct().ToList())
            : null;

        var stages = new List<CrucibleStage>();
        foreach (var group in rows.Select((Row, Node) => (Row, Node))
                     .Where(r => r.Row.Move >= 1 && r.Row.Type != (byte)CrucibleStageType.Start).GroupBy(r => r.Row.Move).OrderBy(g => g.Key))
        {
            var spaces = group.ToList();
            for (var i = 0; i < spaces.Count; i++)
            {
                var (row, node) = spaces[i];
                var type = (CrucibleStageType)row.Type;
                var side = spaces.Count == 1 ? 0 : i + 1;
                var battle = type is CrucibleStageType.Enemy or CrucibleStageType.Elite or CrucibleStageType.Boss ? BattleAt(row.Index) : 0;
                var options = type == CrucibleStageType.Random && row.Index >= 0 && row.Index < randomPools.Count
                    ? randomPools[row.Index]
                        .Select(o => new CrucibleStageOption((CrucibleStageType)o.Type,
                            o.Type is 2 or 3 ? BattleAt(o.Index) : 0))
                        .ToList()
                    : new List<CrucibleStageOption>();
                stages.Add(new CrucibleStage(row.Move, side, type, battle, options, Node: node,
                    Next: links == null ? null : links.GetValueOrDefault(node) ?? [], Spaces: spaces.Count));
            }
        }

        return stages;
    }
}

/// <summary>Which beasts to bring to each battle, and which way to go at a fork.</summary>
public static class CrucibleRoutePlan
{
    /// <summary>
    /// Three captured familiars for one battle: the leader's weakness first, then the rest of the lineup's, then higher
    /// capture level. The final boss gets the community team when it fits (<see cref="CrucibleRunPlan"/>).
    /// </summary>
    public static IReadOnlyList<BstFamiliar> TeamFor(
        CrucibleIndex index, CrucibleBoard board, int battle, Func<int, bool> isCaptured)
    {
        if (battle == board.FinalBattle && CrucibleRunPlan.RecommendTeam(index, board, isCaptured) is { Source: not "matched to weaknesses" } curated)
            return curated.Beasts;

        var lineup = index.EnemiesInBattle(battle);
        var leader = lineup.FirstOrDefault()?.Weakness ?? CrucibleElement.None;
        var others = lineup.Skip(1).Select(e => e.Weakness).Where(w => w != CrucibleElement.None).ToList();

        return BstFamiliars.All
            .Where(b => isCaptured(b.BestiaryNo))
            .Select(b => (Beast: b, Attack: BstFamiliarAttacks.Of(b.BestiaryNo)))
            .Where(x => x.Attack != CrucibleElement.None && (x.Attack == leader || others.Contains(x.Attack)))
            .OrderByDescending(x => x.Attack == leader)
            .ThenByDescending(x => others.Count(w => w == x.Attack))
            .ThenByDescending(x => x.Beast.CaptureLevel)
            .Select(x => x.Beast)
            .Take(3)
            .ToList();
    }

    /// <summary>How many of a battle's enemies one of these beasts hits on its weakness.</summary>
    public static int Coverage(CrucibleIndex index, int battle, IReadOnlyList<BstFamiliar> team)
    {
        var attacks = team.Select(b => BstFamiliarAttacks.Of(b.BestiaryNo)).ToHashSet();
        return index.EnemiesInBattle(battle).Count(e => e.Weakness != CrucibleElement.None && attacks.Contains(e.Weakness));
    }

    /// <summary>
    /// The side to take at a fork (0 when not a fork). For a clear: a campsite over anything (HP never refills
    /// otherwise), an enemy over an elite, the better-covered battle, a treasure over a random.
    /// For Legendary: a campsite last (Sleepless Survival), then a random space, and a shop over a treasure (gear costs
    /// Nameday Attire). An elite in <see cref="LegendaryElites"/> beats everything, and with the map a side also gains for
    /// each such elite only its lane still reaches.
    /// </summary>
    public static int SuggestedSide(
        CrucibleIndex index, CrucibleBoard board, IReadOnlyList<CrucibleStage> fork, Func<int, bool> isCaptured,
        bool legendary = false, IReadOnlyList<CrucibleStage>? route = null)
    {
        if (fork.Count < 2)
            return 0;

        var elitesAhead = legendary && route != null && CrucibleWalkPlan.HasMap(route)
            ? fork.ToDictionary(s => s, s => CrucibleWalkPlan.Reachable(route, s)
                .Where(r => r.IsBattle && IsLegendaryElite(index, r.Battle)).Select(r => r.Node).ToHashSet())
            : null;
        int OnlyThisLane(CrucibleStage s) => elitesAhead == null
            ? 0
            : elitesAhead[s].Count(node => fork.Any(other => other != s && !elitesAhead[other].Contains(node)));

        int Rank(CrucibleStage s) => s.Type switch
        {
            CrucibleStageType.Campsite => legendary ? -10 : 100,
            CrucibleStageType.Treasure => legendary ? 35 : 60,
            CrucibleStageType.Enemy => 50 + Coverage(index, s.Battle, TeamFor(index, board, s.Battle, isCaptured)),
            CrucibleStageType.Random => legendary ? 10 : 40,
            CrucibleStageType.Shop => legendary ? 40 : 30,
            CrucibleStageType.Elite => (legendary && IsLegendaryElite(index, s.Battle) ? 200 : 20)
                                       + Coverage(index, s.Battle, TeamFor(index, board, s.Battle, isCaptured)),
            _ => 0,
        };

        // A fight to avoid counts for every lane that can no longer avoid it; a fight to seek counts only on the fork
        // itself, so it never pulls a run past a campsite into an extra fight.
        int Bias(CrucibleStage s) => FightBias(index, s)
            + (route != null && CrucibleWalkPlan.HasMap(route)
                ? CrucibleWalkPlan.Unavoidable(route, s).Where(u => u != s).Sum(u => Math.Min(0, FightBias(index, u)))
                : 0);

        return fork.OrderByDescending(s => Rank(s) + (200 * OnlyThisLane(s)) + Bias(s)).ThenBy(s => s.Side).First().Side;
    }

    /// <summary>
    /// Fights to seek (+) or avoid (-), by the lead enemy's BNpcName: the Arch Demon over the Piscodemon (Clear Mind can
    /// only be dispelled); the Chimera over the Sphinx; King Ahriman over 13L's Behemoth; never the Drake (Blaze Spikes).
    /// </summary>
    public static readonly IReadOnlyDictionary<uint, int> FightBiasByLead = new Dictionary<uint, int>
    {
        [14533] = 30,   // arch demon piece (First Board 2L)
        [14663] = 60,   // chimera piece (Second Master's 9L)
        [14665] = -40,  // sphinx piece (Second Master's 9R)
        [14688] = 60,   // king ahriman piece (Second Master's 13R)
        [14684] = -40,  // behemoth piece (Second Master's 13L, a random)
        [14651] = -100, // drake piece (Second Master's 4M)
    };

    /// <summary>Its battle's <see cref="FightBiasByLead"/>, or for a random space the worst of what it can be.</summary>
    public static int FightBias(CrucibleIndex index, CrucibleStage stage)
    {
        int Of(int battle) => index.EnemiesInBattle(battle).FirstOrDefault() is { } lead
            ? FightBiasByLead.GetValueOrDefault(lead.NameId)
            : 0;
        if (stage.IsBattle)
            return Of(stage.Battle);
        var options = stage.Options.Where(o => o.Battle != 0).Select(o => Of(o.Battle)).ToList();
        return options.Count == 0 ? 0 : options.Min();
    }

    /// <summary>
    /// Elites Legendary goes out of its way for (800 points each), by BNpcName. Board 2's elite is not needed.
    /// </summary>
    public static readonly IReadOnlySet<uint> LegendaryElites = new HashSet<uint>
    {
        14572, // zu piece (Third Board 4L)
        14617, // golem piece (First Master's 7L)
        14633, // mindflayer piece (Second Master's 2L, over the shop)
        14663, // chimera piece (Second Master's 9L, over the sphinx)
        14688, // king ahriman piece (Second Master's 13R)
    };

    private static bool IsLegendaryElite(CrucibleIndex index, int battle)
        => index.EnemiesInBattle(battle).Any(e => LegendaryElites.Contains(e.NameId));
}

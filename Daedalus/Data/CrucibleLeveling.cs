using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>What a Crucible run is for, which decides the roster and the horns.</summary>
public enum CrucibleTeamGoal
{
    /// <summary>Beat the board: the core team plus the beasts that cover each battle's weakness; horns by weakness.</summary>
    Clear,

    /// <summary>
    /// Level beasts: the core team carries every battle, and the rest of the roster is the lowest-rank beasts below 25.
    /// Every beast in a run banks Crucible EXP, horn or not.
    /// </summary>
    Level,

    /// <summary>
    /// Score for Legendary: three beasts of one kin (Beast Squad III + a Kin Gambit), and nothing that costs a bonus: no
    /// beast gear, no rest, no shopping except the last shop's items for Habitual Hoarder when that pays. One run.
    /// </summary>
    Legendary,

    /// <summary>
    /// Clear a board on Third Degree, any score. Survival only: the degree teams, every item and gear piece used, camps
    /// rested at, familiars may fall. One run.
    /// </summary>
    ThirdDegree,
}

/// <summary>The core team and the levelling roster.</summary>
public static class CrucibleLevelPlan
{
    public const int MaxRank = 25;

    /// <summary>
    /// The three beasts that carry: the player's captured choices (Bestiary numbers, 0 = auto), filled with the
    /// highest-rank captured beasts.
    /// </summary>
    public static IReadOnlyList<int> Core(IReadOnlyList<int> chosen, IEnumerable<int> captured, Func<int, int> rankOf)
    {
        var owned = captured.ToList();
        var core = chosen.Where(no => no != 0 && owned.Contains(no)).Distinct().Take(3).ToList();
        core.AddRange(owned.Where(no => !core.Contains(no))
            .OrderByDescending(rankOf)
            // On equal ranks the beast with the higher capture level has the stronger base.
            .ThenByDescending(no => BstFamiliars.ByBestiaryNo((uint)no)?.CaptureLevel ?? 0)
            .ThenBy(no => no)
            .Take(3 - core.Count));
        return core;
    }

    /// <summary>
    /// The levelling roster, up to the cap: the core, then the lowest-rank captured beasts. Beasts at 25 stay home.
    /// </summary>
    public static IReadOnlyList<int> LevelRoster(IReadOnlyList<int> core, IEnumerable<int> captured, Func<int, int> rankOf, int cap)
    {
        var roster = core.Take(cap).ToList();
        roster.AddRange(captured
            .Where(no => !roster.Contains(no) && rankOf(no) < MaxRank)
            .OrderBy(rankOf)
            .ThenBy(no => no)
            .Take(Math.Max(0, cap - roster.Count)));
        return roster;
    }

    /// <summary>
    /// The clearing roster up to the cap: <paramref name="degreeTeam"/>, the core, then
    /// <see cref="CrucibleHornPlan.Roster"/>'s coverage picks.
    /// </summary>
    public static IReadOnlyList<int> ClearRoster(
        CrucibleIndex index, CrucibleBoard board, IReadOnlyList<int> core, Func<int, bool> isCaptured,
        IReadOnlyList<int>? degreeTeam = null)
    {
        var cap = board.RosterCap > 0 ? board.RosterCap : 10;
        return (degreeTeam ?? []).Concat(core).Concat(CrucibleHornPlan.Roster(index, board, isCaptured).Select(b => b.BestiaryNo))
            .Distinct()
            .Take(cap)
            .ToList();
    }

    /// <summary>
    /// Horn picks for one battle: the player's picks, else <paramref name="degreeTeam"/>, else the core when levelling,
    /// else null (Auto). Legendary uses only the three-beast core, in <see cref="LegendaryHornOrder"/> for the lead
    /// enemy unless the player's picks are all in it.
    /// </summary>
    public static IReadOnlyList<int>? HornChoice(
        CrucibleTeamGoal goal, IReadOnlyList<int>? perBattle, IReadOnlyList<int> core, CrucibleEnemy? lead = null,
        IReadOnlyList<int>? degreeTeam = null)
    {
        var picked = perBattle != null && perBattle.Any(no => no != 0);
        if (goal == CrucibleTeamGoal.Legendary)
            return picked && perBattle!.Where(no => no != 0).All(core.Contains)
                ? perBattle
                : LegendaryHornOrder(core, IsPoisonImmune(lead));
        if (picked)
            return perBattle;
        if (degreeTeam is { Count: > 0 })
            return degreeTeam;
        return goal == CrucibleTeamGoal.Level ? core : null;
    }

    /// <summary>Beast Squad III is a team of 1 to 3.</summary>
    public const int LegendaryTeamSize = 3;

    /// <summary>
    /// The "Bug team" (Bestiary numbers, all Vilekin): Damselfly poisons, Mantis puts physical vulnerability on, Wespe's
    /// Final Sting finishes.
    /// </summary>
    public const int Damselfly = 44, Mantis = 16, Wespe = 10;

    private static readonly int[] BugTeam = [Damselfly, Mantis, Wespe];

    /// <summary>Bestiary numbers of the Beastkin team for the Third Board.</summary>
    public const int CuSith = 1, Coeurl = 33, Behemoth = 50;

    /// <summary>
    /// A board's own Legendary team in horn order, or null. Third Board (Ponzi's guide): Cu Sith starts, Coeurl's debuff
    /// buffs Behemoth's Trick, Behemoth is the damage.
    /// </summary>
    public static IReadOnlyList<int>? BoardLegendaryTeam(int boardIndex) => boardIndex switch
    {
        3 => [CuSith, Coeurl, Behemoth],
        _ => null,
    };

    /// <summary>
    /// Poison-immune lead enemies (BNpcName substrings, lower case), from Meoni's Legendary runs. The fallback when the
    /// resist row was not read.
    /// </summary>
    public static readonly IReadOnlyList<string> PoisonImmuneLeads =
        ["bone knight", "bone bishop", "banemite", "pas de seul", "voidmancer", "golem", "borgny"];

    /// <summary>By the enemy's resist row when read, else <see cref="PoisonImmuneLeads"/>.</summary>
    public static bool IsPoisonImmune(CrucibleEnemy? lead)
        => lead?.TakesStatus(CrucibleStatus.Poison) is { } takes ? !takes : IsPoisonImmune(lead?.Name);

    public static bool IsPoisonImmune(string? leadEnemyName)
        => !string.IsNullOrEmpty(leadEnemyName)
           && PoisonImmuneLeads.Any(n => leadEnemyName.Contains(n, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// The Bug team goes Damselfly, Mantis, Wespe against a poisonable boss and Mantis, Wespe, Damselfly against a
    /// poison-immune one; any other team keeps its order.
    /// </summary>
    public static IReadOnlyList<int> LegendaryHornOrder(IReadOnlyList<int> team, bool poisonImmune)
    {
        if (!BugTeam.All(team.Contains))
            return team;
        int[] order = poisonImmune ? [Mantis, Wespe, Damselfly] : [Damselfly, Mantis, Wespe];
        return order.Concat(team.Where(no => !BugTeam.Contains(no))).ToList();
    }

    /// <summary>
    /// Three captured beasts of one kin, strongest first. The player's picks lead when they are all one kin; otherwise
    /// the kin whose best three rank highest at the board's sync cap, then the higher weakest member, then the Bug team,
    /// which also wins ties within a kin. <see cref="BoardLegendaryTeam"/> is fielded when captured and no weaker.
    /// Fewer than three when no kin has three.
    /// </summary>
    public static IReadOnlyList<int> LegendaryTeam(
        IReadOnlyList<int> chosen, IEnumerable<int> captured, Func<int, int> rankOf, int rankCap = MaxRank, int boardIndex = 0)
    {
        var pool = captured.Distinct()
            .Select(no => (No: no, Beast: BstFamiliars.ByBestiaryNo((uint)no)))
            .Where(x => x.Beast != null)
            .ToList();
        int Capped(int no) => Math.Min(rankOf(no), rankCap > 0 ? rankCap : MaxRank);

        var picks = chosen.Where(no => no != 0 && pool.Any(x => x.No == no)).Distinct().ToList();
        var pickedKin = picks.Select(no => pool.First(x => x.No == no).Beast!.Classification).Distinct().ToList();
        if (pickedKin.Count == 1)
            return picks
                .Concat(pool.Where(x => x.Beast!.Classification == pickedKin[0] && !picks.Contains(x.No))
                    .OrderByDescending(x => rankOf(x.No)).ThenBy(x => x.No).Select(x => x.No))
                .Take(LegendaryTeamSize)
                .ToList();

        var team = pool
            .GroupBy(x => x.Beast!.Classification)
            .Select(g => g.OrderByDescending(x => Capped(x.No)).ThenByDescending(x => BugTeam.Contains(x.No))
                .ThenByDescending(x => rankOf(x.No)).ThenBy(x => x.No).Take(LegendaryTeamSize).Select(x => x.No).ToList())
            .OrderByDescending(t => t.Count)
            .ThenByDescending(t => t.Sum(Capped))
            .ThenByDescending(t => t.Min(Capped))
            .ThenByDescending(t => BugTeam.All(t.Contains))
            .FirstOrDefault() ?? [];
        if (BoardLegendaryTeam(boardIndex) is { } own && own.All(no => pool.Any(x => x.No == no))
            && (team.Count < LegendaryTeamSize || own.Min(Capped) >= team.Min(Capped)))
            return own;
        return LegendaryHornOrder(team, poisonImmune: false);
    }

    /// <summary>Toggles from team to wanted roster: leavers first to make room, then joiners in order.</summary>
    public static IReadOnlyList<(int PetId, bool Add)> Changes(IReadOnlyList<int> team, IReadOnlyList<int> wanted) =>
        team.Where(no => !wanted.Contains(no)).Select(no => (no, false))
            .Concat(wanted.Where(no => !team.Contains(no)).Select(no => (no, true)))
            .ToList();
}

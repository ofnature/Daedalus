using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Data;

/// <summary>One familiar on the board's team, as the horn screen lists it.</summary>
/// <param name="PetId">XBMPet row (= Bestiary number).</param>
/// <param name="Alive">False once incapacitated (0 HP); it cannot go on a horn.</param>
/// <param name="Rank">Beast rank as last read (0 = not known).</param>
/// <param name="Health">HP left as a fraction of max (1 when not known). HP carries over between a board's battles.</param>
public readonly record struct CrucibleTeamMember(int PetId, bool Alive, int Rank = 0, float Health = 1f);

/// <summary>
/// Which of the board's team to put on the three Battlehorns before a battle, and the clicks that get there.
/// The horn screen (XBMPetParty, mode 2) picks by 0-based position in the team list: <c>[1 | position]</c> toggles a
/// member. Horn order is selection order, so a wrong order is cleared and picked again.
/// </summary>
public static class CrucibleHornPlan
{
    /// <summary>
    /// Up to three living team positions in horn order: the player's picks (<paramref name="chosen"/>, Bestiary
    /// numbers, 0 = Auto) first, then <see cref="Recommend"/>'s. Worn beasts (under <see cref="WornHealthPct"/>) give way
    /// to healthy ones.
    /// </summary>
    public static IReadOnlyList<int> Pick(
        CrucibleIndex index, CrucibleBoard board, int battle, IReadOnlyList<CrucibleTeamMember> team, IReadOnlyList<int>? chosen = null)
    {
        var candidates = new List<int>();
        foreach (var petId in chosen ?? [])
        {
            var position = Enumerable.Range(0, team.Count)
                .FirstOrDefault(i => petId != 0 && team[i].Alive && team[i].PetId == petId && !candidates.Contains(i), -1);
            if (position >= 0 && candidates.Count < 3)
                candidates.Add(position);
        }

        foreach (var position in Recommend(index, board, battle, team))
        {
            if (!candidates.Contains(position))
                candidates.Add(position);
        }

        // Healthy first, keeping the order otherwise.
        return candidates.OrderByDescending(p => team[p].Health >= WornHealthPct).Take(3).ToList();
    }

    /// <summary>
    /// Log line comparing the horns with the plan (<paramref name="chosen"/>, Bestiary numbers): "as planned", another
    /// order, or each planned beast missing and why (not on the team, down, or worn).
    /// </summary>
    public static string PlanNote(
        IReadOnlyList<CrucibleTeamMember> team, IReadOnlyList<int>? chosen, IReadOnlyList<int> wanted, Func<int, string> nameOf)
    {
        var planned = (chosen ?? []).Where(no => no != 0).Take(3).ToList();
        if (planned.Count == 0)
            return "no plan for this battle (picked by weakness)";

        var onHorns = wanted.Select(p => team[p].PetId).ToList();
        var plan = string.Join(" > ", planned.Select(nameOf));
        var missing = new List<string>();
        foreach (var no in planned.Where(no => !onHorns.Contains(no)))
        {
            var at = Enumerable.Range(0, team.Count).FirstOrDefault(i => team[i].PetId == no, -1);
            missing.Add(at < 0 ? $"{nameOf(no)} is not on the team"
                : !team[at].Alive ? $"{nameOf(no)} is down"
                : $"{nameOf(no)} is worn ({team[at].Health:P0})");
        }

        if (missing.Count > 0)
            return $"plan {plan}; {string.Join("; ", missing)}";
        return onHorns.SequenceEqual(planned) ? "as planned" : $"the plan's beasts in another order (plan {plan}; healthy ones go first)";
    }

    /// <summary>
    /// Up to three living team positions in horn order: the community team for the final boss when all of it is alive;
    /// otherwise the lead enemy's weakness, then the rest of the lineup's, then any living member. Among equals: highest
    /// rank, then most HP.
    /// </summary>
    public static IReadOnlyList<int> Recommend(CrucibleIndex index, CrucibleBoard board, int battle, IReadOnlyList<CrucibleTeamMember> team)
    {
        var alive = Enumerable.Range(0, team.Count).Where(i => team[i].Alive).ToList();
        if (alive.Count == 0)
            return [];

        if (battle == board.FinalBattle
            && CrucibleRunPlan.RecommendTeam(index, board, no => alive.Any(i => team[i].PetId == no)) is { Source: not "matched to weaknesses" } curated)
        {
            var positions = curated.Beasts.Select(b => alive.FirstOrDefault(i => team[i].PetId == b.BestiaryNo, -1)).ToList();
            if (positions.All(p => p >= 0))
                return positions;
        }

        var lineup = index.EnemiesInBattle(battle);
        var leader = lineup.FirstOrDefault()?.Weakness ?? CrucibleElement.None;
        var others = lineup.Skip(1).Select(e => e.Weakness).Where(w => w != CrucibleElement.None).ToList();

        var ordered = alive
            .Select(i => (Position: i, Attack: BstFamiliarAttacks.Of(team[i].PetId), Level: BstFamiliars.ByBestiaryNo((uint)team[i].PetId)?.CaptureLevel ?? 0))
            .OrderByDescending(x => leader != CrucibleElement.None && x.Attack == leader)
            .ThenByDescending(x => others.Count(w => w == x.Attack))
            .ThenByDescending(x => EffectiveRank(board, team[x.Position]))
            .ThenByDescending(x => team[x.Position].Health)
            .ThenByDescending(x => x.Level)
            .ThenBy(x => x.Position)
            .Select(x => x.Position)
            .ToList();

        // Worn familiars go behind healthy ones: the first horn tanks alone.
        ordered = ordered.OrderByDescending(p => team[p].Health >= WornHealthPct).ToList();
        return FirstHornTank(board, team, ordered).Take(3).ToList();
    }

    public const float WornHealthPct = 0.35f;

    /// <summary>Boards sync ranks down to their cap.</summary>
    public static int EffectiveRank(CrucibleBoard board, CrucibleTeamMember member) =>
        board.RankCap > 0 ? Math.Min(member.Rank, board.RankCap) : member.Rank;

    /// <summary>Ranks below the board's recommendation a weakness match may sit and still take the first horn.</summary>
    public const int FirstHornRankSlack = 1;

    /// <summary>
    /// The first horn fights alone until it falls. Keep the weakness pick there only when it is at or near the board's
    /// recommended rank; otherwise the highest-rank healthy beast leads. Unknown ranks leave the order as it is.
    /// </summary>
    private static IEnumerable<int> FirstHornTank(CrucibleBoard board, IReadOnlyList<CrucibleTeamMember> team, IReadOnlyList<int> ordered)
    {
        if (ordered.Count == 0 || board.RecommendedRank == 0)
            return ordered;

        var lead = ordered[0];
        var leadRank = EffectiveRank(board, team[lead]);
        if (leadRank == 0 || leadRank >= board.RecommendedRank - FirstHornRankSlack)
            return ordered;

        var tank = ordered
            .OrderByDescending(p => team[p].Health >= WornHealthPct)
            .ThenByDescending(p => EffectiveRank(board, team[p]))
            .ThenByDescending(p => team[p].Health)
            .First();
        if (EffectiveRank(board, team[tank]) <= leadRank)
            return ordered;

        return ordered.Where(p => p != tank).Prepend(tank);
    }

    /// <summary>Key into <c>BeastmasterConfig.CrucibleHornPicks</c>.</summary>
    public static string PickKey(CrucibleBoard board, int battle) => $"{board.Index}:{battle}";

    /// <summary>Not while AutoDuty drives the board: it sets the horns itself and the two would undo each other.</summary>
    public static bool ShouldSetHorns(bool enabled, string? automationSource) =>
        enabled && !string.Equals(automationSource, "AutoDuty", StringComparison.Ordinal);

    /// <summary>
    /// Toggles that turn the selection into the wanted one: the matching prefix is kept, the rest deselected from the
    /// last, then the missing ones picked in horn order. Recompute after every click.
    /// </summary>
    public static IReadOnlyList<int> Toggles(IReadOnlyList<int> selected, IReadOnlyList<int> wanted)
    {
        var kept = 0;
        while (kept < selected.Count && kept < wanted.Count && selected[kept] == wanted[kept])
            kept++;

        return selected.Skip(kept).Reverse().Concat(wanted.Skip(kept)).ToList();
    }

    /// <summary>
    /// The roster for the Team Composition screen, up to the cap: the final boss's team, then each battle's best match
    /// before any battle gets a second, then the seconds, then the thirds.
    /// </summary>
    public static IReadOnlyList<BstFamiliar> Roster(CrucibleIndex index, CrucibleBoard board, Func<int, bool> isCaptured)
    {
        var cap = board.RosterCap > 0 ? board.RosterCap : 10;
        var roster = new List<BstFamiliar>(cap);

        void Add(BstFamiliar beast)
        {
            if (roster.Count < cap && roster.All(b => b.BestiaryNo != beast.BestiaryNo))
                roster.Add(beast);
        }

        foreach (var beast in CrucibleRoutePlan.TeamFor(index, board, board.FinalBattle, isCaptured))
            Add(beast);

        var teams = board.Route
            .SelectMany(s => s.IsBattle ? [s.Battle] : s.Options.Where(o => o.Battle != 0).Select(o => o.Battle))
            .Distinct()
            .Where(b => b != board.FinalBattle)
            .Select(b => CrucibleRoutePlan.TeamFor(index, board, b, isCaptured))
            .ToList();
        // A battle already covered by a beast on the roster waits for the next round.
        for (var depth = 0; depth < 3; depth++)
        {
            foreach (var team in teams)
            {
                if (team.Count(b => roster.Any(r => r.BestiaryNo == b.BestiaryNo)) <= depth
                    && team.FirstOrDefault(b => roster.All(r => r.BestiaryNo != b.BestiaryNo)) is { } next)
                    Add(next);
            }
        }

        return roster;
    }
}

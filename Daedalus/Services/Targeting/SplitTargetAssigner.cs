using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Daedalus.Services.Targeting;

/// <summary>One enemy considered for a Split assignment.</summary>
public readonly record struct SplitEnemy(ulong Id, float Hp, Vector3 Position);

/// <summary>One DPS toon participating in a Split assignment.</summary>
public readonly record struct SplitToon(string SenderId, float Dps, Vector3 Position, bool IsMelee);

/// <summary>Deterministic Split assignment: spreads DPS toons so the enemies' kill times converge; melee break ties by distance.
/// Each box acts on its own slot, assuming all boxes feed it the same inputs.</summary>
public static class SplitTargetAssigner
{
    private const float Epsilon = 0.001f;

    /// <summary>Enemies within this ratio of the best remaining TTK are tied, for the melee tiebreak.</summary>
    private const float TieRatio = 0.95f;

    /// <summary>Only enemies within this ratio of the highest HP get toons, so kill-together packs burn down evenly;
    /// lower ones rejoin on the next recompute.</summary>
    private const float BalanceBandRatio = 0.90f;

    /// <summary>Strongest toons first, each to the enemy with the highest remaining TTK (HP / assigned DPS). Empty map when nothing to assign.</summary>
    public static Dictionary<string, ulong> Assign(
        IReadOnlyList<SplitEnemy> enemies,
        IReadOnlyList<SplitToon> toons)
    {
        var result = new Dictionary<string, ulong>(StringComparer.Ordinal);
        if (enemies.Count == 0 || toons.Count == 0)
            return result;

        var maxHp = enemies.Max(e => e.Hp);
        var sortedEnemies = enemies
            .Where(e => e.Hp >= maxHp * BalanceBandRatio)
            .OrderBy(e => e.Id)
            .ToList();
        var sortedToons = toons
            .OrderByDescending(t => t.Dps)
            .ThenBy(t => t.SenderId, StringComparer.Ordinal)
            .ToList();

        // Assigned DPS per enemy so far.
        var load = sortedEnemies.ToDictionary(e => e.Id, _ => 0f);

        foreach (var toon in sortedToons)
        {
            var enemyId = PickEnemy(sortedEnemies, load, toon);
            result[toon.SenderId] = enemyId;
            load[enemyId] += MathF.Max(Epsilon, toon.Dps);
        }

        return result;
    }

    private static ulong PickEnemy(
        List<SplitEnemy> enemies,
        Dictionary<ulong, float> load,
        SplitToon toon)
    {
        // Remaining TTK at the current load; an enemy with no load comes first.
        var maxTtk = float.NegativeInfinity;
        foreach (var e in enemies)
        {
            var ttk = e.Hp / MathF.Max(Epsilon, load[e.Id]);
            if (ttk > maxTtk)
                maxTtk = ttk;
        }

        var threshold = maxTtk * TieRatio;
        ulong best = 0;
        var bestKey = float.MaxValue;
        var found = false;
        foreach (var e in enemies)
        {
            var ttk = e.Hp / MathF.Max(Epsilon, load[e.Id]);
            if (ttk < threshold)
                continue;

            // In the tied group melee prefer the nearer mob; ties break by id so every box agrees.
            var key = toon.IsMelee ? Vector3.Distance(toon.Position, e.Position) : 0f;
            if (!found || key < bestKey || (Math.Abs(key - bestKey) < Epsilon && e.Id < best))
            {
                bestKey = key;
                best = e.Id;
                found = true;
            }
        }

        return best;
    }
}

using System.Collections.Generic;
using System.Numerics;

namespace Daedalus.Services.Targeting;

/// <summary>Which enemy a targeted circle AoE is aimed at, and how many it hits. Only enemies in our fight may be the anchor or count.</summary>
internal static class AoEAnchorPolicy
{
    internal readonly record struct Candidate(ulong Id, Vector3 Position, bool InOurFight);

    /// <summary>A mob in no fight at all, which the circle must not touch (<see cref="IdleSplashPolicy"/>).</summary>
    internal readonly record struct Bystander(Vector3 Position, float HitboxRadius);

    /// <summary>The anchor with the most enemies of our fight inside <paramref name="radius"/> of it (itself included); (0, 0) when none.</summary>
    /// <param name="bystanders">Idle mobs: an anchor whose circle would reach one is passed over. Null or empty when the guard is off.</param>
    internal static (ulong Id, int Hits) BestCircle(
        IReadOnlyList<Candidate> candidates, float radius, IReadOnlyList<Bystander>? bystanders = null)
    {
        ulong bestId = 0;
        var bestHits = 0;
        var radiusSquared = radius * radius;

        foreach (var anchor in candidates)
        {
            if (!anchor.InOurFight)
                continue;

            if (ClipsBystander(anchor.Position, radius, bystanders))
                continue;

            var hits = 0;
            foreach (var other in candidates)
            {
                if (other.InOurFight && Vector3.DistanceSquared(anchor.Position, other.Position) <= radiusSquared)
                    hits++;
            }

            if (hits > bestHits)
            {
                bestHits = hits;
                bestId = anchor.Id;
            }
        }

        return (bestId, bestHits);
    }

    /// <summary>Would a circle of <paramref name="radius"/> at <paramref name="center"/> reach a bystander's hitbox?</summary>
    internal static bool ClipsBystander(Vector3 center, float radius, IReadOnlyList<Bystander>? bystanders)
    {
        if (bystanders == null)
            return false;

        foreach (var b in bystanders)
        {
            var reach = radius + b.HitboxRadius;
            if (Vector3.DistanceSquared(center, b.Position) <= reach * reach)
                return true;
        }

        return false;
    }
}

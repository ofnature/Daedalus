using System;
using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Services.Rescue;

/// <summary>
/// Healer election with no vote: rank is the index among the party's healer SenderIds in ordinal order,
/// which every machine derives alike. Rank N waits N steps and fires only if no claim has appeared,
/// so an ineligible rank 0 is covered by rank 1 one step later.
/// </summary>
public static class RescueElection
{
    /// <summary>Per-rank stagger.</summary>
    public const float BackoffStepSeconds = 0.3f;

    /// <summary>-1 when the local toon is not in the list, so a non-healer never wins.</summary>
    public static int Rank(IEnumerable<string> partyHealerSenderIds, string selfSenderId)
    {
        var sorted = partyHealerSenderIds
            .Distinct(StringComparer.Ordinal)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();
        return sorted.IndexOf(selfSenderId);
    }

    public static float BackoffSeconds(int rank) => rank <= 0 ? 0f : rank * BackoffStepSeconds;

    public static bool MayFire(int rank, float requestAgeSeconds, bool claimSeen)
        => rank >= 0 && !claimSeen && requestAgeSeconds >= BackoffSeconds(rank);
}

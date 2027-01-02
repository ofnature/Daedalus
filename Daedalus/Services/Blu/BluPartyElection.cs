using System.Collections.Generic;
using System.Linq;

namespace Daedalus.Services.Blu;

public readonly record struct BluPeerCapability(string SenderId, BluCapabilities Capabilities)
{
    public bool Has(BluCapabilities flag) => (Capabilities & flag) == flag;
}

/// <summary>
/// Deterministic owner election over the LAN roster's BLU toons: filter by capability, sort by SenderId (ordinal),
/// first wins. With no capable toon the role is unassigned.
/// </summary>
public static class BluPartyElection
{
    /// <summary>Null when nobody advertises the capability.</summary>
    public static string? ElectOwner(IReadOnlyList<BluPeerCapability> bluRoster, BluCapabilities required)
        => ElectOwners(bluRoster, required, 1).FirstOrDefault();

    /// <summary>May return fewer than <paramref name="count"/>.</summary>
    public static IReadOnlyList<string> ElectOwners(
        IReadOnlyList<BluPeerCapability> bluRoster, BluCapabilities required, int count)
        => bluRoster
            .Where(p => p.SenderId.Length > 0 && p.Has(required))
            .Select(p => p.SenderId)
            .Distinct()
            .OrderBy(s => s, System.StringComparer.Ordinal)
            .Take(count)
            .ToArray();

    /// <summary>Prefers a healer-role toon, whose mimicry makes Gobskin 250p instead of 100p.</summary>
    public static string? ElectGobskinOwner(IReadOnlyList<BluPeerCapability> bluRoster)
        => ElectOwner(bluRoster, BluCapabilities.Gobskin | BluCapabilities.HealerRole)
           ?? ElectOwner(bluRoster, BluCapabilities.Gobskin);

    /// <summary>A capable toon flagged with <paramref name="preferenceFlag"/> outranks the SenderId sort.</summary>
    public static string? ElectPreferredOwner(
        IReadOnlyList<BluPeerCapability> bluRoster, BluCapabilities required, BluCapabilities preferenceFlag)
        => ElectOwner(bluRoster, required | preferenceFlag) ?? ElectOwner(bluRoster, required);

    /// <summary>
    /// Flute-capable toons in SenderId order, even index 'A', odd 'B', so half the party is never in Waning at a
    /// T13 push. Toons without Moon Flute read as 'A'.
    /// </summary>
    public static char StaggerGroupFor(IReadOnlyList<BluPeerCapability> bluRoster, string senderId)
    {
        var ordered = bluRoster
            .Where(p => p.SenderId.Length > 0 && p.Has(BluCapabilities.MoonFlute))
            .Select(p => p.SenderId)
            .Distinct()
            .OrderBy(s => s, System.StringComparer.Ordinal)
            .ToArray();
        var index = System.Array.IndexOf(ordered, senderId);
        return index >= 0 && index % 2 == 1 ? 'B' : 'A';
    }
}

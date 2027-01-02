using System.Collections.Generic;
using System.Linq;
using Daedalus.Services.Blu;

namespace Daedalus.Data;

/// <summary>One per-duty utility slot the party must cover; assigned, never cast automatically.</summary>
public sealed record BluDutyRequirement(
    uint TerritoryId,
    string DutyName,
    BluCapabilities Capability,
    int RequiredCount,
    string RoleLabel);

/// <summary>A requirement evaluated against the live BLU roster.</summary>
public sealed record BluDutyAssignmentResult(
    BluDutyRequirement Requirement,
    IReadOnlyList<string> Assigned)
{
    public bool Satisfied => Assigned.Count >= Requirement.RequiredCount;
}

/// <summary>
/// Coil of Bahamut per-duty utility assignments. Carriers are elected deterministically; the
/// mechanics themselves stay manual.
/// </summary>
public static class BluDutyAssignments
{
    // TerritoryType row ids.
    public const uint BindingCoilTurn5 = 245;  // T5, Twintania
    public const uint SecondCoilTurn4 = 358;   // T9, Nael deus Darnus
    public const uint FinalCoilTurn4 = 196;    // T13, Bahamut Prime

    public static readonly BluDutyRequirement[] All =
    [
        new(BindingCoilTurn5, "T5 — Twintania", BluCapabilities.Level5Death, 1,
            "Level 5 Death carrier (adds/tornado)"),
        new(SecondCoilTurn4, "T9 — Nael deus Darnus", BluCapabilities.StickyTongue, 2,
            "Sticky Tongue puller (golem drag)"),
        new(FinalCoilTurn4, "T13 — Bahamut Prime", BluCapabilities.Avail, 2,
            "Avail redirect (Earth Shaker)"),
        new(FinalCoilTurn4, "T13 — Bahamut Prime", BluCapabilities.Level5Death, 2,
            "Level 5 Death carrier (P2 adds)"),
    ];

    /// <summary>True when the territory has BLU utility slots to cover.</summary>
    public static bool HasRequirements(uint territoryId) => All.Any(r => r.TerritoryId == territoryId);

    /// <summary>T13 is the only duty with Moon Flute stagger groups (Gigaflare pushes at 76%/52%).</summary>
    public static bool UsesMoonFluteStagger(uint territoryId) => territoryId == FinalCoilTurn4;

    /// <summary>
    /// Boss HP percent that triggers the automatic fleet sting, or null for none (T13 is manual only).
    /// </summary>
    public static float? FleetStingHpPercent(uint territoryId) => territoryId switch
    {
        BindingCoilTurn5 => 25f,
        SecondCoilTurn4 => 15f,
        _ => null,
    };

    /// <summary>Elects carriers for each requirement of the territory from the live BLU roster.</summary>
    public static List<BluDutyAssignmentResult> Evaluate(
        uint territoryId, IReadOnlyList<BluPeerCapability> bluRoster)
        => All.Where(r => r.TerritoryId == territoryId)
            .Select(r => new BluDutyAssignmentResult(
                r, BluPartyElection.ElectOwners(bluRoster, r.Capability, r.RequiredCount)))
            .ToList();
}

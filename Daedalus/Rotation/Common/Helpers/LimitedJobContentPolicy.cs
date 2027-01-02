using Daedalus.Data;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Automation a limited job (Beastmaster, Blue Mage) must not run: they are barred from roulettes,
/// field operations, Variant/Criterion, Ultimates, Deep Dungeons and PvP. Unknown jobs count as unrestricted.
/// </summary>
public static class LimitedJobContentPolicy
{
    public static bool IsContentRestricted(uint jobId) => JobRegistry.IsLimitedJob(jobId);

    /// <summary>Duty and roulette automation: it resolves content a limited job cannot queue for.</summary>
    public static bool AllowsDutyAutomation(uint jobId) => !IsContentRestricted(jobId);

    /// <summary>Per-territory rotation overrides; a stray global (territory 0) entry would otherwise apply.</summary>
    public static bool AllowsContentOverrides(uint jobId) => !IsContentRestricted(jobId);

    /// <summary>Limited jobs have no role actions at all, so none read as "not learned".</summary>
    public static bool AllowsRoleActions(uint jobId) => !IsContentRestricted(jobId);

    /// <summary>Burst sync, tank swaps, co-healer arbitration and LAN roster role slots.</summary>
    public static bool AllowsPartyCoordination(uint jobId) => !IsContentRestricted(jobId);

    /// <summary>
    /// vNav auto movement (positionals, burst approach, max-melee range keeping). Beastmaster's kit has
    /// no flank or rear bonus, and max-melee keeping runs solo and is not opt-in per job.
    /// </summary>
    public static bool AllowsAutoMovement(uint jobId) => !IsContentRestricted(jobId);

    /// <summary>One-line reason for a UI or debug readout, or empty when nothing is suppressed.</summary>
    public static string DescribeSuppression(uint jobId) => IsContentRestricted(jobId)
        ? $"{JobRegistry.GetJobName(jobId)} is a limited job — duty automation, content overrides, "
          + "role actions and party coordination do not apply."
        : string.Empty;
}

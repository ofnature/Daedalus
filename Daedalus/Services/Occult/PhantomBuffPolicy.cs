using System;
using System.Collections.Generic;
using Daedalus.Data;

namespace Daedalus.Services.Occult;

public enum BuffSkipReason
{
    None = 0,

    /// <summary>Turned off in settings; not reported.</summary>
    Disabled,

    JobLocked,

    JobUnderLevelled,

    /// <summary>Still up with enough time left.</summary>
    AlreadyFresh,
}

/// <param name="CurrentLevel">0 when the job is locked.</param>
public readonly record struct BuffPlanEntry(PhantomBuff Buff, BuffSkipReason Skip, byte CurrentLevel)
{
    public bool WillCast => Skip == BuffSkipReason.None;

    /// <summary>
    /// Empty when cast; otherwise names what is missing, e.g. "Monk Lv1 (needs 3)".
    /// </summary>
    public string Describe() => Skip switch
    {
        BuffSkipReason.Disabled => $"{Buff.ActionName}: off",
        BuffSkipReason.JobLocked => $"{Buff.Job} not unlocked",
        BuffSkipReason.JobUnderLevelled => $"{Buff.Job} Lv{CurrentLevel} (needs {Buff.RequiredLevel})",
        BuffSkipReason.AlreadyFresh => $"{Buff.ActionName}: still up",
        _ => string.Empty,
    };
}

/// <summary>
/// Pure decisions for the phantom buff cycle.
/// </summary>
public static class PhantomBuffPolicy
{
    /// <summary>
    /// A partial set is normal, since each phantom job unlocks and levels separately.
    /// </summary>
    /// <param name="jobLevels">Missing or 0 means locked.</param>
    /// <param name="remainingSeconds">0 when absent; used only with <paramref name="skipFresh"/>.</param>
    /// <param name="skipFresh">Skip buffs with at least <paramref name="freshThresholdSeconds"/> left.</param>
    public static IReadOnlyList<BuffPlanEntry> Plan(
        IReadOnlyDictionary<PhantomJob, byte>? jobLevels,
        Func<PhantomBuff, bool> isEnabled,
        Func<PhantomBuff, float>? remainingSeconds = null,
        bool skipFresh = false,
        float freshThresholdSeconds = 600f)
    {
        var plan = new List<BuffPlanEntry>(PhantomBuffs.All.Count);

        foreach (var buff in PhantomBuffs.All)
        {
            byte level = 0;
            jobLevels?.TryGetValue(buff.Job, out level);

            // The user's toggle first, so a disabled buff is not reported as locked.
            var skip = !isEnabled(buff) ? BuffSkipReason.Disabled
                : level == 0 ? BuffSkipReason.JobLocked
                : level < buff.RequiredLevel ? BuffSkipReason.JobUnderLevelled
                : skipFresh && (remainingSeconds?.Invoke(buff) ?? 0f) >= freshThresholdSeconds
                    ? BuffSkipReason.AlreadyFresh
                    : BuffSkipReason.None;

            plan.Add(new BuffPlanEntry(buff, skip, level));
        }

        return plan;
    }

    /// <summary>Inquiring Mind: the Freelancer action that grants the whole set in one cast.</summary>
    public const uint InquiringMindActionId = 46606;

    /// <summary>
    /// Freelancer levels by mastery count; its unlocks are at 5, 10, 15 and 20 (MKDSupportJob sheet).
    /// </summary>
    public const byte InquiringMindFreelancerLevel = 15;

    /// <summary>Occult Treasuresight: reports how many treasure coffers are in the zone.</summary>
    public const uint TreasuresightActionId = 41651;

    public const byte TreasuresightFreelancerLevel = 10;

    public static bool CanUseTreasuresight(IReadOnlyDictionary<PhantomJob, byte>? jobLevels)
        => jobLevels is not null
           && jobLevels.TryGetValue(PhantomJob.Freelancer, out var level)
           && level >= TreasuresightFreelancerLevel;

    /// <summary>
    /// Inquiring Mind does nothing away from a Knowledge Crystal, unlike the individual buffs.
    /// </summary>
    public static bool CanUseInquiringMind(
        IReadOnlyDictionary<PhantomJob, byte>? jobLevels, bool nearKnowledgeCrystal)
    {
        if (!nearKnowledgeCrystal || jobLevels is null)
            return false;

        return jobLevels.TryGetValue(PhantomJob.Freelancer, out var level)
               && level >= InquiringMindFreelancerLevel;
    }

    /// <summary>
    /// Carries the status of the first planned buff, which is the one the verifier watches.
    /// </summary>
    public static PhantomBuff? InquiringMindStandIn(IReadOnlyList<BuffPlanEntry> plan)
    {
        foreach (var entry in plan)
        {
            if (entry.WillCast)
            {
                return new PhantomBuff(
                    PhantomJob.Freelancer, InquiringMindActionId, "Inquiring Mind",
                    entry.Buff.StatusId, InquiringMindFreelancerLevel,
                    "the whole set in one cast");
            }
        }

        return null;
    }

    /// <summary>
    /// Over collectable buffs only, or an uncollectable one would pin it at 0 and refresh forever.
    /// Null when nothing is collectable.
    /// </summary>
    public static float? LowestRemaining(
        IReadOnlyList<BuffPlanEntry> plan,
        Func<PhantomBuff, float> remainingSeconds)
    {
        float? lowest = null;

        foreach (var entry in plan)
        {
            if (entry.Skip is BuffSkipReason.JobLocked or BuffSkipReason.JobUnderLevelled or BuffSkipReason.Disabled)
                continue;

            var remaining = Math.Max(0f, remainingSeconds(entry.Buff));
            if (lowest is null || remaining < lowest)
                lowest = remaining;
        }

        return lowest;
    }

    public static bool ShouldRefresh(float? lowestRemaining, float thresholdSeconds)
        => lowestRemaining is { } lowest && lowest < thresholdSeconds;

    /// <summary>
    /// E.g. "Buffed 2 of 4 · Monk Lv1 (needs 3) · Dancer not unlocked"; disabled buffs are left out.
    /// </summary>
    public static string DescribeOutcome(IReadOnlyList<BuffPlanEntry> plan, int castCount)
    {
        var attempted = 0;
        var reasons = new List<string>();

        foreach (var entry in plan)
        {
            if (entry.WillCast)
                attempted++;
            else if (entry.Skip != BuffSkipReason.Disabled)
                reasons.Add(entry.Describe());
        }

        var summary = $"Buffed {castCount} of {attempted}";
        return reasons.Count == 0 ? summary : summary + " · " + string.Join(" · ", reasons);
    }
}

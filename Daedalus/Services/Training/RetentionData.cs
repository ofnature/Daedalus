namespace Daedalus.Services.Training;

using System;

public enum RetentionStatus
{
    /// <summary>Above 80% retention.</summary>
    Fresh,

    /// <summary>60-80%.</summary>
    Good,

    /// <summary>40-60%.</summary>
    ReviewRecommended,

    /// <summary>20-40%.</summary>
    NeedsReview,

    /// <summary>20% or less.</summary>
    NeedsRelearning,

    NotPracticed,
}

/// <summary>Retention for one concept, estimated with a forgetting curve.</summary>
public sealed class ConceptRetentionData
{
    public string ConceptId { get; set; } = string.Empty;

    /// <summary>Last successful demonstration in combat.</summary>
    public DateTime LastPracticed { get; set; } = DateTime.MinValue;

    /// <summary>Each one slows the decay.</summary>
    public int SuccessfulDemonstrations { get; set; }

    /// <summary>Quizzes taken.</summary>
    public int ReviewCount { get; set; }

    public bool HasBeenPracticed => LastPracticed > DateTime.MinValue;

    public double DaysSinceLastPractice => HasBeenPracticed
        ? (DateTime.Now - LastPracticed).TotalDays
        : double.MaxValue;

    /// <summary>0 to 1.</summary>
    public float RetentionScore => CalculateRetention();

    public RetentionStatus Status => GetStatus();

    public bool NeedsReview => Status >= RetentionStatus.NeedsReview;

    public bool NeedsRelearning => Status == RetentionStatus.NeedsRelearning;

    /// <summary>Piecewise curve: 100% at day 1, 80% day 3, 60% day 7, 40% day 14, 20% floor from day 30; days are divided by a stability factor from successful demonstrations.</summary>
    private float CalculateRetention()
    {
        if (!HasBeenPracticed)
            return 0f;

        var days = DaysSinceLastPractice;

        // Each demonstration slows decay, counting up to 20.
        var stabilityFactor = 1.0 + (Math.Min(SuccessfulDemonstrations, 20) * 0.1);

        var effectiveDays = days / stabilityFactor;

        var retention = effectiveDays switch
        {
            <= 1 => 1.0f,
            <= 3 => (float)(1.0 - ((effectiveDays - 1) * 0.1)), // 100% -> 80% over days 1-3
            <= 7 => (float)(0.80 - ((effectiveDays - 3) * 0.05)), // 80% -> 60% over days 3-7
            <= 14 => (float)(0.60 - ((effectiveDays - 7) * 0.0286)), // 60% -> 40% over days 7-14
            <= 30 => (float)(0.40 - ((effectiveDays - 14) * 0.0125)), // 40% -> 20% over days 14-30
            _ => 0.20f, // Floor at 20%
        };

        return Math.Clamp(retention, 0f, 1f);
    }

    private RetentionStatus GetStatus()
    {
        if (!HasBeenPracticed)
            return RetentionStatus.NotPracticed;

        var retention = RetentionScore;
        return retention switch
        {
            > 0.80f => RetentionStatus.Fresh,
            > 0.60f => RetentionStatus.Good,
            > 0.40f => RetentionStatus.ReviewRecommended,
            > 0.20f => RetentionStatus.NeedsReview,
            _ => RetentionStatus.NeedsRelearning,
        };
    }

    public void RecordSuccess()
    {
        LastPracticed = DateTime.Now;
        SuccessfulDemonstrations++;
    }

    /// <summary>A review gives partial reinforcement.</summary>
    public void RecordReview()
    {
        ReviewCount++;
        if (HasBeenPracticed)
        {
            // Move last practice forward by half the elapsed time, at most 7 days.
            var daysSincePractice = DaysSinceLastPractice;
            var refreshDays = Math.Min(daysSincePractice * 0.5, 7);
            LastPracticed = LastPracticed.AddDays(refreshDays);
        }
    }

    /// <summary>Days until retention drops to 40%.</summary>
    public double DaysUntilReviewNeeded
    {
        get
        {
            if (!HasBeenPracticed)
                return 0;

            var retention = RetentionScore;
            if (retention <= 0.40f)
                return 0;

            var stabilityFactor = 1.0 + (Math.Min(SuccessfulDemonstrations, 20) * 0.1);
            var targetDays = 14 * stabilityFactor; // Day 14 is when retention hits 40%
            var daysRemaining = targetDays - DaysSinceLastPractice;
            return Math.Max(0, daysRemaining);
        }
    }

    public string GetStatusDescription() => Status switch
    {
        RetentionStatus.Fresh => "Fresh in memory",
        RetentionStatus.Good => "Good retention",
        RetentionStatus.ReviewRecommended => "Review recommended",
        RetentionStatus.NeedsReview => "Needs review soon",
        RetentionStatus.NeedsRelearning => "Needs re-learning",
        RetentionStatus.NotPracticed => "Not yet practiced",
        _ => "Unknown",
    };

    public string GetShortLabel() => Status switch
    {
        RetentionStatus.Fresh => "Fresh",
        RetentionStatus.Good => "Good",
        RetentionStatus.ReviewRecommended => "Review",
        RetentionStatus.NeedsReview => "Low",
        RetentionStatus.NeedsRelearning => "Relearn",
        RetentionStatus.NotPracticed => "New",
        _ => "?",
    };
}

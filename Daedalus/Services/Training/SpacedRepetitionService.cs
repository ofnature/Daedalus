namespace Daedalus.Services.Training;

using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using Daedalus.Config;

public sealed class SpacedRepetitionService
{
    private readonly TrainingConfig config;
    private readonly ITrainingService trainingService;
    private readonly IPluginLog? log;

    private readonly object retentionLock = new();

    public const float DefaultReviewThreshold = 0.40f;

    public SpacedRepetitionService(
        TrainingConfig config,
        ITrainingService trainingService,
        IPluginLog? log = null)
    {
        this.config = config;
        this.trainingService = trainingService;
        this.log = log;
    }

    public bool IsEnabled => config.EnableSpacedRepetition && config.EnableTraining;

    /// <summary>Retention below which review is suggested.</summary>
    public float ReviewThreshold => config.SpacedRepetitionReviewThreshold;

    public IReadOnlyDictionary<string, ConceptRetentionData> AllRetentionData
    {
        get
        {
            lock (this.retentionLock)
            {
                return new Dictionary<string, ConceptRetentionData>(config.ConceptRetention);
            }
        }
    }

    public ConceptRetentionData? GetRetentionData(string conceptId)
    {
        if (string.IsNullOrEmpty(conceptId))
            return null;

        lock (this.retentionLock)
        {
            return config.ConceptRetention.TryGetValue(conceptId, out var data) ? data : null;
        }
    }

    private ConceptRetentionData GetOrCreateRetentionData(string conceptId)
    {
        lock (this.retentionLock)
        {
            if (!config.ConceptRetention.TryGetValue(conceptId, out var data))
            {
                data = new ConceptRetentionData { ConceptId = conceptId };
                config.ConceptRetention[conceptId] = data;
            }

            return data;
        }
    }

    public void RecordSuccess(string conceptId)
    {
        if (!IsEnabled || string.IsNullOrEmpty(conceptId))
            return;

        var data = GetOrCreateRetentionData(conceptId);
        data.RecordSuccess();

        this.log?.Debug(
            "Spaced repetition: Recorded success for {ConceptId}, retention now {Retention:P0}",
            conceptId,
            data.RetentionScore);
    }

    public void RecordReview(string conceptId)
    {
        if (!IsEnabled || string.IsNullOrEmpty(conceptId))
            return;

        var data = GetOrCreateRetentionData(conceptId);
        data.RecordReview();

        this.log?.Debug(
            "Spaced repetition: Recorded review for {ConceptId}, retention now {Retention:P0}",
            conceptId,
            data.RetentionScore);
    }

    /// <summary>Practiced concepts below the review threshold, lowest retention first; <paramref name="jobPrefix"/> is e.g. "whm".</summary>
    public IEnumerable<ConceptRetentionData> GetConceptsNeedingReview(string? jobPrefix = null)
    {
        if (!IsEnabled)
            return Enumerable.Empty<ConceptRetentionData>();

        lock (this.retentionLock)
        {
            var query = config.ConceptRetention.Values
                .Where(d => d.HasBeenPracticed && d.RetentionScore < ReviewThreshold);

            if (!string.IsNullOrEmpty(jobPrefix))
            {
                var prefix = jobPrefix.ToLowerInvariant() + ".";
                query = query.Where(d => d.ConceptId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            }

            return query
                .OrderBy(d => d.RetentionScore)
                .ToList();
        }
    }

    public IEnumerable<ConceptRetentionData> GetConceptsNeedingRelearning(string? jobPrefix = null)
    {
        if (!IsEnabled)
            return Enumerable.Empty<ConceptRetentionData>();

        lock (this.retentionLock)
        {
            var query = config.ConceptRetention.Values
                .Where(d => d.NeedsRelearning);

            if (!string.IsNullOrEmpty(jobPrefix))
            {
                var prefix = jobPrefix.ToLowerInvariant() + ".";
                query = query.Where(d => d.ConceptId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            }

            return query
                .OrderBy(d => d.RetentionScore)
                .ToList();
        }
    }

    public IEnumerable<ConceptRetentionData> GetStrongestConcepts(string? jobPrefix = null, int count = 5)
    {
        if (!IsEnabled)
            return Enumerable.Empty<ConceptRetentionData>();

        lock (this.retentionLock)
        {
            var query = config.ConceptRetention.Values
                .Where(d => d.HasBeenPracticed);

            if (!string.IsNullOrEmpty(jobPrefix))
            {
                var prefix = jobPrefix.ToLowerInvariant() + ".";
                query = query.Where(d => d.ConceptId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            }

            return query
                .OrderByDescending(d => d.RetentionScore)
                .Take(count)
                .ToList();
        }
    }

    public (int Fresh, int Good, int ReviewRecommended, int NeedsReview, int NeedsRelearning, int NotPracticed)
        GetRetentionSummary(string? jobPrefix = null)
    {
        if (!IsEnabled)
            return (0, 0, 0, 0, 0, 0);

        lock (this.retentionLock)
        {
            var concepts = config.ConceptRetention.Values.AsEnumerable();

            if (!string.IsNullOrEmpty(jobPrefix))
            {
                var prefix = jobPrefix.ToLowerInvariant() + ".";
                concepts = concepts.Where(d => d.ConceptId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            }

            var grouped = concepts.GroupBy(d => d.Status).ToDictionary(g => g.Key, g => g.Count());

            return (
                grouped.GetValueOrDefault(RetentionStatus.Fresh, 0),
                grouped.GetValueOrDefault(RetentionStatus.Good, 0),
                grouped.GetValueOrDefault(RetentionStatus.ReviewRecommended, 0),
                grouped.GetValueOrDefault(RetentionStatus.NeedsReview, 0),
                grouped.GetValueOrDefault(RetentionStatus.NeedsRelearning, 0),
                grouped.GetValueOrDefault(RetentionStatus.NotPracticed, 0));
        }
    }

    /// <summary>Average over practiced concepts.</summary>
    public float GetOverallRetention(string? jobPrefix = null)
    {
        if (!IsEnabled)
            return 0f;

        lock (this.retentionLock)
        {
            var concepts = config.ConceptRetention.Values
                .Where(d => d.HasBeenPracticed)
                .AsEnumerable();

            if (!string.IsNullOrEmpty(jobPrefix))
            {
                var prefix = jobPrefix.ToLowerInvariant() + ".";
                concepts = concepts.Where(d => d.ConceptId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
            }

            var list = concepts.ToList();
            if (list.Count == 0)
                return 0f;

            return list.Average(d => d.RetentionScore);
        }
    }

    public IEnumerable<string> SuggestReviewQuizzes(string? jobPrefix = null, int maxQuizzes = 3)
    {
        var needingReview = GetConceptsNeedingReview(jobPrefix);

        // Jobs with the most concepts due for review come first.
        var conceptsByJob = needingReview
            .GroupBy(d => d.ConceptId.Split('.').FirstOrDefault() ?? string.Empty)
            .OrderByDescending(g => g.Count());

        var suggestedQuizzes = new List<string>();

        foreach (var jobGroup in conceptsByJob)
        {
            if (suggestedQuizzes.Count >= maxQuizzes)
                break;

            var job = jobGroup.Key;
            if (string.IsNullOrEmpty(job))
                continue;

            // Quizzes 1 to 7, basic first.
            for (var i = 1; i <= 7 && suggestedQuizzes.Count < maxQuizzes; i++)
            {
                var quizId = $"{job}.lesson_{i}.quiz";

                if (!config.CompletedQuizzes.Contains(quizId) ||
                    ShouldRetakeQuiz(quizId))
                {
                    suggestedQuizzes.Add(quizId);
                }
            }
        }

        return suggestedQuizzes;
    }

    private bool ShouldRetakeQuiz(string quizId)
    {
        if (!config.BestQuizAttempts.TryGetValue(quizId, out var attempt))
            return true;

        var daysSinceAttempt = (DateTime.Now - attempt.AttemptedAt).TotalDays;
        return daysSinceAttempt >= 14;
    }

    public int GetConceptsNeedingAttentionCount(string? jobPrefix = null)
    {
        return GetConceptsNeedingReview(jobPrefix).Count() +
               GetConceptsNeedingRelearning(jobPrefix).Count();
    }

    public bool HasUrgentReviews(string? jobPrefix = null)
    {
        return GetConceptsNeedingRelearning(jobPrefix).Any();
    }

    public string GetReviewStatusMessage(string? jobPrefix = null)
    {
        var needsRelearning = GetConceptsNeedingRelearning(jobPrefix).Count();
        var needsReview = GetConceptsNeedingReview(jobPrefix).Count();

        if (needsRelearning > 0)
        {
            return $"{needsRelearning} concept{(needsRelearning != 1 ? "s" : "")} need re-learning!";
        }

        if (needsReview > 0)
        {
            return $"{needsReview} concept{(needsReview != 1 ? "s" : "")} due for review.";
        }

        return "All concepts are fresh!";
    }
}

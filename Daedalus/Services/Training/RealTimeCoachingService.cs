namespace Daedalus.Services.Training;

using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Plugin.Services;
using Daedalus.Config;

/// <summary>Real-time coaching hints for struggling concepts during combat.</summary>
public sealed class RealTimeCoachingService
{
    private readonly TrainingConfig config;
    private readonly ITrainingService trainingService;
    private readonly IPluginLog? log;

    private readonly List<CoachingHint> activeHints = new();
    private readonly object hintsLock = new();

    private readonly Dictionary<string, DateTime> lastHintTimeByJob = new();
    private readonly Dictionary<string, DateTime> lastHintTimeByConcept = new();

    private const float DefaultHintCooldownSeconds = 10f;
    private const float ConceptCooldownSeconds = 60f;
    private const float StrugglingThreshold = 0.60f;

    private string currentJobPrefix = string.Empty;

    public RealTimeCoachingService(
        TrainingConfig config,
        ITrainingService trainingService,
        IPluginLog? log = null)
    {
        this.config = config;
        this.trainingService = trainingService;
        this.log = log;
    }

    public bool IsEnabled => config.EnableCoachingHints && trainingService.IsTrainingEnabled;

    /// <summary>A copy, without dismissed or expired hints.</summary>
    public IReadOnlyList<CoachingHint> ActiveHints
    {
        get
        {
            lock (this.hintsLock)
            {
                return this.activeHints.Where(h => !h.IsDismissed && !h.IsExpired).ToList();
            }
        }
    }

    /// <summary>Highest-priority newest hint, for the overlay.</summary>
    public CoachingHint? CurrentHint
    {
        get
        {
            lock (this.hintsLock)
            {
                return this.activeHints
                    .Where(h => !h.IsDismissed && !h.IsExpired)
                    .OrderByDescending(h => h.Priority)
                    .ThenByDescending(h => h.CreatedAt)
                    .FirstOrDefault();
            }
        }
    }

    public void SetCurrentJob(string jobPrefix)
    {
        if (!string.IsNullOrEmpty(jobPrefix))
        {
            this.currentJobPrefix = jobPrefix.ToLowerInvariant();
        }
    }

    /// <summary>Adds a hint on a failed application of a struggling concept, when throttling allows.</summary>
    public void OnConceptExercised(string conceptId, bool wasSuccessful)
    {
        if (!IsEnabled || string.IsNullOrEmpty(conceptId))
            return;

        if (wasSuccessful)
            return;

        var mastery = trainingService.GetConceptMastery(currentJobPrefix);
        if (!mastery.StrugglingConcepts.Contains(conceptId))
            return;

        var successRate = GetConceptSuccessRate(conceptId);

        if (!CanShowHint(conceptId))
            return;

        var hint = CreateHint(conceptId, successRate);
        if (hint != null)
        {
            AddHint(hint);
        }
    }

    /// <summary>Called periodically in combat: hints the first struggling concept not hinted recently.</summary>
    public void CheckForHintOpportunities()
    {
        if (!IsEnabled || string.IsNullOrEmpty(currentJobPrefix))
            return;

        if (!CanShowHintForJob())
            return;

        var strugglingConcepts = trainingService.GetStrugglingConcepts(currentJobPrefix);
        if (strugglingConcepts.Length == 0)
            return;

        foreach (var conceptId in strugglingConcepts)
        {
            if (!CanShowHintForConcept(conceptId))
                continue;

            var successRate = GetConceptSuccessRate(conceptId);
            var hint = CreateHint(conceptId, successRate);
            if (hint != null)
            {
                AddHint(hint);
                break;
            }
        }
    }

    public void DismissHint(Guid hintId)
    {
        lock (this.hintsLock)
        {
            var hint = this.activeHints.FirstOrDefault(h => h.Id == hintId);
            if (hint != null)
            {
                hint.IsDismissed = true;
            }
        }
    }

    public void DismissAllHints()
    {
        lock (this.hintsLock)
        {
            foreach (var hint in this.activeHints)
            {
                hint.IsDismissed = true;
            }
        }
    }

    /// <summary>Called when combat ends.</summary>
    public void ClearHints()
    {
        lock (this.hintsLock)
        {
            this.activeHints.Clear();
        }
    }

    /// <summary>Called each frame: drops expired and dismissed hints and keeps at most 3.</summary>
    public void Update()
    {
        if (!IsEnabled)
            return;

        lock (this.hintsLock)
        {
            this.activeHints.RemoveAll(h => h.IsDismissed || h.IsExpired);

            while (this.activeHints.Count > 3)
            {
                // Drop the oldest lowest-priority hint.
                var toRemove = this.activeHints
                    .OrderBy(h => h.Priority)
                    .ThenBy(h => h.CreatedAt)
                    .First();
                this.activeHints.Remove(toRemove);
            }
        }
    }

    private CoachingHint? CreateHint(string conceptId, float successRate)
    {
        var tipText = ConceptTips.GetTipForConcept(conceptId, successRate);
        if (string.IsNullOrEmpty(tipText))
            return null;

        var conceptName = FormatConceptName(conceptId);
        var recommendedAction = ConceptTips.GetRecommendedAction(conceptId);

        var priority = successRate switch
        {
            < 0.30f => HintPriority.Critical,
            < 0.45f => HintPriority.High,
            < 0.60f => HintPriority.Normal,
            _ => HintPriority.Low,
        };

        var personality = config.CoachingPersonality;
        if (!PersonalityTextGenerator.ShouldShowHint(personality, priority))
            return null;

        var personalizedTip = PersonalityTextGenerator.GetHintMessage(personality, conceptName, tipText);
        var personalizedAction = !string.IsNullOrEmpty(recommendedAction)
            ? PersonalityTextGenerator.GetRecommendedActionMessage(personality, recommendedAction)
            : null;

        // Silent returns empty strings.
        if (string.IsNullOrEmpty(personalizedTip))
            return null;

        return new CoachingHint
        {
            ConceptId = conceptId,
            ConceptName = conceptName,
            TipText = personalizedTip,
            RecommendedAction = personalizedAction,
            Priority = priority,
            ConceptSuccessRate = successRate,
            DisplayDurationSeconds = config.HintDisplayDurationSeconds,
        };
    }

    private void AddHint(CoachingHint hint)
    {
        lock (this.hintsLock)
        {
            this.activeHints.Add(hint);

            this.lastHintTimeByJob[currentJobPrefix] = DateTime.Now;
            this.lastHintTimeByConcept[hint.ConceptId] = DateTime.Now;
        }

        this.log?.Debug("Coaching: Generated hint for {Concept} ({SuccessRate:P0})",
            hint.ConceptId, hint.ConceptSuccessRate);
    }

    private bool CanShowHint(string conceptId)
    {
        return CanShowHintForJob() && CanShowHintForConcept(conceptId);
    }

    private bool CanShowHintForJob()
    {
        if (string.IsNullOrEmpty(currentJobPrefix))
            return false;

        if (!this.lastHintTimeByJob.TryGetValue(currentJobPrefix, out var lastTime))
            return true;

        var elapsed = (DateTime.Now - lastTime).TotalSeconds;
        return elapsed >= config.HintCooldownSeconds;
    }

    private bool CanShowHintForConcept(string conceptId)
    {
        if (!this.lastHintTimeByConcept.TryGetValue(conceptId, out var lastTime))
            return true;

        var elapsed = (DateTime.Now - lastTime).TotalSeconds;
        return elapsed >= ConceptCooldownSeconds;
    }

    private float GetConceptSuccessRate(string conceptId)
    {
        if (config.ConceptMastery.TryGetValue(conceptId, out var data))
        {
            return data.SuccessRate;
        }

        return 0f;
    }

    private static string FormatConceptName(string conceptId)
    {
        var parts = conceptId.Split('.');
        if (parts.Length > 1)
        {
            var name = parts[^1].Replace("_", " ");
            return System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(name);
        }

        return conceptId;
    }
}

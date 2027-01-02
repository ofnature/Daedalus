namespace Daedalus.Config;

using System;
using System.Collections.Generic;
using Daedalus.Services.Training;

public sealed class TrainingConfig
{
    public bool EnableTraining { get; set; } = false;

    public bool TrainingWindowVisible { get; set; } = false;

    /// <summary>Explanations kept in memory; the oldest are discarded.</summary>
    private int _maxExplanationsToShow = 15;
    public int MaxExplanationsToShow
    {
        get => _maxExplanationsToShow;
        set => _maxExplanationsToShow = Math.Clamp(value, 5, 50);
    }

    public bool ShowAlternatives { get; set; } = true;

    public bool ShowTips { get; set; } = true;

    public ExplanationVerbosity Verbosity { get; set; } = ExplanationVerbosity.Normal;

    public ExplanationPriority MinimumPriorityToShow { get; set; } = ExplanationPriority.Low;

    public HashSet<string> LearnedConcepts { get; set; } = new();

    public HashSet<string> CompletedLessons { get; set; } = new();

    public Dictionary<string, int> ConceptExposureCount { get; set; } = new();

    public Dictionary<string, bool> SectionVisibility { get; set; } = new()
    {
        { "CurrentAction", true },
        { "DecisionFactors", true },
        { "Alternatives", true },
        { "Tips", true },
        { "RecentHistory", true },
    };

    #region Skill Quizzes (v3.11.0)

    public HashSet<string> CompletedQuizzes { get; set; } = new();

    /// <summary>Keyed by quiz id.</summary>
    public Dictionary<string, QuizAttemptData> BestQuizAttempts { get; set; } = new();

    public bool RequireQuizToProgress { get; set; } = false;

    #endregion

    #region Adaptive Explanations (v3.27.0)

    /// <summary>Adjusts verbosity to the detected skill level.</summary>
    public bool EnableAdaptiveExplanations { get; set; } = true;

    /// <summary>When set, used instead of the detected skill level.</summary>
    public SkillLevelOverride? SkillLevelOverride { get; set; }

    #endregion

    #region Concept Mastery (v3.28.0)

    /// <summary>Keyed by concept id, for example "whm.emergency_healing".</summary>
    public Dictionary<string, ConceptMasteryData> ConceptMastery { get; set; } = new();

    #endregion

    #region Lesson Recommendations (v3.10.0)

    public bool EnableRecommendations { get; set; } = true;

    private int _maxRecommendations = 3;
    public int MaxRecommendations
    {
        get => _maxRecommendations;
        set => _maxRecommendations = Math.Clamp(value, 1, 5);
    }

    /// <summary>Lesson ids the user dismissed from recommendations.</summary>
    public HashSet<string> DismissedRecommendations { get; set; } = new();

    #endregion

    #region Real-Time Coaching Hints (v3.49.0)

    public bool EnableCoachingHints { get; set; } = true;

    public bool HintOverlayVisible { get; set; } = true;

    /// <summary>Minimum seconds between hints.</summary>
    private float _hintCooldownSeconds = 10f;
    public float HintCooldownSeconds
    {
        get => _hintCooldownSeconds;
        set => _hintCooldownSeconds = Math.Clamp(value, 5f, 60f);
    }

    private float _hintDisplayDurationSeconds = 8f;
    public float HintDisplayDurationSeconds
    {
        get => _hintDisplayDurationSeconds;
        set => _hintDisplayDurationSeconds = Math.Clamp(value, 3f, 30f);
    }

    /// <summary>Pixels from the left edge.</summary>
    public float HintOverlayX { get; set; } = 10f;

    /// <summary>Pixels from the top edge.</summary>
    public float HintOverlayY { get; set; } = 300f;

    #endregion

    #region Coaching Personality (v3.51.0)

    public CoachingPersonality CoachingPersonality { get; set; } = CoachingPersonality.Encouraging;

    #endregion

    #region Spaced Repetition (v3.52.0)

    public bool EnableSpacedRepetition { get; set; } = true;

    /// <summary>Retention fraction below which a review is suggested.</summary>
    private float _spacedRepetitionReviewThreshold = 0.40f;
    public float SpacedRepetitionReviewThreshold
    {
        get => _spacedRepetitionReviewThreshold;
        set => _spacedRepetitionReviewThreshold = Math.Clamp(value, 0.1f, 0.8f);
    }

    /// <summary>Keyed by concept id.</summary>
    public Dictionary<string, ConceptRetentionData> ConceptRetention { get; set; } = new();

    #endregion
}

public enum ExplanationVerbosity
{
    Minimal,

    Normal,

    Detailed,
}

public sealed class QuizAttemptData
{
    public DateTime AttemptedAt { get; set; }

    /// <summary>Correct answers.</summary>
    public int Score { get; set; }

    public int TotalQuestions { get; set; }

    public bool Passed { get; set; }
}

public enum ExplanationPriority
{
    /// <summary>Routine damage and simple heals.</summary>
    Low = 0,

    Normal = 1,

    /// <summary>Cooldown use and emergency heals.</summary>
    High = 2,

    Critical = 3,
}

public enum SkillLevelOverride
{
    Beginner,

    Intermediate,

    Advanced,
}

/// <summary>Mastery counts successful applications in combat, not exposure.</summary>
public sealed class ConceptMasteryData
{
    public int Opportunities { get; set; }

    public int Successes { get; set; }

    public DateTime LastApplied { get; set; }

    /// <summary>0 to 1; 0 with no opportunities.</summary>
    public float SuccessRate => Opportunities > 0 ? (float)Successes / Opportunities : 0f;
}

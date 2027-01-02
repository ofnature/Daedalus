namespace Daedalus.Services.Training;

using System;

public sealed class QuizDefinition
{
    /// <summary>E.g. "whm.lesson_1.quiz".</summary>
    public string QuizId { get; init; } = string.Empty;

    /// <summary>E.g. "whm.lesson_1".</summary>
    public string LessonId { get; init; } = string.Empty;

    public string Title { get; init; } = string.Empty;

    /// <summary>Correct answers needed to pass.</summary>
    public int PassingScore { get; init; } = 4;

    public QuizQuestion[] Questions { get; init; } = Array.Empty<QuizQuestion>();
}

public sealed class QuizQuestion
{
    /// <summary>E.g. "whm.lesson_1.q1".</summary>
    public string QuestionId { get; init; } = string.Empty;

    /// <summary>E.g. "whm.emergency_healing".</summary>
    public string ConceptId { get; init; } = string.Empty;

    public string Scenario { get; init; } = string.Empty;

    public string Question { get; init; } = string.Empty;

    public string[] Options { get; init; } = Array.Empty<string>();

    /// <summary>0-based.</summary>
    public int CorrectIndex { get; init; }

    public string Explanation { get; init; } = string.Empty;
}

public sealed class QuizAttempt
{
    public string QuizId { get; init; } = string.Empty;

    public DateTime AttemptedAt { get; init; }

    /// <summary>-1 means not answered.</summary>
    public int[] SelectedAnswers { get; init; } = Array.Empty<int>();

    public int Score { get; init; }

    public bool Passed { get; init; }
}

namespace Daedalus.Services.Training;

using System;

public sealed class LessonDefinition
{
    /// <summary>E.g. "whm.lesson_1".</summary>
    public string LessonId { get; init; } = string.Empty;

    /// <summary>E.g. whm, sch, ast, sge.</summary>
    public string JobPrefix { get; init; } = string.Empty;

    /// <summary>E.g. "Healer Fundamentals".</summary>
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    /// <summary>1 to 7.</summary>
    public int LessonNumber { get; init; }

    /// <summary>LessonIds to complete first.</summary>
    public string[] Prerequisites { get; init; } = Array.Empty<string>();

    /// <summary>ConceptIds from TrainingModels.</summary>
    public string[] ConceptsCovered { get; init; } = Array.Empty<string>();

    public string[] KeyPoints { get; init; } = Array.Empty<string>();

    public string[] RelatedAbilities { get; init; } = Array.Empty<string>();

    public string[] Tips { get; init; } = Array.Empty<string>();
}

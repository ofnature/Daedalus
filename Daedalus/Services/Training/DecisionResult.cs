namespace Daedalus.Services.Training;

using System;

public enum ValidationOutcome
{
    Optimal,

    Acceptable,

    Suboptimal,
}

public sealed class DecisionResult
{
    public DateTime Timestamp { get; init; } = DateTime.Now;

    public uint ActualActionId { get; init; }

    public string ActualActionName { get; init; } = string.Empty;

    /// <summary>Null when the decision was optimal.</summary>
    public uint? OptimalActionId { get; init; }

    public string? OptimalActionName { get; init; }

    public ValidationOutcome Outcome { get; init; } = ValidationOutcome.Optimal;

    public string Symbol => Outcome switch
    {
        ValidationOutcome.Optimal => "✓",
        ValidationOutcome.Acceptable => "≈",
        ValidationOutcome.Suboptimal => "✗",
        _ => "?",
    };

    public string ShortExplanation { get; init; } = string.Empty;

    public string DetailedExplanation { get; init; } = string.Empty;

    /// <summary>Set only for acceptable and suboptimal decisions.</summary>
    public string? WhatWouldBeBetter { get; init; }

    public string? ConceptId { get; init; }

    /// <summary>Negative means potency lost; set only when calculable.</summary>
    public int? PotencyDifference { get; init; }

    /// <summary>E.g. wasted or overcapped gauge; set only when relevant.</summary>
    public string? GaugeImpact { get; init; }

    /// <summary>E.g. drift or missed uses; set only when relevant.</summary>
    public string? CooldownImpact { get; init; }

    public string? TargetName { get; init; }

    public string? ContextInfo { get; init; }

    public static DecisionResult Optimal(
        uint actionId,
        string actionName,
        string explanation,
        string? conceptId = null) => new()
        {
            ActualActionId = actionId,
            ActualActionName = actionName,
            Outcome = ValidationOutcome.Optimal,
            ShortExplanation = explanation,
            DetailedExplanation = explanation,
            ConceptId = conceptId,
        };

    public static DecisionResult Acceptable(
        uint actionId,
        string actionName,
        uint optimalActionId,
        string optimalActionName,
        string explanation,
        string whatWouldBeBetter,
        string? conceptId = null) => new()
        {
            ActualActionId = actionId,
            ActualActionName = actionName,
            OptimalActionId = optimalActionId,
            OptimalActionName = optimalActionName,
            Outcome = ValidationOutcome.Acceptable,
            ShortExplanation = explanation,
            DetailedExplanation = $"{explanation} {whatWouldBeBetter}",
            WhatWouldBeBetter = whatWouldBeBetter,
            ConceptId = conceptId,
        };

    public static DecisionResult Suboptimal(
        uint actionId,
        string actionName,
        uint optimalActionId,
        string optimalActionName,
        string explanation,
        string whatWouldBeBetter,
        string? conceptId = null,
        int? potencyDifference = null) => new()
        {
            ActualActionId = actionId,
            ActualActionName = actionName,
            OptimalActionId = optimalActionId,
            OptimalActionName = optimalActionName,
            Outcome = ValidationOutcome.Suboptimal,
            ShortExplanation = explanation,
            DetailedExplanation = $"{explanation} {whatWouldBeBetter}",
            WhatWouldBeBetter = whatWouldBeBetter,
            ConceptId = conceptId,
            PotencyDifference = potencyDifference,
        };
}

public sealed class DecisionStatistics
{
    public string ConceptId { get; init; } = string.Empty;

    public int TotalDecisions { get; set; }

    public int OptimalDecisions { get; set; }

    public int AcceptableDecisions { get; set; }

    public int SuboptimalDecisions { get; set; }

    /// <summary>0 to 1.</summary>
    public float OptimalRate => TotalDecisions > 0 ? (float)OptimalDecisions / TotalDecisions : 0f;

    /// <summary>0 to 1.</summary>
    public float AcceptableOrBetterRate => TotalDecisions > 0
        ? (float)(OptimalDecisions + AcceptableDecisions) / TotalDecisions
        : 0f;

    public void RecordDecision(ValidationOutcome outcome)
    {
        TotalDecisions++;
        switch (outcome)
        {
            case ValidationOutcome.Optimal:
                OptimalDecisions++;
                break;
            case ValidationOutcome.Acceptable:
                AcceptableDecisions++;
                break;
            case ValidationOutcome.Suboptimal:
                SuboptimalDecisions++;
                break;
        }
    }

    public void Reset()
    {
        TotalDecisions = 0;
        OptimalDecisions = 0;
        AcceptableDecisions = 0;
        SuboptimalDecisions = 0;
    }
}

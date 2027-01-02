namespace Daedalus.Services.Training;

public enum CoachingPersonality
{
    /// <summary>Default.</summary>
    Encouraging,

    Analytical,

    Strict,

    /// <summary>Only critical feedback.</summary>
    Silent,
}

public static class PersonalityTextGenerator
{
    public static string GetOptimalMessage(CoachingPersonality personality, string actionName) => personality switch
    {
        CoachingPersonality.Encouraging => $"Nice! {actionName} was the right call.",
        CoachingPersonality.Analytical => $"{actionName}: Optimal decision.",
        CoachingPersonality.Strict => $"{actionName}: Correct.",
        CoachingPersonality.Silent => string.Empty,
        _ => $"{actionName} was optimal.",
    };

    public static string GetAcceptableMessage(
        CoachingPersonality personality,
        string actionName,
        string optimalAction) => personality switch
    {
        CoachingPersonality.Encouraging => $"Good choice with {actionName}! {optimalAction} would have been slightly better.",
        CoachingPersonality.Analytical => $"{actionName}: Acceptable. Optimal: {optimalAction}.",
        CoachingPersonality.Strict => $"{actionName} works, but {optimalAction} was better.",
        CoachingPersonality.Silent => string.Empty,
        _ => $"{actionName} acceptable; {optimalAction} preferred.",
    };

    public static string GetSuboptimalMessage(
        CoachingPersonality personality,
        string actionName,
        string optimalAction,
        string? reason = null) => personality switch
    {
        CoachingPersonality.Encouraging => $"{actionName} wasn't ideal here. Try {optimalAction} next time!",
        CoachingPersonality.Analytical => $"{actionName}: Suboptimal. Should use: {optimalAction}.{(reason != null ? $" Reason: {reason}" : string.Empty)}",
        CoachingPersonality.Strict => $"Wrong. {optimalAction} was correct, not {actionName}.{(reason != null ? $" {reason}" : string.Empty)}",
        CoachingPersonality.Silent => string.Empty,
        _ => $"{actionName} suboptimal; use {optimalAction}.",
    };

    public static string GetHintMessage(
        CoachingPersonality personality,
        string conceptName,
        string tip) => personality switch
    {
        CoachingPersonality.Encouraging => $"Quick tip for {conceptName}: {tip}",
        CoachingPersonality.Analytical => $"[{conceptName}] {tip}",
        CoachingPersonality.Strict => $"{conceptName}: {tip}",
        CoachingPersonality.Silent => string.Empty,
        _ => tip,
    };

    public static string GetRecommendedActionMessage(
        CoachingPersonality personality,
        string action) => personality switch
    {
        CoachingPersonality.Encouraging => $"Try this: {action}",
        CoachingPersonality.Analytical => $"Recommended: {action}",
        CoachingPersonality.Strict => $"Do: {action}",
        CoachingPersonality.Silent => string.Empty,
        _ => action,
    };

    public static string GetSuccessMessage(
        CoachingPersonality personality,
        string conceptName) => personality switch
    {
        CoachingPersonality.Encouraging => $"Great job with {conceptName}!",
        CoachingPersonality.Analytical => $"{conceptName}: Success recorded.",
        CoachingPersonality.Strict => $"{conceptName}: Correct execution.",
        CoachingPersonality.Silent => string.Empty,
        _ => $"{conceptName} executed successfully.",
    };

    public static string GetStruggleMessage(
        CoachingPersonality personality,
        string conceptName,
        float successRate) => personality switch
    {
        CoachingPersonality.Encouraging => $"Keep practicing {conceptName} - you're at {successRate:P0} and improving!",
        CoachingPersonality.Analytical => $"{conceptName}: {successRate:P0} success rate. Below 60% threshold.",
        CoachingPersonality.Strict => $"{conceptName} needs work. Current: {successRate:P0}.",
        CoachingPersonality.Silent => string.Empty,
        _ => $"{conceptName}: {successRate:P0}",
    };

    public static string GetMasteryMessage(
        CoachingPersonality personality,
        string conceptName) => personality switch
    {
        CoachingPersonality.Encouraging => $"You've mastered {conceptName}! Excellent work!",
        CoachingPersonality.Analytical => $"{conceptName}: Mastery achieved (>85% success rate).",
        CoachingPersonality.Strict => $"{conceptName}: Mastered.",
        CoachingPersonality.Silent => string.Empty,
        _ => $"{conceptName} mastered.",
    };

    /// <summary>Silent shows only suboptimal decisions.</summary>
    public static bool ShouldShowFeedback(CoachingPersonality personality, ValidationOutcome outcome)
    {
        if (personality == CoachingPersonality.Silent)
        {
            return outcome == ValidationOutcome.Suboptimal;
        }

        return true;
    }

    public static bool ShouldShowHint(CoachingPersonality personality, HintPriority priority)
    {
        return personality switch
        {
            CoachingPersonality.Silent => priority >= HintPriority.Critical,
            CoachingPersonality.Strict => priority >= HintPriority.Normal,
            _ => true,
        };
    }
}

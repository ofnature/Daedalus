using Daedalus.Models.Action;

namespace Daedalus.Services.Action;

/// <summary>Level and job-quest availability for actions.</summary>
public static class ActionAvailability
{
    public static bool MeetsLevel(byte level, ActionDefinition action) => level >= action.MinLevel;

    /// <summary>A null <paramref name="actionService"/> checks level only.</summary>
    public static bool MeetsLevelAndLearned(byte level, IActionService? actionService, ActionDefinition action)
    {
        if (level < action.MinLevel)
            return false;

        return actionService is null || actionService.IsActionLearned(action.ActionId);
    }

    public static ActionDefinition Pick(byte level, IActionService? actionService, ActionDefinition upgrade, ActionDefinition fallback)
        => MeetsLevelAndLearned(level, actionService, upgrade) ? upgrade : fallback;

    public static ActionDefinition FirstAvailable(
        byte level,
        IActionService? actionService,
        ActionDefinition[] tiersHighestFirst,
        ActionDefinition fallback)
    {
        foreach (var action in tiersHighestFirst)
        {
            if (MeetsLevelAndLearned(level, actionService, action))
                return action;
        }

        return fallback;
    }

    public static ActionDefinition? FirstAvailableOrNull(
        byte level,
        IActionService? actionService,
        ActionDefinition[] tiersHighestFirst)
    {
        foreach (var action in tiersHighestFirst)
        {
            if (MeetsLevelAndLearned(level, actionService, action))
                return action;
        }

        return null;
    }
}

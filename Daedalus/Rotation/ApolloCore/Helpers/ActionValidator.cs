using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Daedalus.Config;
using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.ApolloCore.Helpers;

public static class ActionValidator
{
    /// <summary>Level and job-quest check.</summary>
    public static bool IsUnlocked(IPlayerCharacter player, IActionService actionService, ActionDefinition action)
        => ActionAvailability.MeetsLevelAndLearned(player.Level, actionService, action);

    /// <summary>Level check only; ignores whether the action is learned.</summary>
    public static bool IsUnlocked(IPlayerCharacter player, ActionDefinition action)
        => player.Level >= action.MinLevel;

    public static bool IsReady(IActionService actionService, ActionDefinition action)
    {
        return actionService.IsActionReady(action.ActionId);
    }

    public static bool CanExecute(
        IPlayerCharacter player,
        IActionService actionService,
        ActionDefinition action,
        Configuration config,
        Func<Configuration, bool> configCheck)
    {
        return configCheck(config) &&
               IsUnlocked(player, actionService, action) &&
               IsReady(actionService, action);
    }

    public static bool CanExecute(
        IPlayerCharacter player,
        IActionService actionService,
        ActionDefinition action,
        Configuration config,
        Func<Configuration, bool> configCheck,
        out string? reason)
    {
        if (!configCheck(config))
        {
            reason = "Disabled";
            return false;
        }

        if (!IsUnlocked(player, actionService, action))
        {
            reason = actionService.IsActionLearned(action.ActionId)
                ? $"Level {player.Level} < {action.MinLevel}"
                : $"{action.Name} not learned (job quest)";
            return false;
        }

        if (!IsReady(actionService, action))
        {
            reason = "On cooldown";
            return false;
        }

        reason = null;
        return true;
    }

    public static bool CanExecuteWithCooldownInfo(
        IPlayerCharacter player,
        IActionService actionService,
        ActionDefinition action,
        Configuration config,
        Func<Configuration, bool> configCheck,
        out string? reason)
    {
        if (!configCheck(config))
        {
            reason = "Disabled";
            return false;
        }

        if (!IsUnlocked(player, actionService, action))
        {
            reason = actionService.IsActionLearned(action.ActionId)
                ? $"Level {player.Level} < {action.MinLevel}"
                : $"{action.Name} not learned (job quest)";
            return false;
        }

        if (!IsReady(actionService, action))
        {
            var cd = actionService.GetCooldownRemaining(action.ActionId);
            reason = $"CD: {cd:F1}s";
            return false;
        }

        reason = null;
        return true;
    }

    /// <summary>Level, learned and cooldown check, without the config toggle.</summary>
    public static bool IsAvailable(
        IPlayerCharacter player,
        IActionService actionService,
        ActionDefinition action)
    {
        return IsUnlocked(player, actionService, action) && IsReady(actionService, action);
    }
}

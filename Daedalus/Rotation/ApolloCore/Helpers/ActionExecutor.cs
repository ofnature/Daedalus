using System.Numerics;
using Daedalus.Models;
using Daedalus.Models.Action;
using Daedalus.Rotation.ApolloCore.Context;

namespace Daedalus.Rotation.ApolloCore.Helpers;

public static class ActionExecutor
{
    public static bool ExecuteGcd(
        IApolloContext context,
        ActionDefinition action,
        ulong targetId,
        string targetName,
        uint? targetHp = null,
        string? planningState = null,
        bool appendThinAirNote = false)
    {
        var success = context.ActionService.ExecuteGcd(action, targetId);
        if (success)
        {
            var actionName = action.Name;
            if (appendThinAirNote && context.HasThinAir)
            {
                actionName += " + Thin Air";
            }

            context.Debug.PlannedAction = actionName;
            if (planningState is not null)
            {
                context.Debug.PlanningState = planningState;
            }
        }

        return success;
    }

    public static bool ExecuteOgcd(
        IApolloContext context,
        ActionDefinition action,
        ulong targetId,
        string targetName,
        uint? targetHp = null,
        string? plannedActionName = null)
    {
        var success = context.ActionService.ExecuteOgcd(action, targetId);
        if (success)
        {
            context.Debug.PlannedAction = plannedActionName ?? action.Name;
        }

        return success;
    }

    public static bool ExecuteGroundTargeted(
        IApolloContext context,
        ActionDefinition action,
        Vector3 position,
        string targetName,
        uint? targetHp = null,
        string? plannedActionName = null)
    {
        var success = context.ActionService.ExecuteGroundTargetedOgcd(action, position);
        if (success)
        {
            context.Debug.PlannedAction = plannedActionName ?? action.Name;
        }

        return success;
    }

    public static bool ExecuteHealingGcd(
        IApolloContext context,
        ActionDefinition action,
        ulong targetId,
        uint targetEntityId,
        string targetName,
        uint targetHp,
        int healAmount,
        string planningState)
    {
        context.HpPredictionService.RegisterPendingHeal(targetEntityId, healAmount);

        var success = context.ActionService.ExecuteGcd(action, targetId);
        if (success)
        {
            var actionName = action.Name;
            if (context.HasThinAir)
            {
                actionName += " + Thin Air";
            }

            context.Debug.PlannedAction = actionName;
            context.Debug.PlanningState = planningState;
        }
        else
        {
            context.HpPredictionService.ClearPendingHeals();
        }

        return success;
    }

    public static bool ExecuteHealingOgcd(
        IApolloContext context,
        ActionDefinition action,
        ulong targetId,
        uint targetEntityId,
        string targetName,
        uint targetHp,
        int healAmount,
        string? plannedActionName = null)
    {
        var success = context.ActionService.ExecuteOgcd(action, targetId);
        if (success)
        {
            context.Debug.PlannedAction = plannedActionName ?? action.Name;
            context.HpPredictionService.RegisterPendingHeal(targetEntityId, healAmount);
        }

        return success;
    }
}

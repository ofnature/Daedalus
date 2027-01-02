using System;
using Daedalus.Config;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>Records training decisions.</summary>
public static class TrainingHelper
{
    /// <example>
    /// TrainingHelper.Decision(service)
    ///     .Action(actionId, actionName)
    ///     .AsMitigation(selfHpPercent)
    ///     .Reason("Using Vengeance", "Tankbuster mitigation")
    ///     .Factors("Tankbuster incoming", "HP below 70%")
    ///     .Tip("Use Vengeance early for full duration")
    ///     .Concept(WarConcepts.Vengeance)
    ///     .Record();
    /// </example>
    public static DecisionBuilder Decision(ITrainingService? service)
        => new DecisionBuilder(service);

    public static void RecordDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string category,
        string? targetName,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.Normal,
        DecisionContext? context = null)
    {
        if (service?.IsTrainingEnabled != true)
            return;

        service.RecordDecision(new ActionExplanation
        {
            Timestamp = DateTime.UtcNow,
            ActionId = actionId,
            ActionName = actionName,
            Category = category,
            TargetName = targetName,
            ShortReason = shortReason,
            DetailedReason = detailedReason,
            Factors = factors,
            Alternatives = alternatives,
            Tip = tip,
            ConceptId = conceptId,
            Priority = priority,
            Context = context,
        });
    }

    public static void RecordHealDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string? targetName,
        float targetHpPercent,
        int healAmount,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.Normal)
    {
        RecordDecision(
            service, actionId, actionName, DecisionCategory.Healing, targetName,
            shortReason, detailedReason, factors, alternatives, tip, conceptId, priority,
            new DecisionContext { TargetHpPercent = targetHpPercent, HealAmount = healAmount });
    }

    public static void RecordDefensiveDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string? targetName,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.High)
    {
        RecordDecision(
            service, actionId, actionName, DecisionCategory.Defensive, targetName,
            shortReason, detailedReason, factors, alternatives, tip, conceptId, priority);
    }

    public static void RecordDamageDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string? targetName,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.Low)
    {
        RecordDecision(
            service, actionId, actionName, DecisionCategory.Damage, targetName,
            shortReason, detailedReason, factors, alternatives, tip, conceptId, priority);
    }

    public static void RecordUtilityDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string? targetName,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.Normal)
    {
        RecordDecision(
            service, actionId, actionName, DecisionCategory.Utility, targetName,
            shortReason, detailedReason, factors, alternatives, tip, conceptId, priority);
    }

    public static void RecordBuffDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string? targetName,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.Normal)
    {
        RecordDecision(
            service, actionId, actionName, DecisionCategory.Buff, targetName,
            shortReason, detailedReason, factors, alternatives, tip, conceptId, priority);
    }

    public static void RecordResourceDecision(
        ITrainingService? service,
        uint actionId,
        string actionName,
        string? targetName,
        string shortReason,
        string detailedReason,
        string[] factors,
        string[] alternatives,
        string tip,
        string conceptId,
        ExplanationPriority priority = ExplanationPriority.Normal)
    {
        RecordDecision(
            service, actionId, actionName, DecisionCategory.ResourceManagement, targetName,
            shortReason, detailedReason, factors, alternatives, tip, conceptId, priority);
    }
}

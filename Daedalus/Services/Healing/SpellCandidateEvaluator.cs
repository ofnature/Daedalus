using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Services.Healing;

public record SpellEvaluationResult
{
    public bool IsValid { get; init; }
    public ActionDefinition? Action { get; init; }
    public int HealAmount { get; init; }
    public string? RejectionReason { get; init; }
}

/// <summary>Level, learned, config, cooldown and overheal checks for heal candidates, recorded for the debug view.</summary>
public class SpellCandidateEvaluator
{
    private readonly IActionService actionService;
    private readonly ISpellEnablementService enablementService;
    private readonly List<SpellCandidateDebug> candidates = [];

    public SpellCandidateEvaluator(
        IActionService actionService,
        ISpellEnablementService enablementService)
    {
        this.actionService = actionService;
        this.enablementService = enablementService;
    }

    public IReadOnlyList<SpellCandidateDebug> Candidates => candidates;

    public void ClearCandidates()
    {
        candidates.Clear();
    }

    /// <summary>Sync-aware, unlike a MinLevel comparison.</summary>
    public bool IsActionLearned(uint actionId) => actionService.IsActionLearned(actionId);

    /// <param name="missingHp">0 skips the overheal check.</param>
    /// <param name="overhealTolerancePercent">Fraction, 0.02 is 2%.</param>
    public SpellEvaluationResult EvaluateSingleTarget(
        ActionDefinition action,
        byte playerLevel,
        int mind, int det, int wd,
        IBattleChara? target = null,
        int missingHp = 0,
        float overhealTolerancePercent = 0.02f)
    {
        if (playerLevel < action.MinLevel)
        {
            var reason = $"Level too low ({playerLevel} < {action.MinLevel})";
            TrackRejected(action, 0, reason);
            return new SpellEvaluationResult { IsValid = false, RejectionReason = reason };
        }

        // Level sync can remove an action whose MinLevel passes; ActionManager reports 565 for it.
        if (!actionService.IsActionLearned(action.ActionId))
        {
            TrackRejected(action, 0, "Not learned (quest locked or level synced out)");
            return new SpellEvaluationResult { IsValid = false, RejectionReason = "Not learned (quest locked or level synced out)" };
        }

        if (!enablementService.IsSpellEnabled(action.ActionId))
        {
            TrackRejected(action, 0, "Disabled in config");
            return new SpellEvaluationResult { IsValid = false, RejectionReason = "Disabled in config" };
        }

        if (!actionService.IsActionReady(action.ActionId))
        {
            TrackRejected(action, 0, "On cooldown");
            return new SpellEvaluationResult { IsValid = false, RejectionReason = "On cooldown" };
        }

        var healAmount = action.EstimateHealAmount(mind, det, wd, playerLevel);

        // Potency-based heals only, so Benediction is never rejected as overheal.
        var overhealTolerance = (int)(missingHp * overhealTolerancePercent);
        if (missingHp > 0 && action.HealPotency > 0 && healAmount > missingHp + overhealTolerance)
        {
            var overhealPercent = missingHp > 0 ? (healAmount - missingHp) * 100f / missingHp : 0;
            var reason = $"Would overheal ({healAmount} > {missingHp + overhealTolerance} threshold, {overhealPercent:F0}% waste)";
            TrackRejected(action, healAmount, reason);
            return new SpellEvaluationResult { IsValid = false, RejectionReason = reason };
        }

        TrackValid(action, healAmount);

        return new SpellEvaluationResult
        {
            IsValid = true,
            Action = action,
            HealAmount = healAmount
        };
    }

    /// <summary>No overheal check.</summary>
    public SpellEvaluationResult EvaluateAoE(
        ActionDefinition action,
        byte playerLevel,
        int mind, int det, int wd)
    {
        return EvaluateAoE(action, playerLevel, mind, det, wd, 0, false, 0.15f);
    }

    /// <param name="overhealTolerancePercent">Fraction, 0.15 is 15%.</param>
    public SpellEvaluationResult EvaluateAoE(
        ActionDefinition action,
        byte playerLevel,
        int mind, int det, int wd,
        int averageMissingHp,
        bool enableOverhealCheck,
        float overhealTolerancePercent = 0.15f)
    {
        if (playerLevel < action.MinLevel)
        {
            var reason = $"Level too low ({playerLevel} < {action.MinLevel})";
            TrackRejected(action, 0, reason);
            return new SpellEvaluationResult { IsValid = false, RejectionReason = reason };
        }

        if (!actionService.IsActionLearned(action.ActionId))
        {
            TrackRejected(action, 0, "Not learned (quest locked or level synced out)");
            return new SpellEvaluationResult { IsValid = false, RejectionReason = "Not learned (quest locked or level synced out)" };
        }

        if (!enablementService.IsSpellEnabled(action.ActionId))
        {
            TrackRejected(action, 0, "Disabled in config");
            return new SpellEvaluationResult { IsValid = false, RejectionReason = "Disabled in config" };
        }

        if (!actionService.IsActionReady(action.ActionId))
        {
            TrackRejected(action, 0, "On cooldown");
            return new SpellEvaluationResult { IsValid = false, RejectionReason = "On cooldown" };
        }

        var healAmount = action.EstimateHealAmount(mind, det, wd, playerLevel);

        if (enableOverhealCheck && averageMissingHp > 0 && action.HealPotency > 0)
        {
            var overhealTolerance = (int)(averageMissingHp * overhealTolerancePercent);
            if (healAmount > averageMissingHp + overhealTolerance)
            {
                var overhealPercent = (healAmount - averageMissingHp) * 100f / averageMissingHp;
                var reason = $"Would overheal AoE ({healAmount} > avg {averageMissingHp + overhealTolerance} threshold, {overhealPercent:F0}% waste)";
                TrackRejected(action, healAmount, reason);
                return new SpellEvaluationResult { IsValid = false, RejectionReason = reason };
            }
        }

        TrackValid(action, healAmount);

        return new SpellEvaluationResult
        {
            IsValid = true,
            Action = action,
            HealAmount = healAmount
        };
    }

    public void TrackRejected(ActionDefinition action, int healAmount, string reason)
    {
        candidates.Add(new SpellCandidateDebug
        {
            SpellName = action.Name,
            ActionId = action.ActionId,
            HealAmount = healAmount,
            Efficiency = 0,
            Score = 0,
            Bonuses = "",
            WasSelected = false,
            RejectionReason = reason
        });
    }

    private void TrackValid(ActionDefinition action, int healAmount)
    {
        candidates.Add(new SpellCandidateDebug
        {
            SpellName = action.Name,
            ActionId = action.ActionId,
            HealAmount = healAmount,
            Efficiency = 1.0f,
            Score = 1.0f,
            Bonuses = "Tiered priority",
            WasSelected = false,
            RejectionReason = null
        });
    }

    public void MarkAsSelected(uint actionId)
    {
        for (int i = 0; i < candidates.Count; i++)
        {
            if (candidates[i].ActionId == actionId)
            {
                candidates[i] = candidates[i] with { WasSelected = true };
                break;
            }
        }
    }

    public List<SpellCandidateDebug> GetCandidatesCopy()
    {
        return [.. candidates];
    }
}

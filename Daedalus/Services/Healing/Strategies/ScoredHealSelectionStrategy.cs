using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Services.Healing.Models;
using Daedalus.Services.Prediction;

namespace Daedalus.Services.Healing.Strategies;

public sealed record HealScoreContext
{
    public required ActionDefinition Action { get; init; }

    public required int HealAmount { get; init; }

    public required int MissingHp { get; init; }

    public required bool HasFreecure { get; init; }

    public required bool IsWeaveWindow { get; init; }

    public required int LilyCount { get; init; }

    public required int BloodLilyCount { get; init; }

    public required bool IsInMpConservationMode { get; init; }

    public HpTrend TargetTrend { get; init; } = HpTrend.Stable;

    /// <summary>Seconds.</summary>
    public float TimeToDeath { get; init; } = float.MaxValue;

    public required HealingConfig Config { get; init; }
}

/// <summary>
/// Scores every available heal on weighted factors and picks the highest.
/// </summary>
public sealed class ScoredHealSelectionStrategy : IHealSelectionStrategy
{
    public string StrategyName => "Scored";

    /// <inheritdoc/>
    public (ActionDefinition? action, int healAmount, string selectionReason) SelectBestSingleHeal(
        HealSelectionContext context,
        SpellCandidateEvaluator evaluator)
    {
        if (context.MissingHp <= 0)
        {
            return (null, 0, "Target doesn't need healing (missingHp <= 0)");
        }

        var candidates = new List<(ActionDefinition action, int healAmount, float score, string reason)>();

        if (context.LilyCount > 0)
        {
            var result = evaluator.EvaluateSingleTarget(
                WHMActions.AfflatusSolace,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.Target);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateHealScore(new HealScoreContext
                {
                    Action = result.Action,
                    HealAmount = result.HealAmount,
                    MissingHp = context.MissingHp,
                    HasFreecure = context.HasFreecure,
                    IsWeaveWindow = context.IsWeaveWindow,
                    LilyCount = context.LilyCount,
                    BloodLilyCount = context.BloodLilyCount,
                    IsInMpConservationMode = context.IsInMpConservationMode,
                    TargetTrend = context.TargetTrend,
                    TimeToDeath = context.TimeToDeath,
                    Config = context.Config
                }, context.Config.ScoreWeights);
                candidates.Add((result.Action, result.HealAmount, score, $"Lily heal (score: {score:F2})"));
            }
        }

        var needsRegen = (!context.HasRegen || context.RegenRemaining < FFXIVConstants.RegenRefreshThreshold) &&
                         context.HpPercent < FFXIVConstants.RegenHpThreshold;
        if (needsRegen)
        {
            var result = evaluator.EvaluateSingleTarget(
                WHMActions.Regen,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.Target);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateHealScore(new HealScoreContext
                {
                    Action = result.Action,
                    HealAmount = result.HealAmount,
                    MissingHp = context.MissingHp,
                    HasFreecure = context.HasFreecure,
                    IsWeaveWindow = context.IsWeaveWindow,
                    LilyCount = context.LilyCount,
                    BloodLilyCount = context.BloodLilyCount,
                    IsInMpConservationMode = context.IsInMpConservationMode,
                    TargetTrend = context.TargetTrend,
                    TimeToDeath = context.TimeToDeath,
                    Config = context.Config
                }, context.Config.ScoreWeights);
                candidates.Add((result.Action, result.HealAmount, score, $"Regen (score: {score:F2})"));
            }
        }

        {
            var result = evaluator.EvaluateSingleTarget(
                WHMActions.CureII,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.Target,
                context.MissingHp);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateHealScore(new HealScoreContext
                {
                    Action = result.Action,
                    HealAmount = result.HealAmount,
                    MissingHp = context.MissingHp,
                    HasFreecure = context.HasFreecure,
                    IsWeaveWindow = context.IsWeaveWindow,
                    LilyCount = context.LilyCount,
                    BloodLilyCount = context.BloodLilyCount,
                    IsInMpConservationMode = context.IsInMpConservationMode,
                    TargetTrend = context.TargetTrend,
                    TimeToDeath = context.TimeToDeath,
                    Config = context.Config
                }, context.Config.ScoreWeights);
                var freecureNote = context.HasFreecure ? " (Freecure!)" : "";
                candidates.Add((result.Action, result.HealAmount, score, $"Cure II{freecureNote} (score: {score:F2})"));
            }
        }

        // Cure only until Cure II is usable (level and learned): after that Cure is strictly worse per GCD
        // and would otherwise win whenever Cure II takes the overheal penalty.
        if (!(context.Player.Level >= WHMActions.CureII.MinLevel && evaluator.IsActionLearned(WHMActions.CureII.ActionId)))
        {
            var result = evaluator.EvaluateSingleTarget(
                WHMActions.Cure,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.Target,
                context.MissingHp);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateHealScore(new HealScoreContext
                {
                    Action = result.Action,
                    HealAmount = result.HealAmount,
                    MissingHp = context.MissingHp,
                    HasFreecure = context.HasFreecure,
                    IsWeaveWindow = context.IsWeaveWindow,
                    LilyCount = context.LilyCount,
                    BloodLilyCount = context.BloodLilyCount,
                    IsInMpConservationMode = context.IsInMpConservationMode,
                    TargetTrend = context.TargetTrend,
                    TimeToDeath = context.TimeToDeath,
                    Config = context.Config
                }, context.Config.ScoreWeights);
                candidates.Add((result.Action, result.HealAmount, score, $"Cure (score: {score:F2})"));
            }
        }

        if (candidates.Count == 0)
            return (null, 0, "No valid candidates");

        var best = candidates.OrderByDescending(c => c.score).First();

        evaluator.MarkAsSelected(best.action.ActionId);

        return (best.action, best.healAmount, best.reason);
    }

    /// <inheritdoc/>
    public (ActionDefinition? action, int healAmount, IBattleChara? cureIIITarget, string selectionReason) SelectBestAoEHeal(
        AoEHealSelectionContext context,
        SpellCandidateEvaluator evaluator)
    {
        var hasSelfCenteredTargets = context.InjuredCount >= context.Config.AoEHealMinTargets;
        var hasCureIIITargets = context.CureIIITargetCount >= context.Config.AoEHealMinTargets;

        if (!hasSelfCenteredTargets && !hasCureIIITargets)
        {
            return (null, 0, null,
                $"Not enough targets (self:{context.InjuredCount}, CureIII:{context.CureIIITargetCount} < {context.Config.AoEHealMinTargets} min)");
        }

        var candidates = new List<(ActionDefinition action, int healAmount, IBattleChara? target, float score, string reason)>();

        if (context.LilyCount > 0 && hasSelfCenteredTargets)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.AfflatusRapture,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateAoEScore(result.Action, result.HealAmount, context);
                candidates.Add((result.Action, result.HealAmount, null, score, $"Lily AoE (score: {score:F2})"));
            }
        }

        if (hasCureIIITargets && context.CureIIITarget is not null)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.CureIII,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateAoEScore(result.Action, result.HealAmount, context);
                score *= 1.0f + (context.CureIIITargetCount * 0.1f);
                candidates.Add((result.Action, result.HealAmount, context.CureIIITarget, score,
                    $"Cure III on {context.CureIIITarget.Name} (score: {score:F2})"));
            }
        }

        if (hasSelfCenteredTargets && !context.AnyHaveRegen)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.MedicaIII,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateAoEScore(result.Action, result.HealAmount, context);
                candidates.Add((result.Action, result.HealAmount, null, score, $"Medica III (score: {score:F2})"));
            }
        }

        if (hasSelfCenteredTargets && !context.AnyHaveRegen)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.MedicaII,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateAoEScore(result.Action, result.HealAmount, context);
                candidates.Add((result.Action, result.HealAmount, null, score, $"Medica II (score: {score:F2})"));
            }
        }

        if (hasSelfCenteredTargets)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.Medica,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                var score = CalculateAoEScore(result.Action, result.HealAmount, context);
                candidates.Add((result.Action, result.HealAmount, null, score, $"Medica (score: {score:F2})"));
            }
        }

        if (candidates.Count == 0)
            return (null, 0, null, "No valid candidates");

        var best = candidates.OrderByDescending(c => c.score).First();

        evaluator.MarkAsSelected(best.action.ActionId);

        return (best.action, best.healAmount, best.target, best.reason);
    }

    private static float CalculateHealScore(HealScoreContext context, HealingScoreWeights weights)
    {
        var action = context.Action;
        var score = 0f;

        // 30000 is roughly a Benediction-sized heal.
        var potencyEfficiency = Math.Min(context.HealAmount / 30000f, 1f);
        score += potencyEfficiency * weights.Potency;

        var mpEfficiency = action.MpCost switch
        {
            0 => 1.0f,
            _ when context.HasFreecure && action.ActionId == WHMActions.CureII.ActionId => 1.0f,
            _ => Math.Max(0f, 1f - (action.MpCost / 1500f))
        };
        score += mpEfficiency * weights.MpEfficiency;

        var lilyBenefit = 0f;
        var isLilyHeal = action.ActionId == WHMActions.AfflatusSolace.ActionId ||
                         action.ActionId == WHMActions.AfflatusRapture.ActionId;
        if (isLilyHeal && context.LilyCount > 0)
        {
            lilyBenefit = context.BloodLilyCount switch
            {
                0 => 1.0f,
                1 => 0.85f,
                2 => 0.70f,
                _ => 0.3f
            };

            if (context.IsInMpConservationMode)
                lilyBenefit = Math.Min(1f, lilyBenefit + 0.2f);
        }
        score += lilyBenefit * weights.LilyBenefit;

        var freecureBonus = 0f;
        if (context.HasFreecure && action.ActionId == WHMActions.CureII.ActionId)
        {
            freecureBonus = 1.0f;
        }
        score += freecureBonus * weights.FreecureBonus;

        var ogcdBonus = 0f;
        if (context.IsWeaveWindow && action.IsOGCD)
        {
            ogcdBonus = 1.0f;
        }
        score += ogcdBonus * weights.OgcdBonus;

        var overhealPenalty = 0f;
        if (context.MissingHp > 0)
        {
            var overhealRatio = (float)context.HealAmount / context.MissingHp;
            if (overhealRatio > 1.5f)
            {
                overhealPenalty = Math.Min(1f, (overhealRatio - 1.5f) / 2f);
            }
        }
        else
        {
            overhealPenalty = 1.0f;
        }
        score -= overhealPenalty * weights.OverhealPenalty;

        if (context.Config.EnableSurvivabilityTrending)
        {
            if (context.TargetTrend == HpTrend.Falling || context.TargetTrend == HpTrend.Critical)
            {
                var fallingBonus = context.Config.FallingTargetUrgencyBonus;

                if (context.TargetTrend == HpTrend.Critical)
                    fallingBonus *= 2f;

                score += fallingBonus;
            }

            if (context.TimeToDeath < context.Config.LowTtdThresholdSeconds)
            {
                // Full bonus at 0 TTD, none at the threshold.
                var ttdRatio = 1f - (context.TimeToDeath / context.Config.LowTtdThresholdSeconds);
                var ttdBonus = context.Config.LowTtdUrgencyBonus * ttdRatio;
                score += ttdBonus;
            }
        }

        return Math.Max(0f, score);
    }

    private static float CalculateAoEScore(ActionDefinition action, int healAmount, AoEHealSelectionContext context)
    {
        var score = 0f;

        var potencyEfficiency = Math.Min(healAmount / 15000f, 1f);
        score += potencyEfficiency * 0.25f;

        var mpEfficiency = action.MpCost switch
        {
            0 => 1.0f,
            _ => Math.Max(0f, 1f - (action.MpCost / 2000f))
        };
        score += mpEfficiency * 0.2f;

        var isLilyHeal = action.ActionId == WHMActions.AfflatusRapture.ActionId;
        if (isLilyHeal && context.LilyCount > 0)
        {
            var lilyBenefit = context.BloodLilyCount switch
            {
                0 => 1.0f,
                1 => 0.85f,
                2 => 0.70f,
                _ => 0.3f
            };
            if (context.IsInMpConservationMode)
                lilyBenefit = Math.Min(1f, lilyBenefit + 0.2f);
            score += lilyBenefit * 0.3f;
        }

        var targetBonus = Math.Min(context.InjuredCount / 8f, 1f);
        score += targetBonus * 0.15f;

        if (!context.AnyHaveRegen &&
            (action.ActionId == WHMActions.MedicaII.ActionId ||
             action.ActionId == WHMActions.MedicaIII.ActionId))
        {
            score += 0.1f;
        }

        return score;
    }
}

using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Services.Healing.Models;

namespace Daedalus.Services.Healing.Strategies;

/// <summary>
/// Fixed tier order: lily heals, then Regen, then GCD heals. oGCD heals are chosen elsewhere.
/// </summary>
public sealed class TieredHealSelectionStrategy : IHealSelectionStrategy
{
    /// <summary>
    /// Below this HP fraction a GCD heal rejected for overheal fires anyway.
    /// </summary>
    public const float ForcedGcdHealHpPercent = 0.65f;

    public string StrategyName => "Tier-Based";

    /// <inheritdoc/>
    public (ActionDefinition? action, int healAmount, string selectionReason) SelectBestSingleHeal(
        HealSelectionContext context,
        SpellCandidateEvaluator evaluator)
    {
        if (context.MissingHp <= 0)
        {
            return (null, 0, "Target doesn't need healing (missingHp <= 0)");
        }

        ActionDefinition? selectedAction = null;
        int selectedHealAmount = 0;
        string selectionReason = "No valid candidates";

        var shouldUseLily = context.LilyCount > 0 &&
            (ShouldPreferLilyHeal(context) ||
             (context.IsInMpConservationMode && context.Config.PreferLiliesInConservationMode));

        if (shouldUseLily)
        {
            var result = evaluator.EvaluateSingleTarget(
                WHMActions.AfflatusSolace,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.Target);

            if (result.IsValid && result.Action is not null)
            {
                selectedAction = result.Action;
                selectedHealAmount = result.HealAmount;
                var mpNote = context.IsInMpConservationMode ? ", MP conservation" : "";
                selectionReason = $"Tier 1: Lily heal ({context.LilyCount} lilies, {context.BloodLilyCount}/3 Blood, {context.LilyStrategy}{mpNote})";
            }
        }
        else if (context.LilyCount == 0)
        {
            evaluator.TrackRejected(WHMActions.AfflatusSolace, 0, "No lilies available");
        }
        else
        {
            evaluator.TrackRejected(WHMActions.AfflatusSolace, 0,
                $"Strategy {context.LilyStrategy}: Blood {context.BloodLilyCount}/3, HP {context.HpPercent:P0}");
        }

        if (selectedAction is null)
        {
            // Damage rate in HP per second: apply Regen earlier under heavy damage, later under light.
            var dynamicRegenThreshold = context.DamageRate switch
            {
                > 300f => 0.75f,
                < 100f => 0.45f,
                _ => FFXIVConstants.RegenHpThreshold
            };
            var targetBelowThreshold = context.HpPercent < dynamicRegenThreshold;
            var needsRegen = (!context.HasRegen || context.RegenRemaining < FFXIVConstants.RegenRefreshThreshold)
                && targetBelowThreshold;

            if (needsRegen)
            {
                var result = evaluator.EvaluateSingleTarget(
                    WHMActions.Regen,
                    context.Player.Level,
                    context.Mind, context.Det, context.Wd,
                    context.Target);

                if (result.IsValid && result.Action is not null)
                {
                    selectedAction = result.Action;
                    selectedHealAmount = result.HealAmount;
                    selectionReason = context.HasRegen ? "Tier 2: Regen (refresh)" : "Tier 2: Regen";
                }
            }
            else if (!targetBelowThreshold)
            {
                evaluator.TrackRejected(WHMActions.Regen, 0,
                    $"HP {context.HpPercent:P0} >= {dynamicRegenThreshold:P0} threshold (DPS: {context.DamageRate:F0})");
            }
            else
            {
                evaluator.TrackRejected(WHMActions.Regen, 0,
                    $"Already has Regen ({context.RegenRemaining:F1}s remaining)");
            }
        }

        // Cure only until Cure II is usable. When Cure II would overheal, no GCD heal is chosen
        // (Cure is not a fallback): lilies, oGCDs and Regen cover small deficits.
        if (selectedAction is null)
        {
            // IsActionLearned reports synced-out actions as not learned, so this is sync-aware.
            var cureIiUnlocked = context.Player.Level >= WHMActions.CureII.MinLevel
                && evaluator.IsActionLearned(WHMActions.CureII.ActionId);
            var gcdHeal = cureIiUnlocked ? WHMActions.CureII : WHMActions.Cure;
            var tierLabel = cureIiUnlocked ? "Tier 3: Cure II" : "Tier 3: Cure (pre-Lv.30 or synced)";

            var result = evaluator.EvaluateSingleTarget(
                gcdHeal,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.Target,
                context.MissingHp,
                context.Config.SingleTargetOverhealTolerance);

            if (result.IsValid && result.Action is not null)
            {
                selectedAction = result.Action;
                selectedHealAmount = result.HealAmount;
                selectionReason = tierLabel;
            }
            else if (context.HpPercent <= ForcedGcdHealHpPercent)
            {
                // At low levels every Cure II overheals a small HP pool and there are no lilies
                // or oGCD heals yet, so below the threshold accept the overheal.
                var forced = evaluator.EvaluateSingleTarget(
                    gcdHeal,
                    context.Player.Level,
                    context.Mind, context.Det, context.Wd,
                    context.Target,
                    context.MissingHp,
                    overhealTolerancePercent: 100f);

                if (forced.IsValid && forced.Action is not null)
                {
                    selectedAction = forced.Action;
                    selectedHealAmount = forced.HealAmount;
                    selectionReason = tierLabel + " (forced — low HP, overheal accepted)";
                }
            }
        }

        if (selectedAction is not null)
        {
            evaluator.MarkAsSelected(selectedAction.ActionId);
        }

        return (selectedAction, selectedHealAmount, selectionReason);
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

        ActionDefinition? selectedAction = null;
        int selectedHealAmount = 0;
        string selectionReason = "No valid candidates";
        IBattleChara? selectedCureIIITarget = null;

        var shouldUseLilyAoE = context.LilyCount > 0 && hasSelfCenteredTargets &&
            (ShouldPreferLilyHealForAoE(context) ||
             (context.IsInMpConservationMode && context.Config.PreferLiliesInConservationMode));

        if (shouldUseLilyAoE)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.AfflatusRapture,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                selectedAction = result.Action;
                selectedHealAmount = result.HealAmount;
                var mpNote = context.IsInMpConservationMode ? ", MP conservation" : "";
                selectionReason = $"Tier 1: Lily AoE heal ({context.LilyCount} lilies, {context.BloodLilyCount}/3 Blood, {context.LilyStrategy}{mpNote})";
            }
        }
        else if (context.LilyCount == 0)
        {
            evaluator.TrackRejected(WHMActions.AfflatusRapture, 0, "No lilies available");
        }
        else if (!hasSelfCenteredTargets)
        {
            evaluator.TrackRejected(WHMActions.AfflatusRapture, 0,
                $"Not enough self-centered targets ({context.InjuredCount})");
        }
        else
        {
            evaluator.TrackRejected(WHMActions.AfflatusRapture, 0,
                $"Strategy {context.LilyStrategy}: Blood {context.BloodLilyCount}/3");
        }

        // Cure III needs the party stacked within 10y of its target.
        if (selectedAction is null && hasCureIIITargets && context.CureIIITarget is not null)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.CureIII,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.AverageMissingHp,
                false,
                context.Config.AoEOverhealTolerance);

            if (result.IsValid && result.Action is not null)
            {
                selectedAction = result.Action;
                selectedHealAmount = result.HealAmount;
                selectedCureIIITarget = context.CureIIITarget;
                selectionReason = $"Tier 1.5: Cure III ({context.CureIIITargetCount} stacked around {context.CureIIITarget.Name})";
            }
        }
        else if (selectedAction is null && !hasCureIIITargets)
        {
            evaluator.TrackRejected(WHMActions.CureIII, 0,
                $"Not enough stacked targets ({context.CureIIITargetCount} < {context.Config.AoEHealMinTargets})");
        }
        else if (selectedAction is null && context.CureIIITarget is null)
        {
            evaluator.TrackRejected(WHMActions.CureIII, 0, "No valid Cure III target");
        }

        if (selectedAction is null && hasSelfCenteredTargets)
        {
            if (context.AnyHaveRegen)
            {
                evaluator.TrackRejected(WHMActions.MedicaIII, 0, "Would overwrite existing regen");
            }
            else
            {
                var result = evaluator.EvaluateAoE(
                    WHMActions.MedicaIII,
                    context.Player.Level,
                    context.Mind, context.Det, context.Wd,
                    context.AverageMissingHp,
                    false,
                    context.Config.AoEOverhealTolerance);

                if (result.IsValid && result.Action is not null)
                {
                    selectedAction = result.Action;
                    selectedHealAmount = result.HealAmount;
                    selectionReason = "Tier 2: Medica III (HoT)";
                }
            }
        }

        if (selectedAction is null && hasSelfCenteredTargets)
        {
            if (context.AnyHaveRegen)
            {
                evaluator.TrackRejected(WHMActions.MedicaII, 0, "Would overwrite existing regen");
            }
            else
            {
                var result = evaluator.EvaluateAoE(
                    WHMActions.MedicaII,
                    context.Player.Level,
                    context.Mind, context.Det, context.Wd,
                    context.AverageMissingHp,
                    false,
                    context.Config.AoEOverhealTolerance);

                if (result.IsValid && result.Action is not null)
                {
                    selectedAction = result.Action;
                    selectedHealAmount = result.HealAmount;
                    selectionReason = "Tier 3: Medica II (HoT)";
                }
            }
        }

        if (selectedAction is null && hasSelfCenteredTargets)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.Medica,
                context.Player.Level,
                context.Mind, context.Det, context.Wd,
                context.AverageMissingHp,
                false,
                context.Config.AoEOverhealTolerance);

            if (result.IsValid && result.Action is not null)
            {
                selectedAction = result.Action;
                selectedHealAmount = result.HealAmount;
                selectionReason = "Tier 4: Medica (fallback)";
            }
        }

        // Rapture even against the lily strategy when nothing else qualified.
        if (selectedAction is null && context.LilyCount > 0 && hasSelfCenteredTargets)
        {
            var result = evaluator.EvaluateAoE(
                WHMActions.AfflatusRapture,
                context.Player.Level,
                context.Mind, context.Det, context.Wd);

            if (result.IsValid && result.Action is not null)
            {
                selectedAction = result.Action;
                selectedHealAmount = result.HealAmount;
                selectionReason = $"Tier 5: Lily AoE fallback ({context.LilyCount} lilies, strategy {context.LilyStrategy})";
            }
        }

        if (selectedAction is not null)
        {
            evaluator.MarkAsSelected(selectedAction.ActionId);
        }

        return (selectedAction, selectedHealAmount, selectedCureIIITarget, selectionReason);
    }

    private static bool ShouldPreferLilyHeal(HealSelectionContext context)
    {
        if (context.LilyCount == 0)
            return false;

        // A lily comes every 20s, so after a minute spend them to reach Afflatus Misery.
        if (context.CombatDuration > 60f && context.BloodLilyCount >= 2 && context.LilyCount > 0)
            return true;

        // At 3 blood lilies a held lily would overcap.
        if (context.BloodLilyCount >= 3 && context.LilyCount > 0)
            return true;

        if (context.Config.EnableAggressiveLilyFlush && context.BloodLilyCount >= 2)
            return true;

        // Lily heals are instant, which matters under heavy damage.
        if (context.Config.EnableDamageAwareLilySelection && context.DamageRate > 0)
        {
            if (context.DamageRate >= context.Config.AggressiveLilyDamageRate)
                return true;

            if (context.DamageRate >= context.Config.ModerateLilyDamageRate)
            {
                // Raises the HP threshold by up to 10% between the moderate and aggressive rates.
                var damageRatio = (context.DamageRate - context.Config.ModerateLilyDamageRate) /
                    (context.Config.AggressiveLilyDamageRate - context.Config.ModerateLilyDamageRate);
                var damageAdjustedThreshold = context.Config.ConservativeLilyHpThreshold +
                    (damageRatio * 0.10f);

                if (context.HpPercent < damageAdjustedThreshold && context.BloodLilyCount < 3)
                    return true;
            }
        }

        return context.LilyStrategy switch
        {
            LilyGenerationStrategy.Aggressive => true,
            LilyGenerationStrategy.Balanced => context.BloodLilyCount < 3,
            LilyGenerationStrategy.Conservative => context.BloodLilyCount < 3 &&
                context.HpPercent < context.Config.ConservativeLilyHpThreshold,
            LilyGenerationStrategy.Disabled => false,
            _ => context.BloodLilyCount < 3
        };
    }

    private static bool ShouldPreferLilyHealForAoE(AoEHealSelectionContext context)
    {
        if (context.LilyCount == 0)
            return false;

        if (context.CombatDuration > 60f && context.BloodLilyCount >= 2 && context.LilyCount > 0)
            return true;

        if (context.BloodLilyCount >= 3 && context.LilyCount > 0)
            return true;

        if (context.Config.EnableAggressiveLilyFlush && context.BloodLilyCount >= 2)
            return true;

        // Party damage is spread over members, so the thresholds are doubled.
        if (context.Config.EnableDamageAwareLilySelection && context.PartyDamageRate > 0)
        {
            if (context.PartyDamageRate >= context.Config.AggressiveLilyDamageRate * 2)
                return true;

            if (context.PartyDamageRate >= context.Config.ModerateLilyDamageRate * 2 &&
                context.BloodLilyCount < 3)
                return true;
        }

        return context.LilyStrategy switch
        {
            LilyGenerationStrategy.Aggressive => true,
            LilyGenerationStrategy.Balanced => context.BloodLilyCount < 3,
            LilyGenerationStrategy.Conservative => context.BloodLilyCount < 3,
            LilyGenerationStrategy.Disabled => false,
            _ => context.BloodLilyCount < 3
        };
    }
}

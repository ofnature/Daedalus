using System;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.AsclepiusCore.Abilities;
using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.AsclepiusCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Sage;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AsclepiusCore.Modules.Healing;

/// <summary>
/// Eukrasian Diagnosis and Prognosis. Eukrasia is dispatched directly, since it fires during the GCD pass and the
/// scheduler's CanExecuteOgcd gate would block it.
/// </summary>
public sealed class ShieldHealingHandler : IHealingHandler
{
    public int Priority => 20;
    public string Name => "ShieldHealing";

    public void CollectCandidates(IAsclepiusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (isMoving) return;

        var config = context.Configuration.Sage;
        var player = context.Player;

        if (player.Level < SGEActions.Eukrasia.MinLevel) return;

        // No Eukrasia at full Addersting: the shield break would be wasted. Reads the raw stacks, since the gauge can
        // lag a frame.
        if (context.AdderstingService.CurrentStacks >= AdderstingTrackingService.MaxStacks)
        {
            context.Debug.EukrasiaState = "Yield (Addersting cap)";
            return;
        }

        var (avgHp, lowestHp, injuredCount) = AsclepiusPartyMetrics.GetAoEHealMetrics(context.PartyHelper, player);
        var minAoETargets = AoEHealTargetHelper.GetEffectiveMinTargets(
            context.Configuration.Healing, context.PartyHelper.GetPartySize(player));
        var (shouldActivateForAoE, shouldActivateForSt) = EvaluateShieldNeed(
            context, config, avgHp, lowestHp, injuredCount, minAoETargets);

        if (context.HasEukrasia)
        {
            // The DoT goes first while an enemy still needs Eukrasian Dosis.
            if (EnemyNeedsEukrasianDosis(context))
            {
                context.Debug.EukrasiaState = "Reserved for DoT";
                return;
            }

            // Spend an Eukrasia that is already up only when a shield is warranted, or the shield takes every Eukrasia
            // and the DoT never lands.
            if (!shouldActivateForAoE && !shouldActivateForSt)
            {
                context.Debug.EukrasiaState = "Idle (no shield needed)";
                return;
            }

            TryPushEukrasianHealSpell(context, scheduler, preferAoE: shouldActivateForAoE);
            return;
        }

        if (!shouldActivateForAoE && !shouldActivateForSt) return;

        // DamageModule presses Eukrasia for the DoT when uptime is missing.
        if (EnemyNeedsEukrasianDosis(context))
        {
            context.Debug.EukrasiaState = "Yield (DoT refresh)";
            return;
        }

        // Eukrasia takes the weave slot, so yield it to an Addersgall heal when someone is in the oGCD-emergency band.
        if (lowestHp <= context.Configuration.Healing.OgcdEmergencyThreshold
            && context.AddersgallStacks >= 1
            && (config.EnableDruochole || config.EnableTaurochole))
        {
            context.Debug.EukrasiaState = "Yield (emergency heal)";
            return;
        }

        // CanExecuteOgcd is false during the GCD pass, but the game accepts Eukrasia through ExecuteOgcd directly.
        if (context.ActionService.ExecuteOgcd(SGEActions.Eukrasia, player.GameObjectId))
        {
            context.Debug.PlannedAction = SGEActions.Eukrasia.Name;
            context.Debug.PlanningState = "Eukrasia";
            context.Debug.EukrasiaState = "Activating";
        }
    }

    /// <summary>
    /// Whether an AoE or single-target shield is warranted: in mitigation mode for an incoming raidwide or tankbuster
    /// (plus a low-HP backstop), otherwise on HP thresholds.
    /// </summary>
    private static (bool aoe, bool st) EvaluateShieldNeed(
        IAsclepiusContext context, SageConfig config, float avgHp, float lowestHp, int injuredCount, int minAoETargets)
    {
        if (config.EukrasianShieldsForMitigation)
        {
            // Only a timeline-confirmed mechanic drives a proactive shield: pattern prediction reads routine tank melee
            // as tankbusters. Without a timeline only the HP backstop applies.
            var raidwideImminent = TimelineHelper.IsRaidwideImminent(
                context.TimelineService, context.BossMechanicDetector, context.Configuration, out var raidwideSource)
                && raidwideSource == "Timeline";
            var tankBusterImminent = TimelineHelper.IsTankBusterImminent(
                context.TimelineService, context.BossMechanicDetector, context.Configuration, out var busterSource)
                && busterSource == "Timeline";

            var aoe = config.EnableEukrasianPrognosis &&
                      (raidwideImminent ||
                       (injuredCount >= minAoETargets && avgHp <= config.EukrasianShieldHpBackstop));
            var st = config.EnableEukrasianDiagnosis &&
                     (tankBusterImminent || lowestHp <= config.EukrasianShieldHpBackstop);
            return (aoe, st);
        }

        var aoeReactive = config.EnableEukrasianPrognosis &&
                          injuredCount >= minAoETargets &&
                          avgHp < config.AoEHealThreshold;
        var stReactive = config.EnableEukrasianDiagnosis &&
                         lowestHp < config.EukrasianDiagnosisThreshold;
        return (aoeReactive, stReactive);
    }

    /// <summary>True when the DoT is enabled and its uptime is not healthy.</summary>
    private static bool EnemyNeedsEukrasianDosis(IAsclepiusContext context)
    {
        if (!AsclepiusDotHelper.IsEnabled(context)) return false;

        var player = context.Player;
        if (player.Level < SGEActions.EukrasianDosis.MinLevel) return false;

        var dotAction = SGEActions.GetDotForLevel(player.Level, context.ActionService);
        return !AsclepiusDotHelper.HasHealthyDotUptime(context, dotAction.Range);
    }

    private void TryPushEukrasianHealSpell(IAsclepiusContext context, RotationScheduler scheduler, bool preferAoE)
    {
        var config = context.Configuration.Sage;
        var player = context.Player;

        var (avgHp, lowestHp, injuredCount) = AsclepiusPartyMetrics.GetAoEHealMetrics(context.PartyHelper, player);

        if (preferAoE && config.EnableEukrasianPrognosis)
        {
            var aoeAction = player.Level >= SGEActions.EukrasianPrognosisII.MinLevel
                ? SGEActions.EukrasianPrognosisII
                : SGEActions.EukrasianPrognosis;
            var aoeBehavior = player.Level >= SGEActions.EukrasianPrognosisII.MinLevel
                ? AsclepiusAbilities.EukrasianPrognosisII
                : AsclepiusAbilities.EukrasianPrognosis;

            if (!context.HealingCoordination.TryReserveAoEHeal(
                context.PartyCoordinationService, aoeAction.ActionId, aoeAction.HealPotency, 0))
            {
                context.Debug.EukrasianPrognosisState = "Skipped (remote AOE reserved)";
                return;
            }

            var capturedAvgHp = avgHp;
            var capturedInjuredCount = injuredCount;
            var capturedAction = aoeAction;

            scheduler.PushGcd(aoeBehavior, player.GameObjectId, priority: Priority,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = capturedAction.Name;
                    context.Debug.PlanningState = "E.Prognosis";
                    context.Debug.EukrasianPrognosisState = "Executing";

                    if (context.TrainingService?.IsTrainingEnabled == true)
                    {
                        context.TrainingService.RecordDecision(new ActionExplanation
                        {
                            Timestamp = DateTime.UtcNow,
                            ActionId = capturedAction.ActionId,
                            ActionName = capturedAction.Name,
                            Category = "Healing",
                            TargetName = "Party",
                            ShortReason = $"E.Prognosis - {capturedInjuredCount} need shields at {capturedAvgHp:P0}",
                            DetailedReason = $"Eukrasian Prognosis placed shields on party. {capturedInjuredCount} members injured at {capturedAvgHp:P0} average HP. Provides instant shield that protects against incoming damage. The Eukrasia → E.Prognosis combo is instant cast!",
                            Factors = new[]
                            {
                                $"Party avg HP: {capturedAvgHp:P0}",
                                $"Injured count: {capturedInjuredCount}",
                                "100 potency heal + 320 potency shield",
                                "Instant cast (via Eukrasia)",
                                "1000 MP cost",
                            },
                            Alternatives = new[]
                            {
                                "Kerachole (oGCD regen + mit)",
                                "Ixochole (oGCD instant heal)",
                                "Prognosis (GCD heal, no shield)",
                            },
                            Tip = "E.Prognosis is your GCD party shield! Apply BEFORE damage hits for maximum value. The shield absorbs damage, making it more efficient than healing after the fact.",
                            ConceptId = SgeConcepts.EukrasianPrognosisUsage,
                            Priority = ExplanationPriority.Normal,
                        });
                    }
                });
            return;
        }

        // E.Diagnosis only below 3 Addersting, since its shield break adds a stack.
        if (config.EnableEukrasianDiagnosis)
        {
            if (context.AdderstingService.CurrentStacks >= AdderstingTrackingService.MaxStacks)
            {
                context.Debug.EukrasianDiagnosisState = "Skipped (Addersting cap)";
                return;
            }

            var target = context.PartyHelper.FindLowestHpPartyMember(player);
            if (target == null) return;
            if (context.HealingCoordination.IsTargetReserved(target.EntityId, context.PartyCoordinationService))
            {
                context.Debug.EukrasianDiagnosisState = "Skipped (reserved)";
                return;
            }
            if (AsclepiusStatusHelper.HasEukrasianDiagnosisShield(target))
            {
                context.Debug.EukrasianDiagnosisState = "Already shielded";
                return;
            }

            var hpPercent = target.MaxHp > 0 ? (float)target.CurrentHp / target.MaxHp : 1f;
            var action = SGEActions.EukrasianDiagnosis;

            var capturedTarget = target;
            var capturedHpPercent = hpPercent;

            scheduler.PushGcd(AsclepiusAbilities.EukrasianDiagnosis, target.GameObjectId, priority: Priority,
                onDispatched: _ =>
                {
                    var healAmount = action.HealPotency * 10;
                    context.HealingCoordination.TryReserveTarget(
                        capturedTarget.EntityId, context.PartyCoordinationService, healAmount, action.ActionId, 0);

                    context.Debug.PlannedAction = action.Name;
                    context.Debug.PlanningState = "E.Diagnosis";
                    context.Debug.EukrasianDiagnosisState = "Executing";

                    if (context.TrainingService?.IsTrainingEnabled == true)
                    {
                        var targetName = capturedTarget.Name?.TextValue ?? "Unknown";

                        context.TrainingService.RecordDecision(new ActionExplanation
                        {
                            Timestamp = DateTime.UtcNow,
                            ActionId = action.ActionId,
                            ActionName = "Eukrasian Diagnosis",
                            Category = "Healing",
                            TargetName = targetName,
                            ShortReason = $"E.Diagnosis on {targetName} at {capturedHpPercent:P0}",
                            DetailedReason = $"Eukrasian Diagnosis placed on {targetName} at {capturedHpPercent:P0} HP. Provides 300 potency heal + 540 potency shield. The shield absorbs incoming damage, making this very efficient for tank healing before busters!",
                            Factors = new[]
                            {
                                $"Target HP: {capturedHpPercent:P0}",
                                "300 potency heal + 540 potency shield",
                                "Instant cast (via Eukrasia)",
                                "900 MP cost",
                            },
                            Alternatives = new[]
                            {
                                "Druochole (oGCD heal, Addersgall cost)",
                                "Taurochole (oGCD heal + mit for tanks)",
                                "Diagnosis (GCD heal, no shield)",
                            },
                            Tip = "E.Diagnosis is amazing for tanks before busters! The shield absorbs the hit, and any leftover becomes healing when it expires. Generates Addersting when the shield breaks!",
                            ConceptId = SgeConcepts.EukrasianDiagnosisUsage,
                            Priority = ExplanationPriority.Normal,
                        });
                    }
                });
        }
    }
}

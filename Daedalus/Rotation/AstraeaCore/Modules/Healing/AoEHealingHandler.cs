using Daedalus.Services.Action;
using System;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.AstraeaCore.Abilities;
using Daedalus.Rotation.AstraeaCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AstraeaCore.Modules.Healing;

public sealed class AoEHealingHandler : IHealingHandler
{
    public int Priority => 30;
    public string Name => "AoEHealing";

    private static readonly string[] _alternatives =
    {
        "Celestial Opposition (oGCD, free)",
        "Earthly Star detonation (if placed)",
        "Horoscope detonation (if active)",
    };

    public bool TryExecute(IAstraeaContext context, bool isMoving) => false;

    /// <summary>
    /// Group heal when the party average is down or enough members are low on their own; a tank near full can
    /// hold the average above the line while the rest are low.
    /// </summary>
    internal static bool ShouldGroupHeal(float avgHp, float threshold, int injured, int lowMembers, int minTargets)
        => (avgHp <= threshold && injured >= minTargets) || lowMembers >= minTargets;

    public void CollectCandidates(IAstraeaContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (isMoving) return;

        var config = context.Configuration.Astrologian;
        var player = context.Player;

        if (!config.EnableHelios && !config.EnableAspectedHelios) return;

        var (count, _) = context.PartyHelper.CountPartyMembersNeedingAoEHeal(player, 0);
        var (avgHp, _, _) = context.PartyHealthMetrics;

        var raidwideImminent = TimelineHelper.IsRaidwideImminent(
            context.TimelineService, context.BossMechanicDetector, context.Configuration, out _);

        var minTargets = AoEHealTargetHelper.GetEffectiveMinTargets(
            context.Configuration.Healing, context.PartyHelper.GetPartySize(player));

        // In an AoE emergency no gate, co-healer deferral or cross-healer reservation holds the group heal back.
        var emergency = AoEEmergencyHelper.IsAoEEmergency(
            context.PartyHelper, player, context.Configuration.Healing);

        var low = 0;
        foreach (var member in context.PartyHelper.GetAllPartyMembers(player))
        {
            if (member.IsDead) continue;
            if (System.Numerics.Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.Helios.RadiusSquared) continue;
            if (context.PartyHelper.GetHpPercent(member) <= config.AoEHealThreshold) low++;
        }

        var shouldUse = ShouldGroupHeal(avgHp, config.AoEHealThreshold, count, low, minTargets) || raidwideImminent || emergency;
        if (!shouldUse) return;

        // With a co-healer, a Co healer leaves non-critical GCD group heals to oGCDs and the Main healer.
        if (!emergency
            && CoHealerAwarenessHelper.ShouldDeferGcdHeals(
                context.Configuration.Healing.HealerRole,
                config.RestrictGcdHealsWithCoHealer,
                context.CoHealerDetectionService?.HasCoHealer == true)
            && avgHp > context.Configuration.Healing.GcdEmergencyThreshold
            && !raidwideImminent)
            return;

        ActionDefinition? action = null;
        AbilityBehavior? behavior = null;

        // While our own Helios regen is still ticking, cast plain Helios instead of the regen version.
        var regenUp = context.StatusHelper.HasAspectedHeliosRegen(player);

        if (config.EnableAspectedHelios && !regenUp && ActionAvailability.MeetsLevelAndLearned(player.Level, context.ActionService, ASTActions.HeliosConjunction))
        {
            action = ASTActions.HeliosConjunction;
            behavior = AstraeaAbilities.HeliosConjunction;
        }
        else if (config.EnableAspectedHelios && !regenUp && ActionAvailability.MeetsLevelAndLearned(player.Level, context.ActionService, ASTActions.AspectedHelios))
        {
            action = ASTActions.AspectedHelios;
            behavior = AstraeaAbilities.AspectedHelios;
        }
        else if (config.EnableHelios && ActionAvailability.MeetsLevelAndLearned(player.Level, context.ActionService, ASTActions.Helios))
        {
            action = ASTActions.Helios;
            behavior = AstraeaAbilities.Helios;
        }

        if (action == null || behavior == null) return;

        var castTimeMs = (int)(action.CastTime * 1000);
        if (!context.HealingCoordination.TryReserveAoEHeal(
            context.PartyCoordinationService, action.ActionId, action.HealPotency, castTimeMs, force: emergency))
        {
            context.Debug.AoEHealState = "Skipped (remote AOE reserved)";
            return;
        }

        var capturedAction = action;
        if (emergency)
            context.Debug.AoEHealState = "AoE EMERGENCY";

        // Emergency priority 8 sits above Essential Dignity (10) and every single-target heal.
        scheduler.PushGcd(behavior, player.GameObjectId, priority: emergency ? 8 : Priority,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = capturedAction.Name;
                context.Debug.AoEHealState = "Casting";

                if (context.TrainingService?.IsTrainingEnabled == true)
                {
                    var (avgHpDispatched, _, injured) = context.PartyHealthMetrics;
                    var hasRegen = capturedAction == ASTActions.AspectedHelios || capturedAction == ASTActions.HeliosConjunction;
                    var shortReason = $"{capturedAction.Name} - {injured} injured at {avgHpDispatched:P0}";
                    var factors = new[]
                    {
                        $"Party avg HP: {avgHpDispatched:P0}",
                        $"Injured count: {injured}",
                        $"Action: {capturedAction.Name}",
                        hasRegen ? "Includes 15s regen" : "Direct heal only",
                        "GCD heal - uses a GCD",
                    };

                    context.TrainingService.RecordDecision(new ActionExplanation
                    {
                        Timestamp = DateTime.UtcNow,
                        ActionId = capturedAction.ActionId,
                        ActionName = capturedAction.Name,
                        Category = "Healing",
                        TargetName = "Party",
                        ShortReason = shortReason,
                        DetailedReason = $"{capturedAction.Name} cast on {injured} injured party members at {avgHpDispatched:P0} average HP. {(hasRegen ? "Provides direct healing plus a 15s regen for sustained recovery." : "Direct healing with no regen.")} Remember: oGCD heals like Celestial Opposition are 'free' - use them first before GCD heals when possible!",
                        Factors = factors,
                        Alternatives = _alternatives,
                        Tip = hasRegen
                            ? "Aspected Helios/Helios Conjunction adds a regen - great value! But always check if oGCD heals can handle it first."
                            : "Basic Helios is pure healing. Consider using Aspected Helios for the regen if available.",
                        ConceptId = AstConcepts.AspectedHeliosUsage,
                        Priority = ExplanationPriority.Normal,
                    });

                    context.TrainingService?.RecordConceptApplication(AstConcepts.AspectedHeliosUsage, wasSuccessful: true, hasRegen ? "AoE heal with regen" : "AoE heal");
                }
            });
    }
}

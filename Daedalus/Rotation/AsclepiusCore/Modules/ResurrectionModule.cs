using System;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.AsclepiusCore.Abilities;
using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.Common.Modules;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AsclepiusCore.Modules;

/// <summary>Egeiro, with Swiftcast when it is up.</summary>
public sealed class ResurrectionModule : BaseResurrectionModule<IAsclepiusContext>, IAsclepiusModule
{
    protected override ActionDefinition RaiseAction => RoleActions.Egeiro;
    protected override ActionDefinition SwiftcastAction => RoleActions.Swiftcast;
    protected override int RaiseMpCost => 2400;

    protected override IBattleChara? FindDeadPartyMemberNeedingRaise(IAsclepiusContext context)
        => context.PartyHelper.FindDeadPartyMemberNeedingRaise(context.Player, context.Configuration.Resurrection.RaiseAllianceMembers);

    protected override bool HasSwiftcast(IAsclepiusContext context) => context.HasSwiftcast;

    protected override void SetRaiseState(IAsclepiusContext context, string state)
    {
        context.Debug.RaiseState = state;
        LogRaiseState(state);
    }
    protected override void SetRaiseTarget(IAsclepiusContext context, string target) => context.Debug.RaiseTarget = target;
    protected override void SetPlanningState(IAsclepiusContext context, string state) => context.Debug.PlanningState = state;
    protected override void SetPlannedAction(IAsclepiusContext context, string action) => context.Debug.PlannedAction = action;
    protected override IPartyCoordinationService? GetPartyCoordinationService(IAsclepiusContext context) => context.PartyCoordinationService;

    protected override bool ShouldWaitForPreRaiseBuff(IAsclepiusContext context) => false;

    protected override string GetRaiseSuccessNote(IAsclepiusContext context, bool hasSwiftcast)
    {
        return hasSwiftcast ? " (Swiftcast)" : "";
    }

    protected override void RecordRaiseTraining(IAsclepiusContext context, string targetName, bool hasSwiftcast, bool isHardcast)
    {
        if (context.TrainingService?.IsTrainingEnabled != true)
            return;

        var mpPercent = (float)context.Player.CurrentMp / context.Player.MaxMp;

        string shortReason = hasSwiftcast
            ? $"Swiftcast Egeiro on {targetName}"
            : $"Hardcast Egeiro on {targetName}";

        var factors = new[]
        {
            hasSwiftcast ? "Swiftcast active - instant cast" : "No Swiftcast - hardcasting (8s)",
            $"MP: {mpPercent:P0} (2400 MP cost)",
            $"Target: {targetName} (dead party member)",
            "Dead party members = 0 contribution",
            "Raising has highest priority after emergency heals",
        };

        var alternatives = new[]
        {
            hasSwiftcast ? "Nothing - Swiftcast raise is optimal" : "Wait for Swiftcast (60s CD)",
            "Let co-healer raise",
            "DPS first if party is stable",
        };

        string tip = hasSwiftcast
            ? "Always use Swiftcast for raises when available. It lets you continue healing/DPSing immediately."
            : "Hardcast raises are expensive (2400 MP, 8s cast). Unlike WHM, SGE doesn't have Thin Air to reduce cost. Save Swiftcast for raises when possible!";

        var detailedReason = $"Raised {targetName} using " +
            (hasSwiftcast ? "Swiftcast (instant)" : "hardcast (8 second cast)") +
            $" at {mpPercent:P0} MP. Dead party members contribute nothing to the fight, so resurrection is always high priority. " +
            (hasSwiftcast
                ? "Instant raise is ideal because it doesn't interrupt your rotation."
                : "Hardcast is used when Swiftcast is on cooldown and the situation is stable enough to cast.");

        context.TrainingService.RecordDecision(new ActionExplanation
        {
            Timestamp = DateTime.UtcNow,
            ActionId = RoleActions.Egeiro.ActionId,
            ActionName = "Egeiro",
            Category = "Resurrection",
            TargetName = targetName,
            ShortReason = shortReason,
            DetailedReason = detailedReason,
            Factors = factors,
            Alternatives = alternatives,
            Tip = tip,
            ConceptId = SgeConcepts.RaiseDecision,
            Priority = ExplanationPriority.High,
        });
    }

    public override bool TryExecute(IAsclepiusContext context, bool isMoving) => false;

    public void CollectCandidates(IAsclepiusContext context, RotationScheduler scheduler, bool isMoving)
    {
        TryPushSwiftcast(context, scheduler);
        TryPushRaise(context, scheduler, isMoving);
    }

    private void TryPushSwiftcast(IAsclepiusContext context, RotationScheduler scheduler)
    {
        var config = context.Configuration;
        var player = context.Player;

        if (!config.Resurrection.EnableRaise) return;
        if (player.Level < SwiftcastAction.MinLevel) return;
        if (HasSwiftcast(context)) return;

        var deadMember = FindDeadPartyMemberNeedingRaise(context);
        if (deadMember is null) return;

        if (player.CurrentMp < RaiseMpCost) return;
        if (!context.ActionService.IsActionReady(SwiftcastAction.ActionId)) return;

        scheduler.PushOgcd(AsclepiusAbilities.Swiftcast, player.GameObjectId, priority: 1);
    }

    private void TryPushRaise(IAsclepiusContext context, RotationScheduler scheduler, bool isMoving)
    {
        var config = context.Configuration;
        var player = context.Player;

        if (!config.Resurrection.EnableRaise) { SetRaiseState(context, "Disabled"); return; }
        if (player.Level < RaiseAction.MinLevel) { SetRaiseState(context, $"Level {player.Level} < {RaiseAction.MinLevel}"); return; }

        var mpPercent = (float)player.CurrentMp / player.MaxMp;
        if (mpPercent < config.Resurrection.RaiseMpThreshold) { SetRaiseState(context, $"MP {mpPercent:P0} < {config.Resurrection.RaiseMpThreshold:P0}"); return; }
        if (player.CurrentMp < RaiseMpCost) { SetRaiseState(context, $"MP {player.CurrentMp} < {RaiseMpCost}"); return; }

        var target = FindDeadPartyMemberNeedingRaise(context);
        if (target is null)
        {
            // "No target" hides an out-of-range corpse, and nothing moves a healer to one.
            SetRaiseState(context, DescribeMissingRaiseTarget(
                context.PartyHelper.DistanceToNearestDeadPartyMember(player), RaiseAction.Range,
                context.PartyHelper.AnyDeadAllyResurrectionBlocked(player)));
            SetRaiseTarget(context, "None");
            return;
        }

        var targetName = target.Name?.TextValue ?? "Unknown";
        SetRaiseTarget(context, targetName);

        var partyCoord = GetPartyCoordinationService(context);
        if (partyCoord?.IsRaiseTargetReservedByOther((uint)target.GameObjectId) == true)
        {
            SetRaiseState(context, "Reserved by other");
            return;
        }

        var hasSwiftcast = HasSwiftcast(context);

        if (hasSwiftcast)
        {
            var reservedTargetId = (uint)target.GameObjectId;
            scheduler.PushGcd(AsclepiusAbilities.Egeiro, target.GameObjectId, priority: 1,
                onDispatched: _ =>
                {
                    // Reserve at dispatch: a candidate that keeps failing to dispatch would re-reserve every frame and
                    // lock the other boxes out of the corpse.
                    partyCoord?.ReserveRaiseTarget(reservedTargetId, RaiseAction.ActionId, 0, usingSwiftcast: true);
                    var note = GetRaiseSuccessNote(context, hasSwiftcast: true);
                    SetRaiseState(context, "Swiftcast Raise");
                    SetPlanningState(context, "Raise");
                    SetPlannedAction(context, $"{RaiseAction.Name}{note}");
                    RecordRaiseTraining(context, targetName, hasSwiftcast: true, isHardcast: false);
                });
            return;
        }

        if (config.Resurrection.AllowHardcastRaise)
        {
            var swiftcastCooldown = context.ActionService.GetCooldownRemaining(SwiftcastAction.ActionId);
            // Out of combat Swiftcast is never cast (oGCD dispatch is combat-gated), so do not wait for it.
            var canWaitForSwiftcast = context.InCombat
                && swiftcastCooldown <= RaiseModePolicy.SwiftcastWaitThresholdSeconds(config.Resurrection.RaiseMode);
            // The cast hold pauses BMR's dodging for 8 s, so no hardcast on unsafe ground or at low HP. Without BMR
            // the position counts as safe.
            if (!canWaitForSwiftcast && context.InCombat)
            {
                var casterHpPct = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;
                if (casterHpPct < 0.40f)
                {
                    SetRaiseState(context, $"Too hurt to hardcast ({casterHpPct:P0})");
                    return;
                }

                if (Daedalus.Rotation.Base.RotationServices.BossModSafety is { IsAvailable: true } bmrSafety
                    && bmrSafety.QueryPositionSafety(player.Position, 9f)
                        is Daedalus.Services.Positional.Navigation.PositionSafety.Unsafe
                        or Daedalus.Services.Positional.Navigation.PositionSafety.Imminent)
                {
                    SetRaiseState(context, "Hardcast unsafe here — ground danger inside the cast window");
                    return;
                }
            }

            if (!canWaitForSwiftcast && isMoving)
            {
                // BMR AI's micro-follow can keep isMoving true all fight: hold movement and retry once stationary.
                Daedalus.Services.Positional.RaiseCastHold.Request(10f);
                SetRaiseState(context, "Stopping to hardcast raise");
                return;
            }
            if (!canWaitForSwiftcast)
            {
                const int hardcastMs = 8000;
                var reservedHardcastId = (uint)target.GameObjectId;
                scheduler.PushGcd(AsclepiusAbilities.Egeiro, target.GameObjectId, priority: 1,
                    onDispatched: _ =>
                    {
                        partyCoord?.ReserveRaiseTarget(reservedHardcastId, RaiseAction.ActionId, hardcastMs, usingSwiftcast: false);
                        Daedalus.Services.Positional.RaiseCastHold.Request(9f); // cover the 8s cast
                        var note = GetRaiseSuccessNote(context, hasSwiftcast: false);
                        SetRaiseState(context, "Hardcast Raise");
                        SetPlanningState(context, "Raise");
                        SetPlannedAction(context, $"{RaiseAction.Name} (Hardcast){note}");
                        RecordRaiseTraining(context, targetName, hasSwiftcast: false, isHardcast: true);
                    });
            }
            else
            {
                SetRaiseState(context, config.Resurrection.RaiseMode == Daedalus.Config.RaiseExecutionMode.HealFirst
                    ? $"Heal-first — Swiftcast raises only ({swiftcastCooldown:F1}s)"
                    : $"Waiting for Swiftcast ({swiftcastCooldown:F1}s)");
            }
        }
        else if (!hasSwiftcast && !config.Resurrection.AllowHardcastRaise)
        {
            SetRaiseState(context, "No Swiftcast (hardcast disabled)");
        }
        else if (isMoving)
        {
            SetRaiseState(context, "Moving (can't hardcast)");
        }
    }
}

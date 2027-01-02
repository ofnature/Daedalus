using System;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Runs the coordinated tank-swap handshake for the tank EnmityModules: builds <see cref="TankSwapInputs"/>,
/// asks <see cref="TankSwapSequencer"/>, and executes its decision. Returns true while a deliberate swap is in
/// flight, so the caller skips its reactive Provoke branches.
/// </summary>
public static class TankSwapDriver
{
    /// <summary>Deliberate swaps out-rank the reactive lost-aggro Provoke (priority 1).</summary>
    private const int SwapPriority = 2;

    public static bool TryDriveSwap(
        ITankRotationContext context,
        RotationScheduler scheduler,
        TankSwapSequencer sequencer,
        IBattleChara target,
        IBattleChara? coTank,
        AbilityBehavior provoke,
        AbilityBehavior shirk)
    {
        var partyCoord = context.PartyCoordinationService;
        var config = context.Configuration.Tank;

        if (partyCoord == null || !config.EnableTankSwap || target == null)
        {
            sequencer.Reset();
            return false;
        }

        var player = context.Player;
        var targetEntityId = (uint)target.GameObjectId;
        var pending = partyCoord.GetPendingTankSwapRequest(targetEntityId);

        var inputs = new TankSwapInputs
        {
            SwapEnabled = true,
            TargetEntityId = targetEntityId,
            LocalHoldsAggro = context.EnmityService.IsMainTankOn(target, player.EntityId),
            CoTankHoldsAggro = context.EnmityService.HasCoTankAggro(target, player.EntityId),
            HasRemoteTank = partyCoord.HasRemoteTank,
            IsDesignatedOffTank = partyCoord.LocalTankSwapRole == TankSwapRole.DesignatedOffTank,
            ManualTriggerActive = partyCoord.IsManualSwapArmed(),
            AutoTriggerActive = config.AutoTankSwap && HasStackTrigger(coTank, config.TankSwapStackCount),
            PendingTakeRequestFromCoTank = pending is { IntendToTakeAggro: true },
            HasConfirmation = partyCoord.HasSwapConfirmation(targetEntityId),
            WasRecentGiver = partyCoord.WasRecentSwapGiver(targetEntityId),
            SwapInProgress = partyCoord.IsTankSwapInProgress(targetEntityId),
            ProvokeReady = player.Level >= provoke.Action.MinLevel
                           && context.ActionService.IsActionReady(provoke.Action.ActionId),
            ShirkReady = player.Level >= shirk.Action.MinLevel
                         && context.ActionService.IsActionReady(shirk.Action.ActionId),
        };

        var now = DateTime.UtcNow;
        var decision = sequencer.Evaluate(inputs, now);

        switch (decision)
        {
            case TankSwapDecision.PreMitigateAndRequest:
                if (config.PreSwapMitigation)
                    context.TankCooldownService.RequestSwapMitigation();
                partyCoord.RequestTankSwap(targetEntityId, wantToTakeAggro: true, priority: SwapPriority);
                sequencer.NotifyRequested(targetEntityId, now);
                return true;

            case TankSwapDecision.Confirm:
                partyCoord.ConfirmTankSwap(targetEntityId);
                sequencer.NotifyConfirmed(targetEntityId, now);
                return true;

            case TankSwapDecision.Provoke:
                scheduler.PushOgcd(provoke, target.GameObjectId, SwapPriority, onDispatched: _ =>
                {
                    partyCoord.RecordSwapCompleted(targetEntityId, tookAggro: true);
                    partyCoord.ClearTankSwapReservation(targetEntityId);
                    sequencer.NotifyProvoked();
                });
                return true;

            case TankSwapDecision.Shirk:
                if (coTank == null)
                    return true; // stays in AwaitingFlip until the phase expires
                scheduler.PushOgcd(shirk, coTank.GameObjectId, SwapPriority, onDispatched: _ =>
                {
                    partyCoord.RecordSwapCompleted(targetEntityId, tookAggro: false);
                    partyCoord.ClearTankSwapReservation(targetEntityId);
                    sequencer.NotifyShirked();
                });
                return true;

            default:
                // Mid-sequence, keep suppressing the caller's reactive Provoke.
                return sequencer.IsActive;
        }
    }

    /// <summary>
    /// True when the co-tank carries a <see cref="TankSwapDebuffWatch"/> debuff stacked to the threshold.
    /// </summary>
    private static bool HasStackTrigger(IBattleChara? coTank, int threshold)
    {
        if (coTank?.StatusList == null)
            return false;

        foreach (var status in coTank.StatusList)
        {
            // Param is the stack count for stackable statuses.
            if (status != null
                && status.Param >= threshold
                && TankSwapDebuffWatch.IsWatched(status.StatusId))
            {
                return true;
            }
        }

        return false;
    }
}

using System;
using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.Common.RoleActionHelpers;

/// <summary>
/// Push helpers for role actions that fire on a threshold when off cooldown. They do not write debug
/// state; callers do that in <c>onDispatched</c>. Thresholds are fractions, 0.0 to 1.0.
/// </summary>
public static class RoleActionPushers
{
    public static void TryPushLucidDreaming(
        IRotationContext ctx,
        RotationScheduler scheduler,
        AbilityBehavior behavior,
        float mpThresholdPct,
        int priority,
        Action<IRotationContext>? onDispatched = null)
    {
        var player = ctx.Player;
        if (player.Level < RoleActions.LucidDreaming.MinLevel) return;
        if (ctx.ActionService.PlayerHasStatus(RoleActions.LucidDreaming.AppliedStatusId.GetValueOrDefault())) return;
        if (!ctx.ActionService.IsActionReady(RoleActions.LucidDreaming.ActionId)) return;

        var mpPct = player.MaxMp > 0 ? (float)player.CurrentMp / player.MaxMp : 1f;
        if (mpPct >= mpThresholdPct) return;

        scheduler.PushOgcd(behavior, player.GameObjectId, priority, onDispatched);
    }

    public static void TryPushSecondWind(
        IRotationContext ctx,
        RotationScheduler scheduler,
        AbilityBehavior behavior,
        float hpThresholdPct,
        int priority,
        Action<IRotationContext>? onDispatched = null)
    {
        var player = ctx.Player;
        if (player.Level < RoleActions.SecondWind.MinLevel) return;
        if (!ctx.ActionService.IsActionReady(RoleActions.SecondWind.ActionId)) return;

        var hpPct = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;
        if (hpPct >= hpThresholdPct) return;

        scheduler.PushOgcd(behavior, player.GameObjectId, priority, onDispatched);
    }

    public static void TryPushBloodbath(
        IRotationContext ctx,
        RotationScheduler scheduler,
        AbilityBehavior behavior,
        float hpThresholdPct,
        int priority,
        Action<IRotationContext>? onDispatched = null)
    {
        var player = ctx.Player;
        if (player.Level < RoleActions.Bloodbath.MinLevel) return;
        if (ctx.ActionService.PlayerHasStatus(RoleActions.Bloodbath.AppliedStatusId.GetValueOrDefault())) return;
        if (!ctx.ActionService.IsActionReady(RoleActions.Bloodbath.ActionId)) return;

        var hpPct = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;
        if (hpPct >= hpThresholdPct) return;

        scheduler.PushOgcd(behavior, player.GameObjectId, priority, onDispatched);
    }

    /// <summary>
    /// Skips when another instance used Rampart in the last 20s, and broadcasts its 90s recast on dispatch.
    /// The caller owns the HP threshold and tank-specific skips.
    /// </summary>
    public static void TryPushRampart(
        ITankRotationContext ctx,
        RotationScheduler scheduler,
        AbilityBehavior behavior,
        int priority,
        Action<IRotationContext>? onDispatched = null)
    {
        var player = ctx.Player;
        if (player.Level < RoleActions.Rampart.MinLevel) return;
        if (ctx.ActionService.PlayerHasStatus(RoleActions.Rampart.AppliedStatusId.GetValueOrDefault())) return;
        if (!ctx.ActionService.IsActionReady(RoleActions.Rampart.ActionId)) return;

        var partyCoord = ctx.PartyCoordinationService;
        if (ctx.Configuration.Tank.EnableDefensiveCoordination &&
            partyCoord?.WasActionUsedByOther(RoleActions.Rampart.ActionId, withinSeconds: 20f) == true) return;

        scheduler.PushOgcd(behavior, player.GameObjectId, priority,
            onDispatched: ctx2 =>
            {
                partyCoord?.OnCooldownUsed(RoleActions.Rampart.ActionId, 90_000);
                onDispatched?.Invoke(ctx2);
            });
    }
}

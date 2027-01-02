using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Tanks throw their ranged GCD, ahead of everything else, at a mob hitting a non-tank toon on the LAN
/// roster. Runs every GCD, moving or not, mid-combo. Mobs inside melee reach are left to the tank's AoE.
/// </summary>
public sealed class LooseEnemyPickup
{
    /// <summary>Reach of all four tank ranged GCDs.</summary>
    internal const float Range = 20f;

    /// <summary>Ahead of every other GCD a tank module pushes (their lowest is 2).</summary>
    internal const int Priority = 0;

    /// <summary>
    /// Wait before throwing at the same mob again, so one that cannot be turned (fixate) does not eat every GCD.
    /// </summary>
    internal static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    private readonly Dictionary<ulong, DateTime> _thrownAt = new();

    internal Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    /// <summary>
    /// Queues <paramref name="rangedGcd"/> at the nearest loose mob and returns it, or null. Call it before
    /// the module's other ranged pushes: the scheduler keeps the first candidate per action.
    /// </summary>
    public IBattleNpc? TryPush(
        ITankRotationContext context,
        RotationScheduler scheduler,
        AbilityBehavior rangedGcd,
        bool hasCoTank,
        Action? onThrown = null)
    {
        var tank = context.Configuration.Tank;
        if (!tank.PickUpLooseEnemies)
            return null;
        // "Ignore Adds With Co-Tank" hands loose mobs to the other tank.
        if (tank.IgnoreAddsWithCoTank && hasCoTank)
            return null;

        var player = context.Player;
        if (player.Level < rangedGcd.Action.MinLevel)
            return null;
        if (!context.ActionService.IsActionReady(rangedGcd.Action.ActionId))
            return null;

        var now = Clock();
        var loose = context.TargetingService.FindLooseEnemyOnAlly(
            Range, player, id => _thrownAt.TryGetValue(id, out var at) && now - at < RetryAfter);
        if (loose == null)
            return null;

        scheduler.PushGcd(rangedGcd, loose.GameObjectId, Priority,
            onDispatched: _ =>
            {
                var thrown = Clock();
                foreach (var (id, at) in _thrownAt)
                {
                    if (thrown - at >= RetryAfter)
                        _thrownAt.Remove(id);
                }
                _thrownAt[loose.GameObjectId] = thrown;

                Daedalus.Rotation.Base.RotationServices.DebugLog?.Log(
                    Daedalus.Services.Debug.DebugLogCategory.Targeting,
                    Daedalus.Services.Debug.DebugLogSeverity.Info,
                    Describe(
                        rangedGcd.Action.Name,
                        loose.Name?.TextValue,
                        loose.GameObjectId,
                        context.ObjectTable?.SearchById(loose.TargetObjectId)?.Name?.TextValue));
                onThrown?.Invoke();
            });
        return loose;
    }

    internal static string Describe(string action, string? mob, ulong mobId, string? victim)
        => $"Loose mob pickup: {action} at {mob ?? "?"} [{mobId:X}], which was on {victim ?? "an ally"}";
}

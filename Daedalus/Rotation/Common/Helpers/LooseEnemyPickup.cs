using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Loose-mob pickup for tanks: a mob that is hitting one of the fleet's toons (on the LAN roster, not a
/// tank) gets the tank's ranged GCD (Shield Lob / Tomahawk / Unmend / Lightning Shot) ahead of
/// everything else. Nobody else is picked up for, so it stays out of ordinary duty runs.
/// <para>
/// Field 2026-12-07, Eureka Pyros: a second mob came onto the healers standing behind the tank. The
/// tank was stationary, in melee on its own target, and did nothing about it — the only ranged tag
/// there was fired while moving, inside an instanced duty, between combos. The astrologian died four
/// seconds after the mob's first hit. So this runs on every GCD, moving or not, with or without a hard
/// target, and it does not wait for a combo to end.
/// </para>
/// <para>
/// Mobs inside melee reach are left alone: the tank's own area attacks gather those, and a single-target
/// throw there would replace a hit on the whole pack.
/// </para>
/// </summary>
public sealed class LooseEnemyPickup
{
    /// <summary>Reach of all four tank ranged GCDs.</summary>
    internal const float Range = 20f;

    /// <summary>Ahead of every other GCD a tank module pushes (their lowest is 2).</summary>
    internal const int Priority = 0;

    /// <summary>
    /// How long the same mob waits for a second throw. One hit in tank stance normally turns it; a mob
    /// that cannot be turned (a fixate, a cast aimed at a random player) must not eat every GCD.
    /// </summary>
    internal static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    private readonly Dictionary<ulong, DateTime> _thrownAt = new();

    /// <summary>The time source; replaced in tests.</summary>
    internal Func<DateTime> Clock { get; set; } = () => DateTime.UtcNow;

    /// <summary>
    /// Queues <paramref name="rangedGcd"/> at the nearest loose mob, if there is one. Call it before the
    /// module's other ranged pushes: the scheduler keeps the first candidate per action.
    /// </summary>
    /// <param name="onThrown">Runs when the throw is dispatched, for the module's own debug state.</param>
    /// <returns>The mob the throw was queued at, or null.</returns>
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

    /// <summary>The debug-log line for one pickup; what to search a toon's log for.</summary>
    internal static string Describe(string action, string? mob, ulong mobId, string? victim)
        => $"Loose mob pickup: {action} at {mob ?? "?"} [{mobId:X}], which was on {victim ?? "an ally"}";
}

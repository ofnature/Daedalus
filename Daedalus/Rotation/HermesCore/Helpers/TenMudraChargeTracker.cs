using System;
using Daedalus.Data;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.HermesCore.Helpers;

/// <summary>Live Ten mudra charge state from ActionManager.</summary>
internal readonly struct TenMudraChargeSnapshot
{
    public uint AdjustedActionId { get; init; }
    public uint CurrentCharges { get; init; }
    public ushort MaxCharges { get; init; }
    /// <summary>Seconds until the next charge is back, 0 when full.</summary>
    public float NextChargeRemaining { get; init; }
    /// <summary>Per-charge recast in seconds while a recharge is running.</summary>
    public float ChargeRecastTotal { get; init; }
    /// <summary>RSR CanUse(usedUp: true): a charge is available or comes back before the GCD ends.</summary>
    public bool IsPressable { get; init; }
    public float SecondsUntilPressable { get; init; }
}

internal static class TenMudraChargeTracker
{
    /// <summary>Per-charge recharge in seconds at max level; a fallback for the debug label only.</summary>
    public const float KnownChargeRecastSeconds = 20f;

    public static TenMudraChargeSnapshot GetSnapshot(IActionService actionService, byte playerLevel)
    {
        var tenAdj = actionService.GetAdjustedActionId(NINActions.Ten.ActionId);
        var charges = actionService.GetCurrentCharges(tenAdj);
        var maxCharges = actionService.GetMaxCharges(tenAdj, playerLevel);
        var cdRem = actionService.GetCooldownRemaining(tenAdj);
        var gcdRem = actionService.GcdRemaining;
        var elapsed = actionService.GetRecastTimeElapsed(tenAdj);

        var isPressable = charges > 0 || cdRem <= gcdRem;
        var secondsUntilPressable = charges > 0
            ? 0f
            : Math.Max(0f, cdRem - gcdRem);

        var recastTotal = cdRem > 0f ? elapsed + cdRem : 0f;
        if (recastTotal <= 0f && cdRem > 0f)
            recastTotal = KnownChargeRecastSeconds;

        return new TenMudraChargeSnapshot
        {
            AdjustedActionId = tenAdj,
            CurrentCharges = charges,
            MaxCharges = maxCharges,
            NextChargeRemaining = cdRem,
            ChargeRecastTotal = recastTotal,
            IsPressable = isPressable,
            SecondsUntilPressable = secondsUntilPressable,
        };
    }

    public static string FormatWaitSummary(in TenMudraChargeSnapshot snapshot)
    {
        if (snapshot.IsPressable)
            return $"Ten ready ({snapshot.CurrentCharges}/{snapshot.MaxCharges})";

        if (snapshot.SecondsUntilPressable > 0.05f)
        {
            return snapshot.NextChargeRemaining > snapshot.SecondsUntilPressable + 0.05f
                ? $"Ten in {snapshot.SecondsUntilPressable:F1}s ({snapshot.CurrentCharges}/{snapshot.MaxCharges}, next +{snapshot.NextChargeRemaining:F1}s)"
                : $"Ten in {snapshot.SecondsUntilPressable:F1}s ({snapshot.CurrentCharges}/{snapshot.MaxCharges})";
        }

        return $"Ten on CD {snapshot.NextChargeRemaining:F1}s ({snapshot.CurrentCharges}/{snapshot.MaxCharges})";
    }
}

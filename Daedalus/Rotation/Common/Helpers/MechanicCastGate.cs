using System;
using System.Numerics;
using Daedalus.Timeline;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>
/// Holds cast-time GCDs while moving, on an unsafe spot, or when a raidwide or tank buster lands before
/// the cast ends. Pass the effective cast time: 0 when a buff made the cast instant.
/// </summary>
public static class MechanicCastGate
{
    /// <summary>
    /// Whether the spot is safe for the given seconds, from the selected mechanics engine (BossMod or
    /// Minerva, set by Plugin through BossHandlingRouter). Null, or an engine that throws, reads as safe.
    /// </summary>
    public static Func<Vector3, float, bool>? CastSpotSafety { get; set; }

    /// <summary>
    /// The engine's verdict on the spot alone, for callers without a rotation context. Fails open.
    /// </summary>
    public static bool IsSpotSafeFor(Vector3 position, float seconds)
        => IsSpotSafeForWith(position, seconds, CastSpotSafety);

    /// <inheritdoc cref="IsSpotSafeFor"/>
    internal static bool IsSpotSafeForWith(Vector3 position, float seconds, Func<Vector3, float, bool>? safety)
    {
        if (safety is not { } safe)
            return true;

        try
        {
            return safe(position, seconds);
        }
        catch
        {
            return true;
        }
    }

    /// <summary>Slack after the cast: the animation lock outlasts the cast bar.</summary>
    private const float SafetyMarginSeconds = 0.5f;

    /// <summary>A standard GCD, for the debug string when the caller gave no cast time.</summary>
    private const float NominalCastSeconds = 2.5f;

    public static bool ShouldBlock(IRotationContext context, float castTime)
        => ShouldBlockWith(context, castTime, CastSpotSafety);

    /// <summary>Takes the engine as a parameter so tests need not set the process-wide static.</summary>
    internal static bool ShouldBlockWith(IRotationContext context, float castTime, Func<Vector3, float, bool>? safety)
    {
        if (castTime <= 0f) return false;

        // A hard cast cannot finish while moving, and the game then rejects every action (status 582).
        // Scheduler-based casters reach only this gate, so it lives here.
        if (context.IsMoving) return true;

        var cfg = context.Configuration.Timeline;
        if (!cfg.EnableMechanicAwareCasting) return false;

        // Not gated on EnableTimelinePredictions, which governs only our own timeline data.
        if (IsSpotUnsafe(context, castTime + SafetyMarginSeconds, safety)) return true;

        if (!cfg.EnableTimelinePredictions) return false;

        var timeline = context.TimelineService;
        if (timeline == null || !timeline.IsActive) return false;
        if (timeline.Confidence < cfg.TimelineConfidenceThreshold) return false;

        var deadline = castTime + 0.5f;

        var raidwide = timeline.NextRaidwide;
        if (raidwide.HasValue && raidwide.Value.SecondsUntil > 0f && raidwide.Value.SecondsUntil <= deadline)
            return true;

        var tankbuster = timeline.NextTankBuster;
        if (tankbuster.HasValue && tankbuster.Value.SecondsUntil > 0f && tankbuster.Value.SecondsUntil <= deadline)
            return true;

        return false;
    }

    /// <summary>Debug text saying why the gate would block.</summary>
    public static string FormatBlockedState(IRotationContext context, float castTime = 0f)
        => FormatBlockedStateWith(context, castTime, CastSpotSafety);

    /// <inheritdoc cref="FormatBlockedState"/>
    internal static string FormatBlockedStateWith(IRotationContext context, float castTime, Func<Vector3, float, bool>? safety)
    {
        if (context.IsMoving) return "Held cast (moving — instants only)";

        var window = (castTime > 0f ? castTime : NominalCastSeconds) + SafetyMarginSeconds;
        if (context.Configuration.Timeline.EnableMechanicAwareCasting && IsSpotUnsafe(context, window, safety))
            return "Held cast (this spot is not safe for the cast)";

        var timeline = context.TimelineService;
        if (timeline == null) return "Held cast (mechanic)";

        var rw = timeline.NextRaidwide;
        var tb = timeline.NextTankBuster;

        bool rwCloser = rw.HasValue && (!tb.HasValue || rw.Value.SecondsUntil <= tb.Value.SecondsUntil);
        if (rwCloser && rw.HasValue)
            return $"Held cast (raidwide in {rw.Value.SecondsUntil:F1}s)";
        if (tb.HasValue)
            return $"Held cast (tank buster in {tb.Value.SecondsUntil:F1}s)";
        return "Held cast (mechanic)";
    }

    /// <summary>Fails open: no engine, no player, or an engine that throws reads as safe.</summary>
    private static bool IsSpotUnsafe(IRotationContext context, float window, Func<Vector3, float, bool>? safety)
    {
        if (safety is not { } safe)
            return false;

        try
        {
            var player = context.Player;
            return player != null && !safe(player.Position, window);
        }
        catch
        {
            return false;
        }
    }
}

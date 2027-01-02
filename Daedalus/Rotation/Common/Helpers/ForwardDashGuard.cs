using System;
using System.Numerics;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>Safety check for fixed-distance forward dashes such as Smudge.</summary>
// Safe only when a vNav travel leg is running (BMR steps and strafing never run vnav paths), movement
// matches facing (auto-face points at the boss while strafing), the navmesh has floor at the midpoint
// and landing within a small height change, and BMR marks neither point unsafe. Fails closed without vnav.
// The velocity sample is static state for the single local player.
public static class ForwardDashGuard
{
    public const float SmudgeDashYalms = 15f;

    public const float MaxFloorHeightDeltaYalms = 2.0f;

    // cos of about 32 degrees.
    public const float MinFacingAlignmentDot = 0.85f;

    public const float MaxSampleAgeSeconds = 0.5f;

    internal static Func<DateTime> UtcNow = () => DateTime.UtcNow;

    private static Vector3 _lastSamplePos;
    private static DateTime _lastSampleUtc = DateTime.MinValue;

    internal static void ResetForTest()
    {
        _lastSamplePos = default;
        _lastSampleUtc = DateTime.MinValue;
        UtcNow = () => DateTime.UtcNow;
    }

    public static bool IsForwardDashSafe(
        Vector3 playerPosition,
        float facingRadians,
        float dashYalms,
        IVNavService? vNav,
        IBossModSafetyService? bossModSafety)
    {
        // Sample first so the frame-to-frame cadence survives the early returns.
        var moveDir = SampleMoveDirection(playerPosition);
        if (moveDir is not { } dir)
            return false;

        if (vNav is null || !vNav.IsAvailable || !vNav.IsNavReady)
            return false;

        if (!vNav.IsPathRunning)
            return false;

        var forward = new Vector3(MathF.Sin(facingRadians), 0f, MathF.Cos(facingRadians));
        if (Vector3.Dot(dir, forward) < MinFacingAlignmentDot)
            return false;

        // A gap at the midpoint is as fatal as one at the landing.
        Span<float> fractions = stackalloc float[] { 0.5f, 1f };
        foreach (var fraction in fractions)
        {
            var point = playerPosition + forward * (dashYalms * fraction);

            if (!vNav.TryGetFloorPoint(point, out var floor))
                return false;

            if (MathF.Abs(floor.Y - playerPosition.Y) > MaxFloorHeightDeltaYalms)
                return false;

            if (bossModSafety != null
                && bossModSafety.QueryPositionSafety(floor) is PositionSafety.Unsafe or PositionSafety.Imminent)
                return false;
        }

        return true;
    }

    /// <summary>Horizontal unit direction between the last two calls; null on a first or stale sample, or when not moving.</summary>
    private static Vector3? SampleMoveDirection(Vector3 playerPosition)
    {
        var now = UtcNow();
        var prevPos = _lastSamplePos;
        var prevUtc = _lastSampleUtc;
        _lastSamplePos = playerPosition;
        _lastSampleUtc = now;

        var ageSeconds = (now - prevUtc).TotalSeconds;
        if (ageSeconds <= 0 || ageSeconds > MaxSampleAgeSeconds)
            return null;

        var delta = playerPosition - prevPos;
        delta.Y = 0f;
        var distSq = delta.LengthSquared();
        if (distSq < 1e-6f)
            return null;

        return delta / MathF.Sqrt(distSq);
    }
}

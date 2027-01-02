using System;
using Daedalus.Config.DPS;

namespace Daedalus.Rotation.ProteusCore.Helpers;

/// <summary>
/// Manual mimicry request from the BLU Mimicry window to the rotation. Static because rotations read a
/// copy of the Configuration. Requests expire after 10s and clear once the buff is active.
/// </summary>
public static class BluMimicryCommand
{
    private static BluRole? _requested;
    private static DateTime _requestedAtUtc;

    private const double TimeoutSeconds = 10;

    public static void Request(BluRole role)
    {
        _requested = role;
        _requestedAtUtc = DateTime.UtcNow;
    }

    public static BluRole? GetPending()
    {
        if (_requested == null)
            return null;
        if ((DateTime.UtcNow - _requestedAtUtc).TotalSeconds > TimeoutSeconds)
        {
            _requested = null;
            return null;
        }
        return _requested;
    }

    public static void Clear() => _requested = null;

    // Holds auto-mimicry off briefly after a manual removal so it does not re-buff at once.

    private static DateTime _suppressAutoUntilUtc = DateTime.MinValue;

    public static void SuppressAuto(double seconds)
        => _suppressAutoUntilUtc = DateTime.UtcNow.AddSeconds(seconds);

    public static bool AutoSuppressed => DateTime.UtcNow < _suppressAutoUntilUtc;

    public static void ClearSuppression() => _suppressAutoUntilUtc = DateTime.MinValue;
}

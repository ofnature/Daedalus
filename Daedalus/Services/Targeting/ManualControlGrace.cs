using System;

namespace Daedalus.Services.Targeting;

/// <summary>Treats a hard-target change nobody registered as a manual click and holds movement pulses for a short grace.
/// Static on purpose: transient flags the rotations read must not live on a config copy.</summary>
public static class ManualControlGrace
{
    /// <summary>How long movement pulses stay suppressed after a manual target change.</summary>
    public const double GraceSeconds = 4.0;

    /// <summary>Own-write attribution window: a target change matching a write this recent is ours.</summary>
    private const double OwnWriteAttributionSeconds = 1.0;

    private static ulong _lastSeenTargetId;
    private static ulong _lastOwnWriteId;
    private static DateTime _lastOwnWriteUtc = DateTime.MinValue;
    private static DateTime _graceUntilUtc = DateTime.MinValue;

    /// <summary>True while movement pulses should hold because the user recently clicked a target.</summary>
    public static bool IsActive => UtcNow() < _graceUntilUtc;

    /// <summary>Seconds of grace left; 0 when inactive.</summary>
    public static double RemainingSeconds => Math.Max(0d, (_graceUntilUtc - UtcNow()).TotalSeconds);

    internal static Func<DateTime> UtcNow { get; set; } = () => DateTime.UtcNow;

    /// <summary>Call from every Daedalus path that writes TargetManager.Target.</summary>
    public static void RecordOwnWrite(ulong targetId)
    {
        _lastOwnWriteId = targetId;
        _lastOwnWriteUtc = UtcNow();
    }

    /// <summary>Per-frame hard target id (0 = none). Clearing the target never arms the grace.</summary>
    public static void NoteFrame(ulong currentTargetId)
    {
        if (currentTargetId == _lastSeenTargetId)
            return;

        var now = UtcNow();
        var isOwnWrite = currentTargetId != 0
            && currentTargetId == _lastOwnWriteId
            && (now - _lastOwnWriteUtc).TotalSeconds <= OwnWriteAttributionSeconds;

        if (currentTargetId != 0 && !isOwnWrite)
            _graceUntilUtc = now.AddSeconds(GraceSeconds);

        _lastSeenTargetId = currentTargetId;
    }

    internal static void Reset()
    {
        _lastSeenTargetId = 0;
        _lastOwnWriteId = 0;
        _lastOwnWriteUtc = DateTime.MinValue;
        _graceUntilUtc = DateTime.MinValue;
        UtcNow = () => DateTime.UtcNow;
    }
}

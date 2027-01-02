using System;

namespace Daedalus.Services.Combat;

/// <summary>
/// Holds the rotation after a raise so the dodge goes first. Transcendent (status 418) makes the character immune
/// for 10 seconds until it acts, and movement does not end it. The hold is armed at the death gate, so the first
/// frame back is held before the status list shows the buff, and ends once the character stands clear after a
/// minimum floor, when the buff ends, or at the cap.
/// </summary>
public sealed class ReviveGraceTracker
{
    /// <summary>An older death is not the one the buff belongs to; the hold is then timed from the first buff frame.</summary>
    private const double DeathIsRecentSeconds = 1.0;

    /// <summary>
    /// With no movement or safety engine both inputs read "nothing wrong", so the hold falls back to its floor.
    /// </summary>
    /// <param name="spotSafe">The ground underfoot stays safe for the lookahead.</param>
    public static bool IsClearOfDanger(bool isMoving, bool externalSteering, bool spotSafe)
        => !isMoving && !externalSteering && spotSafe;

    private readonly Func<DateTime> _utcNow;
    private DateTime? _holdStartedUtc;
    private DateTime _holdUntilUtc = DateTime.MinValue;
    private bool _buffSeen;

    public ReviveGraceTracker(Func<DateTime>? utcNow = null)
        => _utcNow = utcNow ?? (() => DateTime.UtcNow);

    public bool IsActive => _utcNow() < _holdUntilUtc;

    /// <summary>0 when inactive.</summary>
    public double RemainingSeconds => Math.Max(0d, (_holdUntilUtc - _utcNow()).TotalSeconds);

    /// <summary>What ended the last hold, for the log.</summary>
    public string EndedBy { get; private set; } = TheCap;

    private const string TheCap = "the cap";

    /// <summary>Call every frame the character is down; keeps the floor armed from the last of them.</summary>
    public void NoteDead(double minHoldSeconds, double maxHoldSeconds)
    {
        if (maxHoldSeconds <= 0)
        {
            End(TheCap);
            return;
        }

        var now = _utcNow();
        _holdStartedUtc = now;
        _buffSeen = false;
        _holdUntilUtc = now.AddSeconds(Math.Min(minHoldSeconds, maxHoldSeconds));
        EndedBy = TheCap;
    }

    /// <summary>Call every frame while the character is up.</summary>
    /// <param name="postReviveInvulnerable">Transcendent is up.</param>
    /// <param name="clearOfDanger">Pass true when no engine is available to ask.</param>
    /// <param name="minHoldSeconds">The floor, so the dodge engine can start steering; capped at the max.</param>
    /// <param name="maxHoldSeconds">0 or less disables the hold.</param>
    /// <param name="secondsUntilRaidwide">A raidwide landing inside the window is waited out, so the immunity takes it.</param>
    public void NoteFrame(
        bool postReviveInvulnerable,
        bool clearOfDanger,
        double minHoldSeconds,
        double maxHoldSeconds,
        double secondsUntilRaidwide = double.MaxValue)
    {
        if (maxHoldSeconds <= 0)
        {
            End(TheCap);
            return;
        }

        var now = _utcNow();
        if (!postReviveInvulnerable)
        {
            // Expired or consumed by an action: release now, so a manual action hands control straight back.
            if (_buffSeen)
                End("the immunity ending");

            // Never seen: the floor armed at the death gate runs out by itself.
            else if (_holdStartedUtc != null && now >= _holdUntilUtc)
                End("no immunity to keep");
            return;
        }

        if (!_buffSeen && _holdStartedUtc is { } died && (now - died).TotalSeconds > DeathIsRecentSeconds)
            _holdStartedUtc = null;
        _buffSeen = true;
        var startedUtc = _holdStartedUtc ??= now;

        // The start is kept, so danger returning while the buff is up holds again. A raidwide due after
        // the cap is not waited for.
        var elapsed = (now - startedUtc).TotalSeconds;
        var raidwideInside = elapsed + secondsUntilRaidwide <= maxHoldSeconds;
        if (clearOfDanger && !raidwideInside && elapsed >= Math.Min(minHoldSeconds, maxHoldSeconds))
        {
            _holdUntilUtc = DateTime.MinValue;
            EndedBy = "standing clear";
            return;
        }

        _holdUntilUtc = startedUtc.AddSeconds(maxHoldSeconds);
        EndedBy = TheCap;
    }

    public void Reset() => End(TheCap);

    private void End(string by)
    {
        _holdStartedUtc = null;
        _holdUntilUtc = DateTime.MinValue;
        _buffSeen = false;
        EndedBy = by;
    }
}

/// <summary>
/// The process-wide instance the rotation reads; a transient flag must not live on a config copy. Tests use their
/// own <see cref="ReviveGraceTracker"/>: arming this one would hold the rotation in parallel test classes.
/// </summary>
public static class ReviveGrace
{
    private static readonly ReviveGraceTracker Shared = new();

    public static bool IsActive => Shared.IsActive;

    /// <inheritdoc cref="ReviveGraceTracker.RemainingSeconds"/>
    public static double RemainingSeconds => Shared.RemainingSeconds;

    /// <inheritdoc cref="ReviveGraceTracker.EndedBy"/>
    public static string EndedBy => Shared.EndedBy;

    /// <inheritdoc cref="ReviveGraceTracker.NoteDead"/>
    public static void NoteDead(double minHoldSeconds, double maxHoldSeconds)
        => Shared.NoteDead(minHoldSeconds, maxHoldSeconds);

    /// <inheritdoc cref="ReviveGraceTracker.NoteFrame"/>
    public static void NoteFrame(
        bool postReviveInvulnerable,
        bool clearOfDanger,
        double minHoldSeconds,
        double maxHoldSeconds,
        double secondsUntilRaidwide = double.MaxValue)
        => Shared.NoteFrame(postReviveInvulnerable, clearOfDanger, minHoldSeconds, maxHoldSeconds, secondsUntilRaidwide);
}

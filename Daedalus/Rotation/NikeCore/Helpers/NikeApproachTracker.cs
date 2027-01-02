using System;

namespace Daedalus.Rotation.NikeCore.Helpers;

/// <summary>
/// Tracks how fast the gap to the target is closing, from the distance itself (a movement flag has no
/// direction), and how long Enpi has been held back for the approach.
/// </summary>
public sealed class NikeApproachTracker
{
    /// <summary>Minimum spacing between samples; closer than this, position jitter dominates.</summary>
    public const double SampleSeconds = 0.15;

    /// <summary>Yalms per second; slower than this is not approaching.</summary>
    public const float MinClosingSpeed = 1.0f;

    private readonly Func<DateTime> _utcNow;
    private ulong _targetId;
    private float _lastDistance;
    private DateTime _lastSampleUtc = DateTime.MinValue;
    private DateTime? _holdStartedUtc;

    public NikeApproachTracker(Func<DateTime>? utcNow = null)
        => _utcNow = utcNow ?? (() => DateTime.UtcNow);

    /// <summary>Yalms per second the gap is shrinking; negative when it grows.</summary>
    public float ClosingSpeed { get; private set; }

    public bool DistanceIncreasing => ClosingSpeed <= -MinClosingSpeed;

    public float SecondsHeld => _holdStartedUtc is { } t ? (float)(_utcNow() - t).TotalSeconds : 0f;

    /// <summary>Call once per frame with the distance to the current target.</summary>
    public void Sample(ulong targetId, float distance)
    {
        var now = _utcNow();

        if (targetId != _targetId)
        {
            _targetId = targetId;
            _lastDistance = distance;
            _lastSampleUtc = now;
            ClosingSpeed = 0f;
            _holdStartedUtc = null;
            return;
        }

        var dt = (now - _lastSampleUtc).TotalSeconds;
        if (dt < SampleSeconds)
            return;

        ClosingSpeed = (float)((_lastDistance - distance) / dt);
        _lastDistance = distance;
        _lastSampleUtc = now;
    }

    public void NoteHolding(bool holding)
    {
        if (!holding)
            _holdStartedUtc = null;
        else
            _holdStartedUtc ??= _utcNow();
    }
}

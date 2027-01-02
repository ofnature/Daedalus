using System;
using System.Collections.Generic;

namespace Daedalus.Rotation.PrometheusCore.Helpers;

/// <summary>
/// Rolling time-to-kill for the engaged pack from total-HP samples, for the Automaton Queen hold: trash packs die
/// fast from high HP, which an HP-percent threshold misses. A new pull raises total HP, so no estimate is given.
/// </summary>
public sealed class PackTtkEstimator
{
    private const float WindowSeconds = 6f;
    private const float MinSpanSeconds = 2f;

    private readonly Queue<(DateTime Time, long TotalHp)> _samples = new();

    public void Sample(long totalHp, DateTime now)
    {
        _samples.Enqueue((now, totalHp));
        while (_samples.Count > 0 && (now - _samples.Peek().Time).TotalSeconds > WindowSeconds)
            _samples.Dequeue();
    }

    /// <summary>Seconds until the pack dies, or null with too few samples or pack HP flat or rising.</summary>
    public float? EstimateTtkSeconds()
    {
        if (_samples.Count < 2)
            return null;

        var oldest = _samples.Peek();
        (DateTime Time, long TotalHp) newest = default;
        foreach (var s in _samples)
            newest = s;

        var span = (float)(newest.Time - oldest.Time).TotalSeconds;
        if (span < MinSpanSeconds)
            return null;

        var killRate = (oldest.TotalHp - newest.TotalHp) / span; // HP per second
        if (killRate <= 0)
            return null;

        return newest.TotalHp / killRate;
    }

    public void Reset() => _samples.Clear();
}

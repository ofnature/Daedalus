using System;

namespace Daedalus.Config;

public sealed class TimelineConfig
{
    public bool EnableTimelinePredictions { get; set; } = true;

    /// <summary>Confidence decays with time since the last sync point.</summary>
    private float _timelineConfidenceThreshold = 0.8f;
    public float TimelineConfidenceThreshold
    {
        get => _timelineConfidenceThreshold;
        set => _timelineConfidenceThreshold = Math.Clamp(value, 0.5f, 1f);
    }

    /// <summary>Skips cast-time damage GCDs when a raidwide or tank buster is predicted before the cast ends.</summary>
    public bool EnableMechanicAwareCasting { get; set; } = true;
}

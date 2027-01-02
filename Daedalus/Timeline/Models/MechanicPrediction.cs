namespace Daedalus.Timeline.Models;

public readonly struct MechanicPrediction
{
    /// <summary>Negative while a mechanic with a duration is in progress.</summary>
    public float SecondsUntil { get; init; }

    public TimelineEntryType Type { get; init; }

    public string Name { get; init; }

    /// <summary>0 to 1.</summary>
    public float Confidence { get; init; }

    /// <summary>Seconds; 0 for instant mechanics.</summary>
    public float Duration { get; init; }

    public MechanicPrediction(float secondsUntil, TimelineEntryType type, string name, float confidence, float duration = 0f)
    {
        SecondsUntil = secondsUntil;
        Type = type;
        Name = name;
        Confidence = confidence;
        Duration = duration;
    }

    public bool IsHighConfidence => Confidence >= 0.8f;

    public bool IsImminent => SecondsUntil <= 3f;

    public bool IsSoon => SecondsUntil <= 8f;

    public bool ShouldHoldCooldowns => IsSoon && IsHighConfidence;

    public override string ToString()
        => $"{Name} ({Type}) in {SecondsUntil:F1}s [{Confidence:P0}]";
}

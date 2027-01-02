namespace Daedalus.Timeline.Models;

public readonly struct TimelineEntry
{
    /// <summary>Seconds from fight start.</summary>
    public float Timestamp { get; init; }

    public string Name { get; init; }

    public TimelineEntryType EntryType { get; init; }

    public TimelineSync? Sync { get; init; }

    /// <summary>Seconds; 0 for instant mechanics.</summary>
    public float Duration { get; init; }

    /// <summary>Timestamp to jump to; -1 when there is no jump.</summary>
    public float JumpTarget { get; init; }

    public string? Label { get; init; }

    /// <summary>Hidden entries still take part in sync and jumps.</summary>
    public bool IsHidden { get; init; }

    public TimelineEntry(
        float timestamp,
        string name,
        TimelineEntryType entryType = TimelineEntryType.Ability,
        TimelineSync? sync = null,
        float duration = 0f,
        float jumpTarget = -1f,
        string? label = null,
        bool isHidden = false)
    {
        Timestamp = timestamp;
        Name = name;
        EntryType = entryType;
        Sync = sync;
        Duration = duration;
        JumpTarget = jumpTarget;
        Label = label;
        IsHidden = isHidden;
    }

    public bool IsPhaseMarker => !string.IsNullOrEmpty(Label);

    public bool HasJump => JumpTarget >= 0f;

    public bool IsDamageMechanic => EntryType is TimelineEntryType.Raidwide or TimelineEntryType.TankBuster;

    public override string ToString()
        => $"[{Timestamp:F1}s] {Name} ({EntryType})";
}

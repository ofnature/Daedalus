namespace Daedalus.Timeline.Models;

public readonly struct TimelineSync
{
    public SyncType Type { get; init; }

    /// <summary>For Ability and StartsUsing syncs; 0 otherwise.</summary>
    public uint ActionId { get; init; }

    /// <summary>Null or empty matches any source.</summary>
    public string? SourceName { get; init; }

    /// <summary>Seconds before the entry timestamp in which the sync is accepted.</summary>
    public float WindowBefore { get; init; }

    /// <summary>Seconds after the entry timestamp in which the sync is accepted.</summary>
    public float WindowAfter { get; init; }

    public TimelineSync(SyncType type, uint actionId = 0, string? sourceName = null,
        float windowBefore = 2.5f, float windowAfter = 2.5f)
    {
        Type = type;
        ActionId = actionId;
        SourceName = sourceName;
        WindowBefore = windowBefore;
        WindowAfter = windowAfter;
    }

    public static TimelineSync Ability(uint actionId, string? source = null, float windowBefore = 2.5f, float windowAfter = 2.5f)
        => new(SyncType.Ability, actionId, source, windowBefore, windowAfter);

    public static TimelineSync StartsUsing(uint actionId, string? source = null, float windowBefore = 2.5f, float windowAfter = 2.5f)
        => new(SyncType.StartsUsing, actionId, source, windowBefore, windowAfter);

    public static TimelineSync InCombat()
        => new(SyncType.InCombat);
}

public enum SyncType : byte
{
    /// <summary>Action effect resolves (ACT log line 21).</summary>
    Ability = 0,

    /// <summary>Cast bar starts (ACT log line 14).</summary>
    StartsUsing = 1,

    InCombat = 2,
}

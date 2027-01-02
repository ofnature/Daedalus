using System;
using System.Collections.Generic;

namespace Daedalus.Timeline.Models;

public sealed class FightTimeline
{
    /// <summary>Territory id.</summary>
    public uint ZoneId { get; }

    public string ContentId { get; }

    public string Name { get; }

    /// <summary>Sorted by timestamp.</summary>
    public TimelineEntry[] Entries { get; }

    public IReadOnlyDictionary<string, int> LabelIndex { get; }

    /// <summary>Action id to the indices of entries that sync on it.</summary>
    public IReadOnlyDictionary<uint, List<int>> SyncIndex { get; }

    /// <summary>Sorts entries in place by timestamp.</summary>
    public FightTimeline(uint zoneId, string contentId, string name, TimelineEntry[] entries)
    {
        ZoneId = zoneId;
        ContentId = contentId;
        Name = name;

        Array.Sort(entries, (a, b) => a.Timestamp.CompareTo(b.Timestamp));
        Entries = entries;

        var labelIndex = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < entries.Length; i++)
        {
            if (!string.IsNullOrEmpty(entries[i].Label))
            {
                labelIndex[entries[i].Label!] = i;
            }
        }
        LabelIndex = labelIndex;

        var syncIndex = new Dictionary<uint, List<int>>();
        for (var i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (entry.Sync is { } sync && sync.ActionId > 0)
            {
                if (!syncIndex.TryGetValue(sync.ActionId, out var list))
                {
                    list = new List<int>(4);
                    syncIndex[sync.ActionId] = list;
                }
                list.Add(i);
            }
        }
        SyncIndex = syncIndex;
    }

    /// <summary>-1 when the label is not found.</summary>
    public int FindLabelIndex(string label)
        => LabelIndex.TryGetValue(label, out var index) ? index : -1;

    /// <summary>Binary search; returns Entries.Length when every entry is earlier.</summary>
    public int FindFirstEntryAtOrAfter(float timestamp)
    {
        var left = 0;
        var right = Entries.Length;

        while (left < right)
        {
            var mid = left + (right - left) / 2;
            if (Entries[mid].Timestamp < timestamp)
                left = mid + 1;
            else
                right = mid;
        }

        return left;
    }

    /// <summary>Entries in [startTime, endTime).</summary>
    public IEnumerable<TimelineEntry> GetEntriesInWindow(float startTime, float endTime)
    {
        var startIndex = FindFirstEntryAtOrAfter(startTime);
        for (var i = startIndex; i < Entries.Length; i++)
        {
            if (Entries[i].Timestamp >= endTime)
                yield break;
            yield return Entries[i];
        }
    }
}

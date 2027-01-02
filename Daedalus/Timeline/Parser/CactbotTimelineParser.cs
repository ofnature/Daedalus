using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Daedalus.Timeline.Models;

namespace Daedalus.Timeline.Parser;

public sealed partial class CactbotTimelineParser : ITimelineParser
{
    // Entry line: 15.0 "Ability Name" modifiers
    [GeneratedRegex(@"^(\d+(?:\.\d+)?)\s+""([^""]+)""(.*)$", RegexOptions.Compiled)]
    private static partial Regex EntryPattern();

    [GeneratedRegex(@"sync\s+/([^/]+)/", RegexOptions.Compiled)]
    private static partial Regex SyncPattern();

    [GeneratedRegex(@"id:\s*""([0-9A-Fa-f]+)""", RegexOptions.Compiled)]
    private static partial Regex SyncIdPattern();

    [GeneratedRegex(@"StartsUsing\s*\{\s*id:\s*""([0-9A-Fa-f]+)""", RegexOptions.Compiled)]
    private static partial Regex StartsUsingPattern();

    [GeneratedRegex(@"window\s+(\d+(?:\.\d+)?)\s*,\s*(\d+(?:\.\d+)?)", RegexOptions.Compiled)]
    private static partial Regex WindowPattern();

    [GeneratedRegex(@"duration\s+(\d+(?:\.\d+)?)", RegexOptions.Compiled)]
    private static partial Regex DurationPattern();

    [GeneratedRegex(@"jump\s+(?:(\d+(?:\.\d+)?)|""([^""]+)"")", RegexOptions.Compiled)]
    private static partial Regex JumpPattern();

    [GeneratedRegex(@"label\s+""([^""]+)""", RegexOptions.Compiled)]
    private static partial Regex LabelPattern();

    [GeneratedRegex(@"^hideall\s+""([^""]+)""", RegexOptions.Compiled)]
    private static partial Regex HideallPattern();

    private static readonly HashSet<string> TankBusterKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "tankbuster", "tank buster", "buster", "cleave", "tank damage",
        "auto-attack", "double attack", "tank swap"
    };

    private static readonly HashSet<string> StackKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "stack", "share"
    };

    private static readonly HashSet<string> SpreadKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "spread", "out"
    };

    private static readonly HashSet<string> RaidwideKeywords = new(StringComparer.OrdinalIgnoreCase)
    {
        "raidwide", "aoe", "party damage", "raid damage",
        "explosion", "blast", "impact", "shockwave"
    };

    public FightTimeline? Parse(string content, uint zoneId, string contentId, string name)
    {
        if (string.IsNullOrWhiteSpace(content))
            return null;

        var entries = new List<TimelineEntry>();
        var hiddenPatterns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var labelToTimestamp = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        var pendingLabelJumps = new List<(int EntryIndex, string LabelName)>();

        var lines = content.Split('\n', StringSplitOptions.TrimEntries);

        foreach (var line in lines)
        {
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            var hideMatch = HideallPattern().Match(line);
            if (hideMatch.Success)
            {
                hiddenPatterns.Add(hideMatch.Groups[1].Value);
                continue;
            }
        }

        foreach (var line in lines)
        {
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
                continue;

            if (HideallPattern().IsMatch(line))
                continue;

            var entry = ParseLine(line, hiddenPatterns, labelToTimestamp, pendingLabelJumps, entries.Count);
            if (entry.HasValue)
            {
                entries.Add(entry.Value);

                if (!string.IsNullOrEmpty(entry.Value.Label))
                {
                    labelToTimestamp[entry.Value.Label] = entry.Value.Timestamp;
                }
            }
        }

        if (entries.Count == 0)
            return null;

        foreach (var (entryIndex, labelName) in pendingLabelJumps)
        {
            if (labelToTimestamp.TryGetValue(labelName, out var resolvedTime))
            {
                var existing = entries[entryIndex];
                entries[entryIndex] = new TimelineEntry(
                    existing.Timestamp,
                    existing.Name,
                    existing.EntryType,
                    existing.Sync,
                    existing.Duration,
                    resolvedTime,
                    existing.Label,
                    existing.IsHidden);
            }
            // An unresolved label keeps JumpTarget -1, which means no jump.
        }

        return new FightTimeline(zoneId, contentId, name, entries.ToArray());
    }

    private TimelineEntry? ParseLine(
        string line,
        HashSet<string> hiddenPatterns,
        Dictionary<string, float> labelToTimestamp,
        List<(int EntryIndex, string LabelName)> pendingLabelJumps,
        int currentEntryIndex)
    {
        var match = EntryPattern().Match(line);
        if (!match.Success)
            return null;

        if (!float.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var timestamp))
            return null;

        var abilityName = match.Groups[2].Value;
        var modifiers = match.Groups[3].Value;

        var isHidden = hiddenPatterns.Contains(abilityName);

        TimelineSync? sync = null;
        var syncMatch = SyncPattern().Match(modifiers);
        if (syncMatch.Success)
        {
            var syncContent = syncMatch.Groups[1].Value;

            var startsUsingMatch = StartsUsingPattern().Match(syncContent);
            if (startsUsingMatch.Success)
            {
                if (uint.TryParse(startsUsingMatch.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var actionId))
                {
                    sync = TimelineSync.StartsUsing(actionId);
                }
            }
            else
            {
                var idMatch = SyncIdPattern().Match(syncContent);
                if (idMatch.Success)
                {
                    if (uint.TryParse(idMatch.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var actionId))
                    {
                        sync = TimelineSync.Ability(actionId);
                    }
                }
            }
        }

        var windowMatch = WindowPattern().Match(modifiers);
        if (windowMatch.Success && sync.HasValue)
        {
            if (float.TryParse(windowMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var before) &&
                float.TryParse(windowMatch.Groups[2].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var after))
            {
                var currentSync = sync.Value;
                sync = new TimelineSync(currentSync.Type, currentSync.ActionId, currentSync.SourceName, before, after);
            }
        }

        var duration = 0f;
        var durationMatch = DurationPattern().Match(modifiers);
        if (durationMatch.Success)
        {
            float.TryParse(durationMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out duration);
        }

        var jumpTarget = -1f;
        var jumpMatch = JumpPattern().Match(modifiers);
        if (jumpMatch.Success)
        {
            if (!string.IsNullOrEmpty(jumpMatch.Groups[1].Value))
            {
                float.TryParse(jumpMatch.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out jumpTarget);
            }
            else if (!string.IsNullOrEmpty(jumpMatch.Groups[2].Value))
            {
                var labelName = jumpMatch.Groups[2].Value;
                if (labelToTimestamp.TryGetValue(labelName, out var labelTime))
                {
                    jumpTarget = labelTime;
                }
                else
                {
                    // Forward reference, resolved after the parse; currentEntryIndex is the index this entry will get.
                    pendingLabelJumps.Add((currentEntryIndex, labelName));
                }
            }
        }

        string? label = null;
        var labelMatch = LabelPattern().Match(modifiers);
        if (labelMatch.Success)
        {
            label = labelMatch.Groups[1].Value;
        }
        // Label-only line, e.g. 50.0 label "phase2".
        if (abilityName.Equals("label", StringComparison.OrdinalIgnoreCase) && labelMatch.Success)
        {
            label = labelMatch.Groups[1].Value;
            abilityName = label;
        }

        var entryType = ClassifyEntryType(abilityName, modifiers);

        return new TimelineEntry(
            timestamp,
            abilityName,
            entryType,
            sync,
            duration,
            jumpTarget,
            label,
            isHidden);
    }

    private static TimelineEntryType ClassifyEntryType(string abilityName, string modifiers)
    {
        var combined = abilityName + " " + modifiers;

        // TankBuster first: buster names can contain raidwide words.
        foreach (var k in TankBusterKeywords)
            if (combined.Contains(k, StringComparison.OrdinalIgnoreCase))
                return TimelineEntryType.TankBuster;

        foreach (var k in StackKeywords)
            if (combined.Contains(k, StringComparison.OrdinalIgnoreCase))
                return TimelineEntryType.Stack;

        foreach (var k in SpreadKeywords)
            if (combined.Contains(k, StringComparison.OrdinalIgnoreCase))
                return TimelineEntryType.Spread;

        foreach (var k in RaidwideKeywords)
            if (combined.Contains(k, StringComparison.OrdinalIgnoreCase))
                return TimelineEntryType.Raidwide;

        if (combined.Contains("enrage", StringComparison.OrdinalIgnoreCase))
            return TimelineEntryType.Enrage;

        if (combined.Contains("adds", StringComparison.OrdinalIgnoreCase))
            return TimelineEntryType.Adds;

        if (combined.Contains("phase", StringComparison.OrdinalIgnoreCase) ||
            combined.Contains("--sync--", StringComparison.OrdinalIgnoreCase))
            return TimelineEntryType.Phase;

        return TimelineEntryType.Ability;
    }
}

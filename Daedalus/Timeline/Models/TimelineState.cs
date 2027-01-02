using System;

namespace Daedalus.Timeline.Models;

public sealed class TimelineState
{
    public FightTimeline Timeline { get; }

    /// <summary>Seconds; combat duration minus drift.</summary>
    public float CurrentTime { get; private set; }

    /// <summary>-1 before the first phase label.</summary>
    public int CurrentPhaseIndex { get; private set; } = -1;

    public string CurrentPhase { get; private set; } = string.Empty;

    /// <summary>-1 before the first sync.</summary>
    public int LastSyncedIndex { get; private set; } = -1;

    /// <summary>UTC.</summary>
    public DateTime LastSyncTime { get; private set; } = DateTime.MinValue;

    /// <summary>Combat time minus timeline time, in seconds.</summary>
    public float DriftSeconds { get; private set; }

    public bool HasSynced => LastSyncedIndex >= 0;

    /// <summary>0 to 1; decays to 0 over 120 seconds without a sync.</summary>
    public float Confidence { get; private set; }

    public TimelineState(FightTimeline timeline)
    {
        Timeline = timeline;
    }

    /// <summary>Does not sync; call TrySync separately.</summary>
    public void UpdateTime(float combatDurationSeconds)
    {
        CurrentTime = combatDurationSeconds - DriftSeconds;

        if (LastSyncTime != DateTime.MinValue)
        {
            var secondsSinceSync = (float)(DateTime.UtcNow - LastSyncTime).TotalSeconds;
            Confidence = Math.Clamp(1f - secondsSinceSync / 120f, 0f, 1f);
        }
        else
        {
            Confidence = 0.3f;
        }
    }

    /// <summary>combatTime is the raw combat duration in seconds.</summary>
    public bool TrySync(uint actionId, float combatTime)
    {
        if (!Timeline.SyncIndex.TryGetValue(actionId, out var indices))
            return false;

        foreach (var index in indices)
        {
            if (index <= LastSyncedIndex)
                continue;

            var entry = Timeline.Entries[index];
            if (entry.Sync is not { } sync)
                continue;

            var expectedTime = entry.Timestamp;
            var windowStart = expectedTime - sync.WindowBefore;
            var windowEnd = expectedTime + sync.WindowAfter;

            if (combatTime >= windowStart && combatTime <= windowEnd)
            {
                DriftSeconds = combatTime - expectedTime;
                CurrentTime = expectedTime;
                LastSyncedIndex = index;
                LastSyncTime = DateTime.UtcNow;
                Confidence = 1f;

                if (!string.IsNullOrEmpty(entry.Label))
                {
                    CurrentPhaseIndex = index;
                    CurrentPhase = entry.Label;
                }

                if (entry.HasJump)
                {
                    JumpToTime(entry.JumpTarget, combatTime);
                }

                return true;
            }
        }

        return false;
    }

    /// <summary>A null currentCombatTime clears the drift.</summary>
    public void JumpToTime(float targetTime, float? currentCombatTime = null)
    {
        CurrentTime = targetTime;
        DriftSeconds = currentCombatTime.HasValue ? currentCombatTime.Value - targetTime : 0f;

        for (var i = Timeline.Entries.Length - 1; i >= 0; i--)
        {
            var entry = Timeline.Entries[i];
            if (entry.Timestamp <= targetTime && !string.IsNullOrEmpty(entry.Label))
            {
                CurrentPhaseIndex = i;
                CurrentPhase = entry.Label;
                break;
            }
        }
    }

    public bool JumpToLabel(string label)
    {
        var index = Timeline.FindLabelIndex(label);
        if (index < 0)
            return false;

        JumpToTime(Timeline.Entries[index].Timestamp);
        CurrentPhaseIndex = index;
        CurrentPhase = label;
        return true;
    }

    public void Reset()
    {
        CurrentTime = 0f;
        CurrentPhaseIndex = -1;
        CurrentPhase = string.Empty;
        LastSyncedIndex = -1;
        LastSyncTime = DateTime.MinValue;
        DriftSeconds = 0f;
        Confidence = 0.3f;
    }

    /// <summary>Syncs with full confidence, for simulation.</summary>
    public void ForceSync(float time)
    {
        CurrentTime = time;
        DriftSeconds = 0f;
        LastSyncTime = DateTime.UtcNow;
        Confidence = 1f;

        for (var i = Timeline.Entries.Length - 1; i >= 0; i--)
        {
            var entry = Timeline.Entries[i];
            if (entry.Timestamp <= time && !string.IsNullOrEmpty(entry.Label))
            {
                CurrentPhaseIndex = i;
                CurrentPhase = entry.Label;
                break;
            }
        }
    }
}

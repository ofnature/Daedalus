using System;
using System.Collections.Generic;

namespace Daedalus.Config;

public sealed class AnalyticsConfig
{
    /// <summary>Off: no metrics are collected.</summary>
    public bool EnableTracking { get; set; } = true;

    public bool AnalyticsWindowVisible { get; set; } = false;

    /// <summary>Fight sessions kept in memory; the oldest is dropped past this.</summary>
    private int _maxSessionHistory = 50;
    public int MaxSessionHistory
    {
        get => _maxSessionHistory;
        set => _maxSessionHistory = Math.Clamp(value, 10, 100);
    }

    /// <summary>HP fraction below which a party member counts as a near-death event.</summary>
    private float _nearDeathThreshold = 0.15f;
    public float NearDeathThreshold
    {
        get => _nearDeathThreshold;
        set => _nearDeathThreshold = Math.Clamp(value, 0.05f, 0.30f);
    }

    /// <summary>Seconds of combat needed before a session is recorded.</summary>
    private float _minCombatDuration = 10f;
    public float MinCombatDuration
    {
        get => _minCombatDuration;
        set => _minCombatDuration = Math.Clamp(value, 5f, 60f);
    }

    public bool TrackCooldownDrift { get; set; } = true;

    /// <summary>Downtime split by cause (movement, death, mechanics, unexplained).</summary>
    public bool TrackDowntimeBreakdown { get; set; } = true;

    /// <summary>Per-use cooldown records and missed opportunities.</summary>
    public bool TrackCooldownDetails { get; set; } = true;

    /// <summary>Action id to cooldown seconds, filled per job when tracking starts.</summary>
    public Dictionary<uint, float> TrackedCooldowns { get; set; } = new();

    /// <summary>Analytics window section name to visible.</summary>
    public Dictionary<string, bool> SectionVisibility { get; set; } = new()
    {
        // Realtime tab
        ["RealtimeCombatStatus"] = true,
        ["RealtimeMetrics"] = true,
        ["RealtimeCooldowns"] = true,

        // Fight Summary tab
        ["SummaryScores"] = true,
        ["SummaryBreakdown"] = true,
        ["SummaryDowntime"] = true,
        ["SummaryCooldowns"] = true,
        ["SummaryIssues"] = true,

        // History tab
        ["HistorySessions"] = true,
        ["HistoryTrends"] = true,

        // Pull History tab
        ["PullHistoryList"] = true,
        ["PullHistoryDetail"] = true,
        ["PullHistoryTrend"] = true,
    };

    public bool ShowSummaryOnCombatEnd { get; set; } = false;

    /// <summary>Fights shorter than this many seconds get no summary popup.</summary>
    private int _summaryMinimumDurationSeconds = 60;
    public int SummaryMinimumDurationSeconds
    {
        get => _summaryMinimumDurationSeconds;
        set => _summaryMinimumDurationSeconds = Math.Clamp(value, 30, 300);
    }

    /// <summary>Seconds after combat ends before the summary popup shows.</summary>
    private float _summaryPopupDelaySeconds = 3.0f;
    public float SummaryPopupDelaySeconds
    {
        get => _summaryPopupDelaySeconds;
        set => _summaryPopupDelaySeconds = Math.Clamp(value, 0f, 10f);
    }

    private int _maxStoredSummaries = 10;
    public int MaxStoredSummaries
    {
        get => _maxStoredSummaries;
        set => _maxStoredSummaries = Math.Clamp(value, 5, 25);
    }
}

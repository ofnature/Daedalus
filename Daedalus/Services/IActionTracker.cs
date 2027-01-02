using System;
using System.Collections.Generic;
using System.Numerics;
using Daedalus.Models;
using Daedalus.Services.Analytics;

namespace Daedalus.Services;

/// <summary>
/// Tracks action attempts for debugging and GCD uptime analysis.
/// </summary>
public interface IActionTracker
{
    float DebugGcdRemaining { get; }
    bool DebugIsCasting { get; }
    bool DebugHasAnimLock { get; }
    bool DebugGcdReady { get; }
    bool DebugIsActive { get; }

    string LastDowntimeReason { get; }
    DateTime LastDowntimeTime { get; }
    int DowntimeEventCount { get; }

    int HistorySize { get; }

    void LogAttempt(
        uint actionId,
        string? targetName,
        uint? targetHp,
        ActionResult result,
        byte playerLevel,
        uint? statusCode = null,
        int? aoeTargetCount = null);

    /// <summary>
    /// Cached copy, rebuilt only when the history changed.
    /// </summary>
    IReadOnlyList<ActionAttempt> GetHistory();

    /// <summary>
    /// Call every frame while there is a target.
    /// </summary>
    void TrackGcdState(bool gcdReady, float gcdRemaining = 0, bool isCasting = false, bool hasAnimLock = false, bool isActive = false);

    /// <summary>
    /// Per-frame GCD state with downtime categorization.
    /// </summary>
    void TrackGcdState(
        bool gcdReady,
        float gcdRemaining,
        bool isCasting,
        bool hasAnimLock,
        bool isActive,
        bool playerAlive,
        Vector3 playerPosition,
        bool inMechanicWindow);

    DowntimeBreakdown GetDowntimeBreakdown();

    /// <summary>
    /// Incapacitation windows (Willful, Stun and similar) of the current or last combat.
    /// </summary>
    IReadOnlyList<(DateTime Start, DateTime End)> GetIncapacitationWindows();

    void StartCombat();

    /// <summary>
    /// Caches the final uptime so it can be reviewed after combat.
    /// </summary>
    void EndCombat();

    /// <summary>
    /// Duration in seconds.
    /// </summary>
    void LogGcdCast(float gcdDuration);

    /// <summary>
    /// Percentage, computed as XIVAnalysis does. Holds the last value after combat until the next one starts.
    /// </summary>
    float GetGcdUptime();

    float GetAverageTimeBetweenCasts();

    /// <summary>
    /// Percentage.
    /// </summary>
    float GetSuccessRate();

    (ActionResult reason, int count)? GetMostCommonFailure();

    (int total, int success, float successRate, float gcdUptime, float avgCastGap) GetStatistics();

    void Clear();

    void ClearSpellUsageCounts();

    /// <summary>
    /// Sorted by count, highest first.
    /// </summary>
    List<(string name, uint actionId, int count)> GetSpellUsageCounts();
}

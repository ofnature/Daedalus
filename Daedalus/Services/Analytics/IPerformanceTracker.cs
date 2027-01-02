using System;
using System.Collections.Generic;

namespace Daedalus.Services.Analytics;

public interface IPerformanceTracker
{
    bool IsTracking { get; }

    /// <summary>Seconds; 0 out of combat.</summary>
    float CombatDuration { get; }

    /// <summary>Null when not tracking.</summary>
    CombatMetricsSnapshot? GetCurrentSnapshot();

    /// <summary>Newest first, capped at the configured history size.</summary>
    IReadOnlyList<FightSession> GetSessionHistory();

    FightSession? GetLastSession();

    /// <summary>Null with fewer than 3 sessions.</summary>
    PerformanceTrend? GetTrend();

    void ClearHistory();

    void Update();

    event Action<FightSession>? OnSessionCompleted;

    event Action<uint, float>? OnNearDeath;

    event Action<uint>? OnDeath;

    /// <summary>Periods the player was dead or incapacitated, excluded from GCD gap analysis.</summary>
    IReadOnlyList<(DateTime Start, DateTime End)> GetUnableToActWindows();

    void RecordCooldownUse(uint actionId, string? context = null);

    void OnCooldownBecameReady(uint actionId);

    /// <summary>For the last completed fight; empty when there is none.</summary>
    IReadOnlyList<CooldownAnalysis> GetCooldownAnalysis();
}

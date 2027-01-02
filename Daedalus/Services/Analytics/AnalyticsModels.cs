using System;
using System.Collections.Generic;

namespace Daedalus.Services.Analytics;

public sealed class CombatMetricsSnapshot
{
    public float CombatDuration { get; init; }

    /// <summary>Percent, 0-100.</summary>
    public float GcdUptime { get; init; }

    public float PersonalDps { get; init; }

    public long TotalDamage { get; init; }

    public long TotalHealing { get; init; }

    /// <summary>Percent, 0-100.</summary>
    public float OverhealPercent { get; init; }

    public int Deaths { get; init; }

    public int NearDeaths { get; init; }

    public List<CooldownUsage> Cooldowns { get; init; } = new();

    public DateTime Timestamp { get; init; } = DateTime.Now;

    /// <summary>Set only when TrackDowntimeBreakdown is on.</summary>
    public DowntimeBreakdown? DowntimeAnalysis { get; init; }
}

public sealed class DowntimeBreakdown
{
    /// <summary>Seconds with the GCD ready and nothing used.</summary>
    public float TotalDowntimeSeconds { get; set; }

    public float MovementSeconds { get; set; }

    /// <summary>Dead or unable to act.</summary>
    public float DeathSeconds { get; set; }

    public float MechanicSeconds { get; set; }

    /// <summary>Ready, not moving, not dead, no mechanic.</summary>
    public float UnforcedSeconds { get; set; }

    public float MovementPercent => TotalDowntimeSeconds > 0
        ? MovementSeconds / TotalDowntimeSeconds * 100f : 0f;

    public float DeathPercent => TotalDowntimeSeconds > 0
        ? DeathSeconds / TotalDowntimeSeconds * 100f : 0f;

    public float MechanicPercent => TotalDowntimeSeconds > 0
        ? MechanicSeconds / TotalDowntimeSeconds * 100f : 0f;

    public float UnforcedPercent => TotalDowntimeSeconds > 0
        ? UnforcedSeconds / TotalDowntimeSeconds * 100f : 0f;
}

public sealed class CooldownUsage
{
    public uint ActionId { get; init; }

    public string Name { get; init; } = "";

    public float CooldownDuration { get; init; }

    public int TimesUsed { get; init; }

    /// <summary>Fight duration divided by the cooldown.</summary>
    public int OptimalUses { get; init; }

    public float Efficiency => OptimalUses > 0 ? (float)TimesUsed / OptimalUses * 100f : 0f;

    /// <summary>Average seconds late; 0 is perfect.</summary>
    public float AverageDrift { get; init; }

    public List<float> DriftValues { get; init; } = new();
}

public sealed class PerformanceScore
{
    public float Overall { get; init; }

    /// <summary>Percent, 0-100.</summary>
    public float GcdUptime { get; init; }

    public float CooldownEfficiency { get; init; }

    public float HealingEfficiency { get; init; }

    public float Survival { get; init; }

    public static string GetGrade(float score) => score switch
    {
        >= 99f => "A+",
        >= 95f => "A",
        >= 90f => "A-",
        >= 85f => "B+",
        >= 80f => "B",
        >= 75f => "B-",
        >= 70f => "C+",
        >= 65f => "C",
        >= 60f => "C-",
        >= 55f => "D+",
        >= 50f => "D",
        >= 45f => "D-",
        _ => "F"
    };

    public string OverallGrade => GetGrade(Overall);
}

public enum IssueType
{
    GcdDowntime,

    CooldownDrift,

    HighOverheal,

    PartyDeath,

    NearDeath,

    ResourceCapped,

    AbilityUnused
}

public enum IssueSeverity
{
    Info,

    Warning,

    Error
}

public sealed class PerformanceIssue
{
    public IssueType Type { get; init; }

    public IssueSeverity Severity { get; init; }

    public string Description { get; init; } = "";

    public string Suggestion { get; init; } = "";

    /// <summary>Seconds from the start; -1 for the whole fight.</summary>
    public float TimeInFight { get; init; } = -1f;

    public uint? ActionId { get; init; }
}

public sealed class FightSession
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public DateTime StartTime { get; init; }

    public DateTime EndTime { get; init; }

    public float Duration => (float)(EndTime - StartTime).TotalSeconds;

    public uint JobId { get; init; }

    public string ZoneName { get; init; } = "Unknown";

    public CombatMetricsSnapshot? FinalMetrics { get; init; }

    public PerformanceScore? Score { get; init; }

    public List<PerformanceIssue> Issues { get; init; } = new();

    public string Summary => $"{Duration:F0}s | Score: {Score?.Overall:F0 ?? 0}/100 ({Score?.OverallGrade ?? "?"})";
}

public sealed class PerformanceTrend
{
    public float AverageScore { get; init; }

    public float AverageGcdUptime { get; init; }

    /// <summary>Positive is improving, negative is declining.</summary>
    public float ScoreTrend { get; init; }

    public int SessionCount { get; init; }

    public string TrendDescription => ScoreTrend switch
    {
        > 2f => "Improving",
        < -2f => "Declining",
        _ => "Stable"
    };
}

public enum CooldownPhase
{
    /// <summary>First 15 seconds.</summary>
    Opener,

    Burst,

    Sustained,

    /// <summary>After a death or a mechanic.</summary>
    Recovery
}

public sealed class CooldownUseRecord
{
    public uint ActionId { get; init; }

    public DateTime Timestamp { get; init; }

    public float FightTimeSeconds { get; init; }

    /// <summary>Seconds late; 0 is perfect.</summary>
    public float DriftSeconds { get; init; }

    public CooldownPhase Phase { get; init; }

    /// <summary>False for a charge-based ability or a timing quirk.</summary>
    public bool WasAvailable { get; init; }

    public string? Context { get; init; }
}

public sealed class MissedCooldownOpportunity
{
    public uint ActionId { get; init; }

    public string AbilityName { get; init; } = "";

    public float FightTimeSeconds { get; init; }

    public float AvailableForSeconds { get; init; }

    public string Reason { get; init; } = "Unknown";
}

public sealed class CooldownAnalysis
{
    public uint ActionId { get; init; }

    public string Name { get; init; } = "";

    public float CooldownDuration { get; init; }

    public int TimesUsed { get; init; }

    /// <summary>Fight duration divided by the cooldown.</summary>
    public int OptimalUses { get; init; }

    public float Efficiency => OptimalUses > 0 ? (float)TimesUsed / OptimalUses * 100f : 0f;

    /// <summary>Average seconds late; 0 is perfect.</summary>
    public float AverageDrift { get; init; }

    public IReadOnlyList<CooldownUseRecord> Uses { get; init; } = Array.Empty<CooldownUseRecord>();

    public IReadOnlyList<MissedCooldownOpportunity> MissedOpportunities { get; init; } = Array.Empty<MissedCooldownOpportunity>();

    /// <summary>Uses in the first 15 seconds.</summary>
    public int OpenerUses { get; init; }

    public int BurstUses { get; init; }

    public int SustainedUses { get; init; }

    public float TotalDriftSeconds { get; init; }

    public int MissedUsesCount => MissedOpportunities.Count;

    public string PrimaryIssue { get; init; } = "Good";

    public string Rating => Efficiency switch
    {
        >= 90f => "Excellent",
        >= 75f => "Good",
        >= 50f => "Needs Work",
        _ => "Poor"
    };

    public string? Tip { get; init; }
}

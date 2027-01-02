using System;
using System.Collections.Generic;

namespace Daedalus.Services.FFLogs;

public sealed class FFlogsTokenResponse
{
    public string AccessToken { get; set; } = "";
    public string TokenType { get; set; } = "Bearer";
    public int ExpiresIn { get; set; }
}

public sealed class FFlogsCharacter
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Server { get; set; } = "";
    public string Region { get; set; } = "";
    public long? LodestoneId { get; set; }
}

public sealed class FFlogsEncounterRank
{
    public int EncounterId { get; set; }
    public string EncounterName { get; set; } = "";
    public float BestPercentile { get; set; }
    public float MedianPercentile { get; set; }
    public float BestAmount { get; set; }  // rDPS or HPS
    public int TotalKills { get; set; }
    public DateTime? LastKillTime { get; set; }
    public string? BestReportCode { get; set; }

    /// <summary>Against the previous data point; positive is improving.</summary>
    public float PercentileTrend { get; set; }
}

public sealed class FFlogsZoneRanking
{
    public int ZoneId { get; set; }
    public string ZoneName { get; set; } = "";
    public int Difficulty { get; set; }  // 101 = Savage
    public float AllStarsPoints { get; set; }
    public int AllStarsRank { get; set; }
    public int AllStarsRankPercent { get; set; }
    public List<FFlogsEncounterRank> Encounters { get; set; } = new();
}

public sealed class FFlogsParseRecord
{
    public float Percentile { get; set; }
    public float TodayPercentile { get; set; }  // Against today's rankings
    public float Amount { get; set; }  // rDPS or HPS
    public DateTime StartTime { get; set; }
    public string ReportCode { get; set; } = "";
    public int FightId { get; set; }
    public TimeSpan Duration { get; set; }
}

public sealed class FFlogsParseComparison
{
    public int EncounterId { get; set; }

    public string EncounterName { get; set; } = "";

    public float LocalDps { get; set; }

    public float FFlogsbestDps { get; set; }

    public float EstimatedPercentile { get; set; }

    /// <summary>Percent; negative is below the FFLogs best.</summary>
    public float DpsDifferencePercent => FFlogsbestDps > 0
        ? (LocalDps - FFlogsbestDps) / FFlogsbestDps * 100f
        : 0f;

    /// <summary>Percent.</summary>
    public float LocalGcdUptime { get; set; }

    /// <summary>Approximation for top parses.</summary>
    public float TopParseGcdUptime { get; set; } = 98.5f;

    /// <summary>Percent.</summary>
    public float LocalCooldownEfficiency { get; set; }

    /// <summary>Approximation for top parses.</summary>
    public float TopParseCooldownEfficiency { get; set; } = 95f;

    public List<string> ImprovementTips { get; set; } = new();

    public DateTime GeneratedAt { get; set; } = DateTime.Now;
}

public sealed class FFlogsRateLimitInfo
{
    public int PointsRemaining { get; set; }
    public int PointsLimit { get; set; }
    public int PointsResetIn { get; set; }  // Seconds

    public float UsagePercent => PointsLimit > 0
        ? (float)(PointsLimit - PointsRemaining) / PointsLimit * 100f
        : 0f;

    public bool IsLowOnPoints => PointsRemaining < 500;
}

public sealed class FFlogsCache<T>
{
    public T? Data { get; set; }
    public DateTime CachedAt { get; set; }
    public DateTime ExpiresAt { get; set; }

    public bool IsExpired => DateTime.Now > ExpiresAt;
    public bool IsValid => Data != null && !IsExpired;
}

public sealed class FFlogsResult<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Error { get; set; }
    public FFlogsErrorType ErrorType { get; set; }

    public static FFlogsResult<T> Ok(T data) => new() { Success = true, Data = data };
    public static FFlogsResult<T> Fail(string error, FFlogsErrorType type = FFlogsErrorType.Unknown) =>
        new() { Success = false, Error = error, ErrorType = type };
}

public enum FFlogsErrorType
{
    None,
    Unknown,
    InvalidCredentials,
    RateLimited,
    NetworkError,
    CharacterNotFound,
    NoParses,
    ServerError
}

/// <summary>FFLogs ids for Arcadion Savage M1S to M4S.</summary>
public static class FFlogsEncounterIds
{
    public const int BlackCatM1S = 93;
    public const int HoneyBLovelyM2S = 94;
    public const int BruteBomberM3S = 95;
    public const int WickedThunderM4S = 96;

    public const int ArcadionSavageZone = 62;

    public static string GetEncounterName(int encounterId) => encounterId switch
    {
        BlackCatM1S => "AAC Light-heavyweight M1 (Savage)",
        HoneyBLovelyM2S => "AAC Light-heavyweight M2 (Savage)",
        BruteBomberM3S => "AAC Light-heavyweight M3 (Savage)",
        WickedThunderM4S => "AAC Light-heavyweight M4 (Savage)",
        _ => $"Encounter {encounterId}"
    };
}

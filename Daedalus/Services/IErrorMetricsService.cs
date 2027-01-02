using System;
using System.Collections.Generic;

namespace Daedalus.Services;

/// <summary>
/// Counts suppressed errors per category instead of logging each one.
/// </summary>
public interface IErrorMetricsService
{
    void RecordError(string category, string message);

    IReadOnlyDictionary<string, ErrorMetric> GetMetrics();

    int TotalErrorCount { get; }

    void Clear();
}

public sealed record ErrorMetric
{
    public int Count { get; init; }

    public DateTime FirstOccurrence { get; init; }

    public DateTime LastOccurrence { get; init; }

    public string LastMessage { get; init; } = string.Empty;
}

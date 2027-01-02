namespace Daedalus.Services.Training;

/// <summary>Optional role-specific data; set only what applies.</summary>
public sealed record DecisionContext
{
    /// <summary>Target's HP percentage (0-100) when heal was decided.</summary>
    public float? TargetHpPercent { get; init; }

    public int? HealAmount { get; init; }

    public float? SelfHpPercent { get; init; }

    public bool? HitPositional { get; init; }

    /// <summary>Position requirement (e.g., "Rear", "Flank").</summary>
    public string? Position { get; init; }

    public int? ComboStep { get; init; }

    public string? ProcName { get; init; }

    public string? CurrentSong { get; init; }

    /// <summary>Seconds.</summary>
    public float? SongRemaining { get; init; }

    /// <summary>Seconds.</summary>
    public float? DotRemaining { get; init; }

    /// <summary>Current element/phase name (e.g., "Astral Fire").</summary>
    public string? CurrentPhase { get; init; }

    /// <summary>Target element/phase name (e.g., "Umbral Ice").</summary>
    public string? NextPhase { get; init; }

    public string? SummonName { get; init; }

    public int? GaugeValue { get; init; }

    /// <summary>Resource name (e.g., "Beast Gauge", "Ninki").</summary>
    public string? ResourceName { get; init; }

    public int? ResourceValue { get; init; }

    public int? EnemyCount { get; init; }
}

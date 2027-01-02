namespace Daedalus.Services.Prediction;

/// <summary>
/// BossModReborn forecast for content without a Cactbot timeline. Times are seconds, <see cref="float.MaxValue"/>
/// when none or unavailable.
/// </summary>
public interface IBossModForecastService
{
    bool IsAvailable { get; }

    bool HasActiveModule { get; }

    /// <summary>Primary actor name of the active module, or null.</summary>
    string? ActiveModuleName { get; }

    float NextRaidwideInSeconds { get; }

    float NextTankbusterInSeconds { get; }

    /// <summary>
    /// <c>BossMod.Hints.NextTankbusterDamageIn</c>, from live AI hints: covers any active module, not only those
    /// with a timeline.
    /// </summary>
    float NextTankbusterDamageInSeconds { get; }
}

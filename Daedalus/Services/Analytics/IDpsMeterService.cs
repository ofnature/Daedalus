using System.Collections.Generic;

namespace Daedalus.Services.Analytics;

/// <summary>Party DPS parser fed by the ActionEffect hook; pet damage merges into the owner.</summary>
public interface IDpsMeterService
{
    /// <summary>Null when out of combat.</summary>
    DpsEncounter? Current { get; }

    /// <summary>Newest first, capped at <see cref="Config.ParserConfig.FightHistoryCount"/>.</summary>
    IReadOnlyList<DpsEncounter> History { get; }

    /// <summary>Status of the ActorControl tick hook for the parser tooltip.</summary>
    string DescribeTickPipeline();

    /// <summary>Call every frame on the framework thread.</summary>
    void Update();

    void Reset();
}

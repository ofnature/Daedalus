using System.Collections.Generic;
using Daedalus.Timeline.Models;

namespace Daedalus.Timeline;

public interface ITimelineService
{
    bool IsActive { get; }

    /// <summary>Seconds from fight start; 0 when no timeline is active.</summary>
    float CurrentTime { get; }

    string CurrentPhase { get; }

    string FightName { get; }

    /// <summary>0 to 1; higher after a recent sync.</summary>
    float Confidence { get; }

    MechanicPrediction? NextRaidwide { get; }

    MechanicPrediction? NextTankBuster { get; }

    bool IsMechanicImminent(TimelineEntryType type, float withinSeconds);

    MechanicPrediction? GetNextMechanic(TimelineEntryType type);

    /// <summary>Called every frame.</summary>
    void Update();

    /// <summary>zoneId is the territory id.</summary>
    void LoadForZone(uint zoneId);

    void Clear();

    void OnAbilityUsed(uint sourceId, uint actionId);

    #region Simulation (Debug)

    bool IsSimulating { get; }

    /// <summary>Starts a simulated timeline; works in any zone.</summary>
    void StartSimulation();

    void StopSimulation();

    void SimulateSyncPoint(uint actionId);

    void AdvanceSimulationTime(float seconds);

    IReadOnlyList<MechanicPrediction> GetUpcomingMechanics(float windowSeconds);

    #endregion
}

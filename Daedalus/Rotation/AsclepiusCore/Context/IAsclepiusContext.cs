using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.AsclepiusCore.Helpers;
using Daedalus.Rotation.Common;
using Daedalus.Services.Healing;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;
using Daedalus.Services.Sage;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AsclepiusCore.Context;

/// <summary>Healer rotation context with the Sage state.</summary>
public interface IAsclepiusContext : IHealerRotationContext
{
    #region SGE-Specific Services

    /// <summary>Addersgall, 0-3 stacks, one per 20 s; the timer pauses at max.</summary>
    IAddersgallTrackingService AddersgallService { get; }

    /// <summary>Addersting, 0-3 stacks, from broken Eukrasian Diagnosis shields; spent by Toxikon.</summary>
    IAdderstingTrackingService AdderstingService { get; }

    IKardiaManager KardiaManager { get; }

    IEukrasiaStateService EukrasiaService { get; }

    /// <summary>Ranks allies for the no-tank Kardia fallback. Null when unavailable; callers must fail open.</summary>
    Daedalus.Services.Analytics.IDpsMeterService? DpsMeter { get; }

    #endregion

    #region SGE-Specific Helpers

    AsclepiusStatusHelper StatusHelper { get; }

    IPartyHelper PartyHelper { get; }

    #endregion

    #region Debug State

    AsclepiusDebugState Debug { get; }

    #endregion

    #region Healing Coordination

    /// <summary>Frame-scoped state that stops two handlers from healing the same target.</summary>
    HealingCoordinationState HealingCoordination { get; }

    #endregion

    #region Smart Healing Services

    ICoHealerDetectionService? CoHealerDetectionService { get; }

    IBossMechanicDetector? BossMechanicDetector { get; }

    IShieldTrackingService? ShieldTrackingService { get; }

    #endregion

    #region SGE Resource Properties (Cached)

    int AddersgallStacks { get; }

    /// <summary>Seconds until the next Addersgall stack; 0 at max stacks.</summary>
    float AddersgallTimer { get; }

    int AdderstingStacks { get; }

    bool HasEukrasia { get; }

    bool HasZoe { get; }

    bool HasKardiaPlaced { get; }

    /// <summary>Object id of the Kardia target, or 0.</summary>
    ulong KardiaTargetId { get; }

    bool CanSwapKardia { get; }

    bool HasSoteria { get; }

    bool HasPhilosophia { get; }

    #endregion

    #region Training Mode

    /// <summary>Null when training mode is off.</summary>
    ITrainingService? TrainingService { get; }

    #endregion

    #region Logging Helpers

    void LogHealDecision(string targetName, float hpPercent, string spellName, int predictedHeal, string reason);

    void LogOgcdDecision(string targetName, float hpPercent, string spellName, string reason);

    void LogDefensiveDecision(string targetName, float hpPercent, string spellName, float damageRate, string reason);

    void LogAddersgallDecision(string spellName, int stacksBefore, string reason);

    void LogKardiaDecision(string targetName, string action, string reason);

    #endregion
}

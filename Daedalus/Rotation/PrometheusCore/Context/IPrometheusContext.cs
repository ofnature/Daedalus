using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.PrometheusCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.PrometheusCore.Context;

public interface IPrometheusContext : IRangedDpsRotationContext
{
    #region Gauge State

    /// <summary>0-100; Hypercharge spends 50.</summary>
    int Heat { get; }

    /// <summary>0-100; Automaton Queen spends 50-100.</summary>
    int Battery { get; }

    bool IsOverheated { get; }

    /// <summary>Seconds.</summary>
    float OverheatRemaining { get; }

    bool IsQueenActive { get; }

    /// <summary>Seconds.</summary>
    float QueenRemaining { get; }

    /// <summary>Battery spent on the current or last Queen, which sets her damage.</summary>
    int LastQueenBattery { get; }

    #endregion

    #region Buff State

    bool HasReassemble { get; }

    /// <summary>Seconds.</summary>
    float ReassembleRemaining { get; }

    /// <summary>The Hypercharged buff from Barrel Stabilizer.</summary>
    bool HasHypercharged { get; }

    bool HasFullMetalMachinist { get; }

    bool HasExcavatorReady { get; }

    #endregion

    #region Target State

    bool HasWildfire { get; }

    /// <summary>Seconds.</summary>
    float WildfireRemaining { get; }

    bool HasBioblaster { get; }

    /// <summary>Seconds.</summary>
    float BioblasterRemaining { get; }

    #endregion

    #region Cooldown Tracking

    /// <summary>Two charges from Lv98.</summary>
    int DrillCharges { get; }

    /// <summary>Two charges from Lv84.</summary>
    int ReassembleCharges { get; }

    /// <summary>0-3.</summary>
    int GaussRoundCharges { get; }

    /// <summary>0-3.</summary>
    int RicochetCharges { get; }

    #endregion

    #region Helpers

    PrometheusStatusHelper StatusHelper { get; }

    RangedDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    PrometheusDebugState Debug { get; }

    #endregion

    #region Party Coordination

    /// <summary>Null when party coordination is off or unavailable.</summary>
    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    /// <summary>Null when Training Mode is off.</summary>
    ITrainingService? TrainingService { get; }

    #endregion
}

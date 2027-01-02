using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.NikeCore.Helpers;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.NikeCore.Context;

/// <summary>
/// Samurai rotation context.
/// </summary>
public interface INikeContext : IMeleeDpsRotationContext
{
    #region Kenki Gauge

    /// <summary>Kenki, 0-100.</summary>
    int Kenki { get; }

    #endregion

    #region Sen Gauge

    SAMActions.SenType Sen { get; }

    /// <summary>Number of active Sen, 0-3.</summary>
    int SenCount { get; }

    bool HasSetsu { get; }

    bool HasGetsu { get; }

    bool HasKa { get; }

    #endregion

    #region Meditation Gauge

    /// <summary>Meditation stacks, 0-3.</summary>
    int Meditation { get; }

    #endregion

    #region Buff State

    bool HasFugetsu { get; }

    /// <summary>Seconds.</summary>
    float FugetsuRemaining { get; }

    bool HasFuka { get; }

    /// <summary>Seconds.</summary>
    float FukaRemaining { get; }

    bool HasMeikyoShisui { get; }

    int MeikyoStacks { get; }

    bool HasOgiNamikiriReady { get; }

    /// <summary>Status 2960 only, for debug display.</summary>
    bool HasKaeshiNamikiriReady { get; }

    /// <summary>Kaeshi: Namikiri is in the Ogi Namikiri slot or its status is up.</summary>
    bool KaeshiNamikiriReady { get; }

    /// <summary>A Kaeshi variant is in the Tsubame-gaeshi slot or its status is up.</summary>
    bool TsubameGaeshiActionReady { get; }

    /// <summary>Status 4216 only, for debug display.</summary>
    bool HasTsubameGaeshiReady { get; }

    bool HasZanshinReady { get; }

    #endregion

    #region DoT State

    bool HasHiganbanaOnTarget { get; }

    /// <summary>Seconds.</summary>
    float HiganbanaRemaining { get; }

    #endregion

    #region Iaijutsu State

    /// <summary>Debug and training display only; the rotation uses slot probes.</summary>
    SAMActions.IaijutsuType LastIaijutsu { get; }

    #endregion

    #region Helpers

    NikeStatusHelper StatusHelper { get; }

    MeleeDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    NikeDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    /// <summary>Null when training mode is not available.</summary>
    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

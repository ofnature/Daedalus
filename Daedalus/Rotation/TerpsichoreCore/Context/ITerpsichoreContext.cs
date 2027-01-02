using Daedalus.Rotation.Common;
using Daedalus.Rotation.TerpsichoreCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.TerpsichoreCore.Context;

public interface ITerpsichoreContext : IRangedDpsRotationContext
{
    #region Gauge State

    /// <summary>0-100.</summary>
    int Esprit { get; }

    /// <summary>0-4.</summary>
    int Feathers { get; }

    bool IsDancing { get; }

    /// <summary>0-3.</summary>
    int StepIndex { get; }

    /// <summary>Next step: 1 = Emboite, 2 = Entrechat, 3 = Jete, 4 = Pirouette.</summary>
    byte CurrentStep { get; }

    /// <summary>Length 4: Standard Step uses the first 2, Technical Step all 4.</summary>
    byte[] DanceSteps { get; }

    #endregion

    #region Proc State

    /// <summary>Silken or Flourishing Symmetry.</summary>
    bool HasSilkenSymmetry { get; }

    /// <summary>Silken or Flourishing Flow.</summary>
    bool HasSilkenFlow { get; }

    bool HasThreefoldFanDance { get; }

    bool HasFourfoldFanDance { get; }

    #endregion

    #region Buff State

    bool HasFlourishingFinish { get; }

    bool HasFlourishingStarfall { get; }

    bool HasDevilment { get; }

    float DevilmentRemaining { get; }

    bool HasStandardFinish { get; }

    bool HasTechnicalFinish { get; }

    #endregion

    #region High-Level Procs (Lv.90+)

    bool HasLastDanceReady { get; }

    bool HasFinishingMoveReady { get; }

    bool HasDanceOfTheDawnReady { get; }

    #endregion

    #region Partner State

    bool HasDancePartner { get; }

    /// <summary>Entity id, 0 when none.</summary>
    uint DancePartnerId { get; }

    #endregion

    #region Helpers

    TerpsichoreStatusHelper StatusHelper { get; }

    TerpsichorePartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    TerpsichoreDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    ITrainingService? TrainingService { get; }

    #endregion
}

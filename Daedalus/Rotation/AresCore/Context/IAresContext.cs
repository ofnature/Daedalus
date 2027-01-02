using Daedalus.Rotation.Common;
using Daedalus.Rotation.AresCore.Helpers;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.AresCore.Context;

public interface IAresContext : ITankRotationContext
{
    #region Warrior Gauge

    /// <summary>Beast Gauge, 0 to 100.</summary>
    int BeastGauge { get; }

    #endregion

    #region Buff State

    bool HasDefiance { get; }

    bool HasSurgingTempest { get; }

    /// <summary>Seconds.</summary>
    float SurgingTempestRemaining { get; }

    bool HasInnerRelease { get; }

    int InnerReleaseStacks { get; }

    bool HasNascentChaos { get; }

    bool HasPrimalRendReady { get; }

    bool HasPrimalRuinationReady { get; }

    bool HasWrathful { get; }

    /// <summary>Inner Chaos currently replaces Fell Cleave.</summary>
    bool InnerChaosReady { get; }

    /// <summary>Chaotic Cyclone currently replaces Decimate.</summary>
    bool ChaoticCycloneReady { get; }

    /// <summary>Primal Wrath currently replaces Inner Release.</summary>
    bool PrimalWrathReady { get; }

    /// <summary>Primal Ruination currently replaces Primal Rend.</summary>
    bool PrimalRuinationReady { get; }

    #endregion

    #region Defensive State

    bool HasActiveMitigation { get; }

    bool HasHolmgang { get; }

    /// <summary>Vengeance or Damnation.</summary>
    bool HasVengeance { get; }

    /// <summary>Bloodwhetting or Raw Intuition.</summary>
    bool HasBloodwhetting { get; }

    #endregion

    #region Helpers

    AresStatusHelper StatusHelper { get; }

    AresPartyHelper PartyHelper { get; }

    #endregion

    #region Training

    /// <summary>Null when training mode is not available.</summary>
    ITrainingService? TrainingService { get; }

    #endregion

    #region Debug

    AresDebugState Debug { get; }

    #endregion

    #region Target

    Dalamud.Game.ClientState.Objects.Types.IBattleChara? CurrentTarget { get; }

    #endregion
}

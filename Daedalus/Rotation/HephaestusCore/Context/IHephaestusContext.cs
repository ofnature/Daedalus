using Daedalus.Rotation.Common;
using Daedalus.Rotation.HephaestusCore.Helpers;

namespace Daedalus.Rotation.HephaestusCore.Context;

public interface IHephaestusContext : ITankRotationContext
{
    #region Cartridge Gauge

    /// <summary>Cartridge count, 0-3.</summary>
    int Cartridges { get; }

    bool HasMaxCartridges { get; }

    /// <summary>At least one cartridge; also covers Burst Strike.</summary>
    bool CanUseGnashingFang { get; }

    /// <summary>At least two cartridges.</summary>
    bool CanUseDoubleDown { get; }

    #endregion

    #region Continuation Ready States

    bool IsReadyToRip { get; }

    bool IsReadyToTear { get; }

    bool IsReadyToGouge { get; }

    bool IsReadyToBlast { get; }

    bool IsReadyToBrand { get; }

    bool IsReadyToReign { get; }

    /// <summary>Any continuation proc except Ready to Reign.</summary>
    bool HasAnyContinuationReady { get; }

    #endregion

    #region Reign of Beasts Combo State

    /// <summary>0 = none, 1 = Noble Blood next, 2 = Lion Heart next.</summary>
    int ReignComboStep { get; }

    bool IsInReignCombo { get; }

    #endregion

    #region Gnashing Fang Combo State

    /// <summary>0 = none, 1 = Savage Claw next, 2 = Wicked Talon next.</summary>
    int GnashingFangStep { get; }

    bool IsInGnashingFangCombo { get; }

    #endregion

    #region Buff State

    bool HasRoyalGuard { get; }

    bool HasNoMercy { get; }

    /// <summary>Seconds.</summary>
    float NoMercyRemaining { get; }

    #endregion

    #region Defensive State

    bool HasActiveMitigation { get; }

    bool HasSuperbolide { get; }

    /// <summary>Nebula or Great Nebula.</summary>
    bool HasNebula { get; }

    /// <summary>Heart of Stone or Heart of Corundum.</summary>
    bool HasHeartOfCorundum { get; }

    bool HasCamouflage { get; }

    bool HasAurora { get; }

    #endregion

    #region DoT State

    /// <summary>On the current target.</summary>
    bool HasSonicBreakDot { get; }

    /// <summary>On the current target.</summary>
    bool HasBowShockDot { get; }

    #endregion

    #region Helpers

    HephaestusStatusHelper StatusHelper { get; }

    HephaestusPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    HephaestusDebugState Debug { get; }

    #endregion

    #region Target

    Dalamud.Game.ClientState.Objects.Types.IBattleChara? CurrentTarget { get; }

    #endregion

    #region Training

    /// <summary>Null when training mode is not available.</summary>
    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

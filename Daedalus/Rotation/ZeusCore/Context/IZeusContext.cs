using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ZeusCore.Helpers;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.ZeusCore.Context;

public interface IZeusContext : IMeleeDpsRotationContext
{
    #region Gauge State

    /// <summary>0-2; spent by Wyrmwind Thrust.</summary>
    int FirstmindsFocus { get; }

    /// <summary>0-2; at 2, Geirskogul enters Life of the Dragon.</summary>
    int EyeCount { get; }

    bool IsLifeOfDragonActive { get; }

    /// <summary>Seconds.</summary>
    float LifeOfDragonRemaining { get; }

    #endregion

    #region Combo State

    bool IsInVorpalCombo { get; }

    bool IsInDisembowelCombo { get; }

    bool IsInAoeCombo { get; }

    #endregion

    #region Buff State

    bool HasPowerSurge { get; }

    float PowerSurgeRemaining { get; }

    bool HasLanceCharge { get; }

    float LanceChargeRemaining { get; }

    bool HasLifeSurge { get; }

    bool HasBattleLitany { get; }

    float BattleLitanyRemaining { get; }

    bool HasRightEye { get; }

    #endregion

    #region Proc State

    /// <summary>Enables Mirage Dive.</summary>
    bool HasDiveReady { get; }

    bool HasFangAndClawBared { get; }

    bool HasWheelInMotion { get; }

    bool HasDraconianFire { get; }

    bool HasNastrondReady { get; }

    /// <summary>Enables Rise of the Dragon.</summary>
    bool HasDragonsFlight { get; }

    bool HasStarcrossReady { get; }

    #endregion

    #region DoT State

    /// <summary>Chaos Thrust / Chaotic Spring on the target.</summary>
    bool HasDotOnTarget { get; }

    float DotRemaining { get; }

    #endregion

    #region Helpers

    ZeusStatusHelper StatusHelper { get; }

    MeleeDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    ZeusDebugState Debug { get; }

    #endregion

    #region Party Coordination

    /// <summary>Null when party coordination is off or unavailable.</summary>
    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

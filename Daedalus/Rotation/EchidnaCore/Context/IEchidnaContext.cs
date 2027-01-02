using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.EchidnaCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.EchidnaCore.Context;

public interface IEchidnaContext : IMeleeDpsRotationContext
{
    #region Gauge State

    /// <summary>0 to 100; Reawaken needs 50.</summary>
    int SerpentOffering { get; }

    /// <summary>0 to 5 during Reawaken.</summary>
    int AnguineTribute { get; }

    /// <summary>0 to 3.</summary>
    int RattlingCoils { get; }

    bool IsReawakened { get; }

    VPRActions.DreadCombo DreadCombo { get; }

    /// <summary>Which follow-up oGCD is available: Death Rattle, Last Lash or a Legacy.</summary>
    VPRActions.SerpentCombo SerpentCombo { get; }

    #endregion

    #region Buff State

    bool HasHuntersInstinct { get; }

    float HuntersInstinctRemaining { get; }

    bool HasSwiftscaled { get; }

    float SwiftscaledRemaining { get; }

    bool HasHonedSteel { get; }

    bool HasHonedReavers { get; }

    bool HasReadyToReawaken { get; }

    #endregion

    #region Venom Buffs (Positional Tracking)

    bool HasFlankstungVenom { get; }

    bool HasHindstungVenom { get; }

    bool HasFlanksbaneVenom { get; }

    bool HasHindsbaneVenom { get; }

    bool HasGrimskinsVenom { get; }

    bool HasGrimhuntersVenom { get; }

    #endregion

    #region oGCD Proc State

    bool HasPoisedForTwinfang { get; }

    bool HasPoisedForTwinblood { get; }

    #endregion

    #region Target State

    bool HasNoxiousGnash { get; }

    float NoxiousGnashRemaining { get; }

    #endregion

    #region Helpers

    EchidnaStatusHelper StatusHelper { get; }

    MeleeDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    EchidnaDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    ITrainingService? TrainingService { get; }

    #endregion
}

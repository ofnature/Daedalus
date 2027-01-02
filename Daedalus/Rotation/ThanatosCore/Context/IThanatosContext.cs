using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ThanatosCore.Helpers;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.ThanatosCore.Context;

public interface IThanatosContext : IMeleeDpsRotationContext
{
    #region Gauge State

    /// <summary>0-100.</summary>
    int Soul { get; }

    /// <summary>0-100.</summary>
    int Shroud { get; }

    /// <summary>0-5, consumed by Void/Cross Reaping.</summary>
    int LemureShroud { get; }

    /// <summary>0-5, built by Void/Cross Reaping, consumed by Lemure's Slice.</summary>
    int VoidShroud { get; }

    bool IsEnshrouded { get; }

    float EnshroudTimer { get; }

    #endregion

    #region Soul Reaver State

    bool HasSoulReaver { get; }

    /// <summary>2 from Gluttony, 1 from Blood Stalk.</summary>
    int SoulReaverStacks { get; }

    /// <summary>Lv96+ Gluttony grants Executioner instead of Soul Reaver; same positionals as Gibbet/Gallows.</summary>
    bool HasExecutioner { get; }

    /// <summary>Gluttony grants 2.</summary>
    int ExecutionerStacks { get; }

    bool HasEnhancedGibbet { get; }

    bool HasEnhancedGallows { get; }

    bool HasEnhancedVoidReaping { get; }

    bool HasEnhancedCrossReaping { get; }

    #endregion

    #region Buff State

    bool HasArcaneCircle { get; }

    float ArcaneCircleRemaining { get; }

    bool HasBloodsownCircle { get; }

    /// <summary>Spent by Plentiful Harvest.</summary>
    int ImmortalSacrificeStacks { get; }

    bool HasSoulsow { get; }

    #endregion

    #region Proc State

    bool HasPerfectioParata { get; }

    bool HasOblatio { get; }

    bool HasIdealHost { get; }

    bool HasEnhancedHarpe { get; }

    #endregion

    #region Target State

    bool HasDeathsDesign { get; }

    float DeathsDesignRemaining { get; }

    #endregion

    #region Helpers

    ThanatosStatusHelper StatusHelper { get; }

    MeleeDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    ThanatosDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

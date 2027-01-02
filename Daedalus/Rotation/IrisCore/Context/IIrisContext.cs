using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.IrisCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;
using static Daedalus.Data.PCTActions;

namespace Daedalus.Rotation.IrisCore.Context;

public interface IIrisContext : ICasterDpsRotationContext
{
    #region Palette Gauge

    /// <summary>0-100.</summary>
    int PaletteGauge { get; }

    /// <summary>Gauge at 50 or more.</summary>
    bool CanUseSubtractivePalette { get; }

    #endregion

    #region Paint Stacks

    /// <summary>0-5.</summary>
    int WhitePaint { get; }

    bool HasWhitePaint { get; }

    bool HasBlackPaint { get; }

    #endregion

    #region Canvas State

    bool HasCreatureCanvas { get; }

    CreatureMotifType CreatureMotifType { get; }

    bool HasWeaponCanvas { get; }

    bool HasLandscapeCanvas { get; }

    #endregion

    #region Muse State

    int LivingMuseCharges { get; }

    bool LivingMuseReady { get; }

    bool StrikingMuseReady { get; }

    bool StarryMuseReady { get; }

    #endregion

    #region Portrait State

    bool MogReady { get; }

    bool MadeenReady { get; }

    #endregion

    #region Hammer Combo State

    bool IsInHammerCombo { get; }

    /// <summary>0-2.</summary>
    int HammerComboStep { get; }

    int HammerTimeStacks { get; }

    #endregion

    #region Base Combo State

    /// <summary>0-2, for the base or the subtractive combo.</summary>
    int BaseComboStep { get; }

    bool IsInSubtractiveCombo { get; }

    #endregion

    #region Buff State

    bool HasStarryMuse { get; }

    float StarryMuseRemaining { get; }

    bool HasHyperphantasia { get; }

    int HyperphantasiaStacks { get; }

    bool HasInspiration { get; }

    bool HasSubtractiveSpectrum { get; }

    bool HasStarstruck { get; }

    bool HasRainbowBright { get; }

    bool HasHammerTime { get; }

    bool HasSubtractivePalette { get; }

    float SubtractivePaletteRemaining { get; }

    bool HasMonochromeTones { get; }

    #endregion

    #region Cooldown State

    bool SubtractivePaletteReady { get; }

    bool TemperaCoatReady { get; }

    bool TemperaGrassaReady { get; }

    bool SmudgeReady { get; }

    bool SwiftcastReady { get; }

    bool LucidDreamingReady { get; }

    #endregion

    #region Helpers

    IrisStatusHelper StatusHelper { get; }

    CasterPartyHelper PartyHelper { get; }

    IrisDebugState Debug { get; }

    #endregion

    #region Utility Properties

    bool ShouldUseAoe { get; }

    int NearbyEnemyCount { get; }

    bool IsInBurstWindow { get; }

    bool CanPaintMotif { get; }

    bool NeedsCreatureMotif { get; }

    bool NeedsWeaponMotif { get; }

    bool NeedsLandscapeMotif { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    ITrainingService? TrainingService { get; }

    #endregion
}

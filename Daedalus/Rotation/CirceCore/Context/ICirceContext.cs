using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.CirceCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.CirceCore.Context;

public interface ICirceContext : ICasterDpsRotationContext
{
    #region Mana State

    /// <summary>0-100.</summary>
    int BlackMana { get; }

    /// <summary>0-100.</summary>
    int WhiteMana { get; }

    /// <summary>Black minus White.</summary>
    int ManaImbalance { get; }

    int AbsoluteManaImbalance { get; }

    /// <summary>True when the two manas differ by less than 30.</summary>
    bool IsManaBalanced { get; }

    /// <summary>0-3.</summary>
    int ManaStacks { get; }

    /// <summary>In combat past the minimum time, with both manas at the configured floor or Magicked Swordplay up.</summary>
    bool CanStartMeleeCombo { get; }

    /// <summary>Magicked Swordplay active: Manafication's 3 free enchanted melee GCDs.</summary>
    bool HasMagickedSwordplay { get; }

    int LowerMana { get; }

    #endregion

    #region Dualcast State

    bool HasDualcast { get; }

    float DualcastRemaining { get; }

    bool ShouldHardcast { get; }

    #endregion

    #region Proc State

    bool HasVerfire { get; }

    float VerfireRemaining { get; }

    bool HasVerstone { get; }

    float VerstoneRemaining { get; }

    bool HasAnyProc { get; }

    bool HasBothProcs { get; }

    #endregion

    #region Melee Combo State

    bool IsInMeleeCombo { get; }

    /// <summary>0=none, 1=Zwerchhau next, 2=Redoublement next, 3=finisher next, 4=Scorch next, 5=Resolution next.</summary>
    int MeleeComboStep { get; }

    bool IsInMoulinetCombo { get; }

    /// <summary>0=none, 1=Deux next, 2=Trois next.</summary>
    int MoulinetStep { get; }

    bool IsFinisherReady { get; }

    bool IsScorchReady { get; }

    bool IsResolutionReady { get; }

    bool IsGrandImpactReady { get; }

    #endregion

    #region Buff State

    bool HasEmbolden { get; }

    float EmboldenRemaining { get; }

    bool HasManafication { get; }

    float ManaficationRemaining { get; }

    bool HasAcceleration { get; }

    float AccelerationRemaining { get; }

    /// <summary>Thorned Flourish up, so Vice of Thorns is usable.</summary>
    bool HasThornedFlourish { get; }

    bool HasPrefulgenceReady { get; }

    bool HasMagickBarrier { get; }

    #endregion

    #region Cooldown State

    bool FlecheReady { get; }

    bool ContreSixteReady { get; }

    bool EmboldenReady { get; }

    bool ManaficationReady { get; }

    int CorpsACorpsCharges { get; }

    int EngagementCharges { get; }

    int AccelerationCharges { get; }

    bool SwiftcastReady { get; }

    bool LucidDreamingReady { get; }

    #endregion

    #region Helpers

    CirceStatusHelper StatusHelper { get; }

    CasterPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    CirceDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    ITrainingService? TrainingService { get; }

    #endregion
}

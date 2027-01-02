using Daedalus.Rotation.Common;
using Daedalus.Rotation.PersephoneCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.PersephoneCore.Context;

public interface IPersephoneContext : ICasterDpsRotationContext
{
    #region Demi-Summon State

    bool IsBahamutActive { get; }
    bool IsPhoenixActive { get; }
    bool IsSolarBahamutActive { get; }
    bool IsDemiSummonActive { get; }

    /// <summary>Seconds left on the current demi-summon.</summary>
    float DemiSummonTimer { get; }

    int DemiSummonGcdsRemaining { get; }

    #endregion

    #region Primal Attunement State

    /// <summary>0 none, 1 Ifrit (Ruby), 2 Titan (Topaz), 3 Garuda (Emerald).</summary>
    int CurrentAttunement { get; }

    /// <summary>Stacks left: Ruby starts at 2, Topaz and Emerald at 4.</summary>
    int AttunementStacks { get; }

    /// <summary>Seconds.</summary>
    float AttunementTimer { get; }

    bool IsIfritAttuned { get; }
    bool IsTitanAttuned { get; }
    bool IsGarudaAttuned { get; }

    #endregion

    #region Primal Availability

    bool CanSummonIfrit { get; }
    bool CanSummonTitan { get; }
    bool CanSummonGaruda { get; }

    /// <summary>0-3.</summary>
    int PrimalsAvailable { get; }

    #endregion

    #region Aetherflow State

    /// <summary>0-2.</summary>
    int AetherflowStacks { get; }

    bool HasAetherflow { get; }

    #endregion

    #region Buff State

    /// <summary>Enables Ruin IV.</summary>
    bool HasFurtherRuin { get; }

    float FurtherRuinRemaining { get; }
    bool HasSearingLight { get; }
    float SearingLightRemaining { get; }

    /// <summary>Enables Crimson Cyclone.</summary>
    bool HasIfritsFavor { get; }

    /// <summary>Granted by Crimson Cyclone; enables Crimson Strike.</summary>
    bool HasCrimsonStrikeReady { get; }

    /// <summary>Enables Mountain Buster.</summary>
    bool HasTitansFavor { get; }

    /// <summary>Enables Slipstream.</summary>
    bool HasGarudasFavor { get; }

    /// <summary>Enables Searing Flash.</summary>
    bool HasRubysGlimmer { get; }

    /// <summary>Mountain Buster shows in the Astral Flow slot (RSR MountainBusterPvEReady).</summary>
    bool MountainBusterReady { get; }

    bool HasRadiantAegis { get; }

    #endregion

    #region Cooldown State

    bool SearingLightReady { get; }
    bool EnergyDrainReady { get; }

    /// <summary>Enkindle for the current demi-summon.</summary>
    bool EnkindleReady { get; }

    /// <summary>Deathflare, Rekindle or Sunflare.</summary>
    bool AstralFlowReady { get; }

    int RadiantAegisCharges { get; }
    bool SwiftcastReady { get; }
    bool LucidDreamingReady { get; }

    #endregion

    #region Summoner State Tracking

    bool HasUsedEnkindleThisPhase { get; }
    bool HasUsedAstralFlowThisPhase { get; }
    void MarkEnkindleUsed();
    void MarkAstralFlowUsed();
    bool HasPetSummoned { get; }

    #endregion

    #region Helpers

    PersephoneStatusHelper StatusHelper { get; }
    PersephonePartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    PersephoneDebugState Debug { get; }

    #endregion

    #region Party Coordination

    /// <summary>Null when party coordination is off.</summary>
    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    /// <summary>Null when Training Mode is off.</summary>
    ITrainingService? TrainingService { get; }

    #endregion
}

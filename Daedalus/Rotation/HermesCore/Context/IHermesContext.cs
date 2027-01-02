using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.HermesCore.Helpers;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.HermesCore.Context;

public interface IHermesContext : IMeleeDpsRotationContext
{
    #region Ninki Gauge

    /// <summary>0-100.</summary>
    int Ninki { get; }

    /// <summary>0-5. Armor Crush adds stacks, Aeolian Edge spends one.</summary>
    int Kazematoi { get; }

    #endregion

    #region Mudra State

    /// <summary>Game Mudra status 496.</summary>
    bool HasGameMudraStatus { get; }

    /// <summary>MudraHelper sequence running. Debug only, it does not block the GCD or oGCDs.</summary>
    bool IsMudraSequenceActive { get; }

    /// <summary>Game status or helper sequence, for debug.</summary>
    bool IsMudraActive { get; }

    /// <summary>0-3.</summary>
    int MudraCount { get; }

    NINActions.MudraType Mudra1 { get; }

    NINActions.MudraType Mudra2 { get; }

    NINActions.MudraType Mudra3 { get; }

    bool HasKassatsu { get; }

    bool HasTenChiJin { get; }

    int TenChiJinStacks { get; }

    #endregion

    #region Buff State

    bool HasSuiton { get; }

    /// <summary>Seconds.</summary>
    float SuitonRemaining { get; }

    bool HasBunshin { get; }

    int BunshinStacks { get; }

    bool HasPhantomKamaitachiReady { get; }

    bool HasRaijuReady { get; }

    int RaijuStacks { get; }

    bool HasMeisui { get; }

    bool HasTenriJindoReady { get; }

    #endregion

    #region Debuff State

    bool HasKunaisBaneOnTarget { get; }

    float KunaisBaneRemaining { get; }

    bool HasDokumoriOnTarget { get; }

    float DokumoriRemaining { get; }

    /// <summary>Within about 19s of Mug or Dokumori, as RSR's InMug.</summary>
    bool InMug { get; }

    /// <summary>Within about 17s of Trick Attack or Kunai's Bane, as RSR's InTrickAttack.</summary>
    bool InTrickAttack { get; }

    #endregion

    #region Helpers

    HermesStatusHelper StatusHelper { get; }

    MeleeDpsPartyHelper PartyHelper { get; }

    MudraHelper MudraHelper { get; }

    #endregion

    #region Debug

    HermesDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    /// <summary>Null when training mode is not available.</summary>
    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

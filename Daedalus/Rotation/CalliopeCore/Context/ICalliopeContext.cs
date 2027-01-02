using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.CalliopeCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.CalliopeCore.Context;

public interface ICalliopeContext : IRangedDpsRotationContext
{
    #region Gauge State

    /// <summary>0-100.</summary>
    int SoulVoice { get; }

    /// <summary>Seconds remaining.</summary>
    float SongTimer { get; }

    /// <summary>0-4: Pitch Perfect stacks under Minuet, speed stacks under Paeon.</summary>
    int Repertoire { get; }

    /// <summary>0 = none, 1 = Mage's Ballad, 2 = Army's Paeon, 3 = Wanderer's Minuet.</summary>
    byte CurrentSong { get; }

    /// <summary>Coda for Radiant Finale, 0-3.</summary>
    int CodaCount { get; }

    #endregion

    #region Song State

    bool IsWanderersMinuetActive { get; }

    bool IsMagesBalladActive { get; }

    bool IsArmysPaeonActive { get; }

    bool NoSongActive { get; }

    #endregion

    #region Buff State

    /// <summary>Hawk's Eye is the Straight Shot Ready status.</summary>
    bool HasHawksEye { get; }

    bool HasRagingStrikes { get; }

    /// <summary>Seconds.</summary>
    float RagingStrikesRemaining { get; }

    bool HasBattleVoice { get; }

    bool HasBarrage { get; }

    bool HasRadiantFinale { get; }

    bool HasBlastArrowReady { get; }

    bool HasResonantArrowReady { get; }

    bool HasRadiantEncoreReady { get; }

    #endregion

    #region DoT State

    /// <summary>Caustic Bite or Venomous Bite, ours, on the current target.</summary>
    bool HasCausticBite { get; }

    /// <summary>Seconds.</summary>
    float CausticBiteRemaining { get; }

    /// <summary>Stormbite or Windbite, ours, on the current target.</summary>
    bool HasStormbite { get; }

    /// <summary>Seconds.</summary>
    float StormbiteRemaining { get; }

    #endregion

    #region Cooldown Tracking

    /// <summary>Shared by Bloodletter and Heartbreak Shot, 0-3.</summary>
    int BloodletterCharges { get; }

    #endregion

    #region Helpers

    CalliopeStatusHelper StatusHelper { get; }

    RangedDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    CalliopeDebugState Debug { get; }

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

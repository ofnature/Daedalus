using Daedalus.Rotation.Common;
using Daedalus.Rotation.NyxCore.Helpers;

namespace Daedalus.Rotation.NyxCore.Context;

public interface INyxContext : ITankRotationContext
{
    #region Dark Knight Gauge

    /// <summary>Blood Gauge, 0-100.</summary>
    int BloodGauge { get; }

    #endregion

    #region MP Resource

    /// <summary>Current MP, 0-10000.</summary>
    int CurrentMp { get; }

    int MaxMp { get; }

    bool HasEnoughMpForTbn { get; }

    bool HasEnoughMpForEdge { get; }

    #endregion

    #region Buff State

    bool HasGrit { get; }

    bool HasDarkside { get; }

    float DarksideRemaining { get; }

    bool HasBloodWeapon { get; }

    float BloodWeaponRemaining { get; }

    bool HasDelirium { get; }

    /// <summary>Delirium stacks; below Lv96 only, each Bloodspiller spends one.</summary>
    int DeliriumStacks { get; }

    /// <summary>Set when The Blackest Night breaks; the next Edge or Flood costs no MP.</summary>
    bool HasDarkArts { get; }

    /// <summary>Granted by Torcleaver; enables Disesteem.</summary>
    bool HasScornfulEdge { get; }

    #endregion

    #region Defensive State

    bool HasActiveMitigation { get; }

    bool HasLivingDead { get; }

    /// <summary>Walking Dead: the player dies unless healed to full before it ends.</summary>
    bool HasWalkingDead { get; }

    bool HasShadowWall { get; }

    bool HasDarkMind { get; }

    bool HasTheBlackestNight { get; }

    bool HasOblation { get; }

    #endregion

    #region Living Shadow

    bool HasLivingShadow { get; }

    #endregion

    #region Ground DoT

    bool HasSaltedEarth { get; }

    #endregion

    #region Helpers

    NyxStatusHelper StatusHelper { get; }

    NyxPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    NyxDebugState Debug { get; }

    #endregion

    #region Target

    Dalamud.Game.ClientState.Objects.Types.IBattleChara? CurrentTarget { get; }

    #endregion

    #region Training

    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

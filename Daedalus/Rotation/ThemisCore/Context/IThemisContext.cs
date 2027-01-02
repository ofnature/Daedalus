using Daedalus.Rotation.Common;
using Daedalus.Rotation.ThemisCore.Helpers;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.ThemisCore.Context;

public interface IThemisContext : ITankRotationContext
{
    #region Paladin Gauge

    /// <summary>0-100.</summary>
    int OathGauge { get; }

    #endregion

    #region Buff State

    bool HasFightOrFlight { get; }

    bool HasGoringBladeReady { get; }

    float FightOrFlightRemaining { get; }

    bool HasRequiescat { get; }

    /// <summary>Each Holy Spirit or Holy Circle consumes one stack.</summary>
    int RequiescatStacks { get; }

    /// <summary>From Royal Authority: the next Holy Spirit is instant.</summary>
    bool HasDivineMight { get; }

    bool HasSwordOath { get; }

    int SwordOathStacks { get; }

    /// <summary>0 = not in chain, 1 = Atonement, 2 = Supplication, 3 = Sepulchre ready.</summary>
    int AtonementStep { get; }

    /// <summary>0 = not in chain, 1 = Confiteor, 2 = Faith, 3 = Truth, 4 = Valor ready.</summary>
    int ConfiteorStep { get; }

    bool HasBladeOfHonor { get; }

    #endregion

    #region Defensive State

    bool HasActiveMitigation { get; }

    bool HasHallowedGround { get; }

    #endregion

    #region DoT State

    /// <summary>Seconds on the current target; 0 when absent.</summary>
    float GoringBladeRemaining { get; }

    #endregion

    #region Target

    Dalamud.Game.ClientState.Objects.Types.IBattleChara? CurrentTarget { get; }

    #endregion

    #region Helpers

    ThemisStatusHelper StatusHelper { get; }

    ThemisPartyHelper PartyHelper { get; }

    #endregion

    #region Training

    ITrainingService? TrainingService { get; }

    #endregion

    #region Debug

    ThemisDebugState Debug { get; }

    #endregion
}

using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.KratosCore.Helpers;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.KratosCore.Context;

public interface IKratosContext : IMeleeDpsRotationContext
{
    #region Form State

    MonkForm CurrentForm { get; }

    bool HasFormlessFist { get; }

    bool HasPerfectBalance { get; }

    int PerfectBalanceStacks { get; }

    #endregion

    #region Chakra Gauge

    /// <summary>Chakra, 0 to 5.</summary>
    int Chakra { get; }

    /// <summary>Beast Chakra slot: 0 none, 1 Opo-opo, 2 Raptor, 3 Coeurl.</summary>
    byte BeastChakra1 { get; }

    byte BeastChakra2 { get; }

    byte BeastChakra3 { get; }

    int BeastChakraCount { get; }

    bool HasLunarNadi { get; }

    bool HasSolarNadi { get; }

    bool HasBothNadi { get; }

    #endregion

    #region Buff State

    bool HasDisciplinedFist { get; }

    float DisciplinedFistRemaining { get; }

    bool HasLeadenFist { get; }

    bool HasRiddleOfFire { get; }

    float RiddleOfFireRemaining { get; }

    bool HasBrotherhood { get; }

    bool HasRiddleOfWind { get; }

    #endregion

    #region Proc State

    bool HasRaptorsFury { get; }

    bool HasCoeurlsFury { get; }

    bool HasOpooposFury { get; }

    bool HasFiresRumination { get; }

    bool HasWindsRumination { get; }

    #endregion

    #region DoT State

    bool HasDemolishOnTarget { get; }

    float DemolishRemaining { get; }

    #endregion

    #region Helpers

    KratosStatusHelper StatusHelper { get; }

    MeleeDpsPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    KratosDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    Daedalus.Services.Training.ITrainingService? TrainingService { get; }

    #endregion
}

public enum MonkForm
{
    None = 0,
    OpoOpo = 1,
    Raptor = 2,
    Coeurl = 3,
    Formless = 4
}

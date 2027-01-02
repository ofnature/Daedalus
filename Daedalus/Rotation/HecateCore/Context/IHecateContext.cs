using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.HecateCore.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.HecateCore.Context;

public interface IHecateContext : ICasterDpsRotationContext
{
    #region Element State

    bool InAstralFire { get; }

    bool InUmbralIce { get; }

    /// <summary>Positive for Astral Fire 1-3, negative for Umbral Ice 1-3.</summary>
    int ElementStacks { get; }

    /// <summary>Gauge Enochian timer in seconds, which runs the 30s Polyglot cycle.</summary>
    float ElementTimer { get; }

    /// <summary>True while <see cref="ElementTimer"/> is above 0.</summary>
    bool IsEnochianActive { get; }

    int AstralFireStacks { get; }

    int UmbralIceStacks { get; }

    #endregion

    #region Resource State

    int UmbralHearts { get; }

    int PolyglotStacks { get; }

    /// <summary>0-6, built by Fire IV and spent by Flare Star.</summary>
    int AstralSoulStacks { get; }

    bool HasParadox { get; }

    #endregion

    #region Buff State

    bool HasFirestarter { get; }

    float FirestarterRemaining { get; }

    bool HasThunderhead { get; }

    float ThunderheadRemaining { get; }

    /// <summary>Whether a Ley Lines circle exists, whether or not the player stands in it.</summary>
    bool HasLeyLines { get; }

    float LeyLinesRemaining { get; }

    /// <summary>Whether the player stands in their own Ley Lines and gets the haste.</summary>
    bool InCircleOfPower { get; }


    #endregion

    #region Target State

    bool HasThunderDoT { get; }

    float ThunderDoTRemaining { get; }

    #endregion

    #region Movement State

    /// <summary>Moving with no Swiftcast or Triplecast up.</summary>
    bool NeedsInstant { get; }

    #endregion

    #region Cooldown Tracking

    int TriplecastCharges { get; }

    bool SwiftcastReady { get; }

    bool ManafontReady { get; }

    bool AmplifierReady { get; }

    bool LeyLinesReady { get; }

    bool RetraceReady { get; }

    #endregion

    #region Helpers

    HecateStatusHelper StatusHelper { get; }

    CasterPartyHelper PartyHelper { get; }

    #endregion

    #region Debug

    HecateDebugState Debug { get; }

    #endregion

    #region Party Coordination

    IPartyCoordinationService? PartyCoordinationService { get; }

    #endregion

    #region Training

    ITrainingService? TrainingService { get; }

    #endregion
}

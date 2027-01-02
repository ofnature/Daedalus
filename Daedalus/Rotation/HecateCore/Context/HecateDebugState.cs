using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.HecateCore.Context;

public sealed class HecateDebugState : IEnemyPackDebug
{
    #region Module States

    public string PlanningState { get; set; } = string.Empty;

    public string PlannedAction { get; set; } = string.Empty;

    public string BuffState { get; set; } = string.Empty;

    public string DamageState { get; set; } = string.Empty;

    #endregion

    #region Element State

    public bool InAstralFire { get; set; }

    public bool InUmbralIce { get; set; }

    public int ElementStacks { get; set; }

    public float ElementTimer { get; set; }

    public bool IsEnochianActive { get; set; }

    #endregion

    #region Resource State

    public int CurrentMp { get; set; }

    public int MaxMp { get; set; }

    public int UmbralHearts { get; set; }

    public int PolyglotStacks { get; set; }

    public int AstralSoulStacks { get; set; }

    public bool HasParadox { get; set; }

    #endregion

    #region Buff State

    public bool HasFirestarter { get; set; }

    public float FirestarterRemaining { get; set; }

    public bool HasThunderhead { get; set; }

    public float ThunderheadRemaining { get; set; }

    public bool HasLeyLines { get; set; }

    public float LeyLinesRemaining { get; set; }

    public bool InCircleOfPower { get; set; }

    public int TriplecastStacks { get; set; }

    public bool HasSwiftcast { get; set; }

    #endregion

    #region Target State

    public bool HasThunderDoT { get; set; }

    public float ThunderDoTRemaining { get; set; }

    #endregion

    #region Cooldown State

    public int TriplecastCharges { get; set; }

    public bool ManafontReady { get; set; }

    public bool AmplifierReady { get; set; }

    public bool LeyLinesReady { get; set; }

    public bool RetraceReady { get; set; }

    #endregion

    #region Combat State

    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }

    public string CurrentTarget { get; set; } = "None";

    public string Phase { get; set; } = "None";

    #endregion
}

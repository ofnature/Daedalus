using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.TerpsichoreCore.Context;

public sealed class TerpsichoreDebugState : IEnemyPackDebug
{
    #region Module States

    public string PlanningState { get; set; } = string.Empty;

    public string PlannedAction { get; set; } = string.Empty;

    public string BuffState { get; set; } = string.Empty;

    public string DamageState { get; set; } = string.Empty;

    #endregion

    #region Gauge State

    public int Esprit { get; set; }

    public int Feathers { get; set; }

    public bool IsDancing { get; set; }

    public int StepIndex { get; set; }

    public string CurrentStep { get; set; } = "None";

    #endregion

    #region Proc State

    public bool HasSilkenSymmetry { get; set; }

    public bool HasSilkenFlow { get; set; }

    public bool HasThreefoldFanDance { get; set; }

    public bool HasFourfoldFanDance { get; set; }

    #endregion

    #region Buff State

    public bool HasFlourishingFinish { get; set; }

    public bool HasFlourishingStarfall { get; set; }

    public bool HasDevilment { get; set; }

    public float DevilmentRemaining { get; set; }

    public bool HasStandardFinish { get; set; }

    public bool HasTechnicalFinish { get; set; }

    #endregion

    #region High-Level Procs

    public bool HasLastDanceReady { get; set; }

    public bool HasFinishingMoveReady { get; set; }

    public bool HasDanceOfTheDawnReady { get; set; }

    #endregion

    #region Partner State

    public bool HasDancePartner { get; set; }

    public string DancePartner { get; set; } = "None";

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

    #endregion
}

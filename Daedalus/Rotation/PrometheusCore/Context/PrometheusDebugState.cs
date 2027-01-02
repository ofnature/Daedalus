using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.PrometheusCore.Context;

public sealed class PrometheusDebugState : IEnemyPackDebug
{
    #region Module States

    public string PlanningState { get; set; } = string.Empty;

    public string PlannedAction { get; set; } = string.Empty;

    public string BuffState { get; set; } = string.Empty;

    public string DamageState { get; set; } = string.Empty;

    #endregion

    #region Gauge State

    public int Heat { get; set; }

    public int Battery { get; set; }

    public bool IsOverheated { get; set; }

    public float OverheatRemaining { get; set; }

    public bool IsQueenActive { get; set; }

    public float QueenRemaining { get; set; }

    public int LastQueenBattery { get; set; }

    #endregion

    #region Buff State

    public bool HasReassemble { get; set; }

    public bool HasHypercharged { get; set; }

    public bool HasFullMetalMachinist { get; set; }

    public bool HasExcavatorReady { get; set; }

    #endregion

    #region Target State

    public bool HasWildfire { get; set; }

    public float WildfireRemaining { get; set; }

    public bool HasBioblaster { get; set; }

    public float BioblasterRemaining { get; set; }

    #endregion

    #region Cooldown State

    public int DrillCharges { get; set; }

    public int ReassembleCharges { get; set; }

    public int GaussRoundCharges { get; set; }

    public int RicochetCharges { get; set; }

    #endregion

    #region Combat State

    public int ComboStep { get; set; }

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

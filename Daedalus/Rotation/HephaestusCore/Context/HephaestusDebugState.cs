using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.HephaestusCore.Context;

public sealed class HephaestusDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string MitigationState { get; set; } = "";
    public string BuffState { get; set; } = "";
    public string EnmityState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    /// <summary>Non-empty while the whole rotation is paused this frame, with the reason.</summary>
    public string PauseReason { get; set; } = "";

    public int ComboStep { get; set; }
    public string LastComboAction { get; set; } = "";
    public float ComboTimeRemaining { get; set; }

    public int Cartridges { get; set; }

    public int GnashingFangStep { get; set; }
    public bool IsInGnashingFangCombo { get; set; }

    public int ReignComboStep { get; set; }
    public bool IsInReignCombo { get; set; }

    public bool IsReadyToRip { get; set; }
    public bool IsReadyToTear { get; set; }
    public bool IsReadyToGouge { get; set; }
    public bool IsReadyToBlast { get; set; }
    public bool IsReadyToBrand { get; set; }
    public bool IsReadyToReign { get; set; }

    public bool HasRoyalGuard { get; set; }

    public bool HasNoMercy { get; set; }
    public float NoMercyRemaining { get; set; }

    /// <summary>Bloodfest readiness, cooldown and action status, for the debug tab.</summary>
    public string BloodfestDiag { get; set; } = "";

    public bool HasActiveMitigation { get; set; }
    public string ActiveMitigations { get; set; } = "";
    public bool HasSuperbolide { get; set; }
    public bool HasNebula { get; set; }
    public bool HasHeartOfCorundum { get; set; }
    public bool HasCamouflage { get; set; }
    public bool HasAurora { get; set; }

    public bool HasSonicBreakDot { get; set; }
    public bool HasBowShockDot { get; set; }

    public bool IsMainTank { get; set; }
    public string CurrentTarget { get; set; } = "";

    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }
}

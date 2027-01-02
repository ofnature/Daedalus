using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.AresCore.Context;

public sealed class AresDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string MitigationState { get; set; } = "";
    public string BuffState { get; set; } = "";
    public string EnmityState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    /// <summary>Non-empty when the whole rotation is paused this frame, with the reason.</summary>
    public string PauseReason { get; set; } = "";

    public int ComboStep { get; set; }
    public string LastComboAction { get; set; } = "";
    public float ComboTimeRemaining { get; set; }

    public int BeastGauge { get; set; }

    public bool HasDefiance { get; set; }
    public bool HasSurgingTempest { get; set; }
    public float SurgingTempestRemaining { get; set; }
    public bool HasInnerRelease { get; set; }
    public int InnerReleaseStacks { get; set; }
    public bool HasNascentChaos { get; set; }
    public bool HasPrimalRendReady { get; set; }
    public bool HasPrimalRuinationReady { get; set; }
    public bool HasWrathful { get; set; }

    public bool HasActiveMitigation { get; set; }
    public string ActiveMitigations { get; set; } = "";

    /// <summary>Why Vengeance or Damnation did or did not fire this frame.</summary>
    public string VengeanceState { get; set; } = "";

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

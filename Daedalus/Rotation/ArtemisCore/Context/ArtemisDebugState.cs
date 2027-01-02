using Daedalus.Rotation.Common;

namespace Daedalus.Rotation.ArtemisCore.Context;

public sealed class ArtemisDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    public string InstinctState { get; set; } = "";

    /// <summary>Last affinity, wanted affinity and seconds left on the combo clock.</summary>
    public string InstinctChain { get; set; } = "";

    public string CaptureState { get; set; } = "";

    public string Battlehorns { get; set; } = "";

    public int ComboStep { get; set; }
    public string CurrentTarget { get; set; } = "None";

    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
}

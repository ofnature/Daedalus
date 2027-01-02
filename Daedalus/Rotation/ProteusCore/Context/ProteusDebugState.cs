namespace Daedalus.Rotation.ProteusCore.Context;

public sealed class ProteusDebugState
{
    public string PlanningState { get; set; } = "";
    public string PlannedAction { get; set; } = "";
    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";
    public string MitigationState { get; set; } = "";
    public string HealingState { get; set; } = "";

    public string MimicryState { get; set; } = "";

    /// <summary>Active mimicry buff: "Tank", "DPS", "Healer" or "".</summary>
    public string ActiveMimicry { get; set; } = "";

    /// <summary>Mimicry targets on retry cooldown after a cast failed to land.</summary>
    public string MimicryBlacklist { get; set; } = "";

    public string Role { get; set; } = "";

    public string Loadout { get; set; } = "";

    /// <summary>Multi-BLU owner election summary; "" when solo.</summary>
    public string Coordination { get; set; } = "";

    public bool HasMightyGuard { get; set; }
    public int EngagedEnemies { get; set; }
    public int AoeRangeEnemies { get; set; }
    public string CurrentTarget { get; set; } = "";
}

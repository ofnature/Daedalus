namespace Daedalus.Rotation.ThemisCore.Context;

using Daedalus.Rotation.Common;

public sealed class ThemisDebugState : IEnemyPackDebug
{
    public bool InCombat { get; set; }
    public bool CanExecuteGcd { get; set; }
    public bool CanExecuteOgcd { get; set; }
    public string GcdState { get; set; } = "";
    public float GcdRemaining { get; set; }
    public string ExecutionFlow { get; set; } = "";

    /// <summary>Why the rotation is paused this frame; empty when it is not.</summary>
    public string PauseReason { get; set; } = "";

    public string DamageState { get; set; } = "";
    public string MitigationState { get; set; } = "";
    public string BuffState { get; set; } = "";
    public string EnmityState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    public int ComboStep { get; set; }
    public string LastComboAction { get; set; } = "";
    public float ComboTimeRemaining { get; set; }

    public int OathGauge { get; set; }

    public bool HasFightOrFlight { get; set; }
    public float FightOrFlightRemaining { get; set; }
    public bool HasRequiescat { get; set; }
    public int RequiescatStacks { get; set; }
    public int SwordOathStacks { get; set; }
    public int AtonementStep { get; set; }
    public int ConfiteorStep { get; set; }

    public float GoringBladeRemaining { get; set; }

    public bool HasActiveMitigation { get; set; }
    public string ActiveMitigations { get; set; } = "";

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

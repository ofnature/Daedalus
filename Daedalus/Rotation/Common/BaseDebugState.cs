namespace Daedalus.Rotation.Common;

public abstract class BaseDebugState
{
    public string PlanningState { get; set; } = "Idle";
    public string PlannedAction { get; set; } = "None";

    /// <summary>External automation override and engage state; "" when no override is held.</summary>
    public string AutomationState { get; set; } = "";

    public float PlayerHpPercent { get; set; }
    public int PartyListCount { get; set; }
    public int PartyValidCount { get; set; }

    public string DpsState { get; set; } = "Idle";
    public string DotState { get; set; } = "Idle";
    public string TargetInfo { get; set; } = "None";
    public string AoEDpsState { get; set; } = "Idle";
    public int AoEDpsEnemyCount { get; set; }
    public int AoEDpsEngagedCount { get; set; }
    public float AoEDpsRadiusYalms { get; set; }

    public int LastHealAmount { get; set; }
    public string LastHealStats { get; set; } = "";
    public string SingleHealState { get; set; } = "Idle";
    public string AoEHealState { get; set; } = "Idle";
    public int AoEInjuredCount { get; set; }
    public uint AoESelectedSpell { get; set; }
    public string AoEStatus { get; set; } = "Idle";

    public string RaiseState { get; set; } = "Idle";
    public string RaiseTarget { get; set; } = "None";

    public string EsunaState { get; set; } = "Idle";
    public string EsunaTarget { get; set; } = "None";

    public string LucidState { get; set; } = "Idle";
    public string SurecastState { get; set; } = "Idle";

    public string DefensiveState { get; set; } = "Idle";
}

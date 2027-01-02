namespace Daedalus.Rotation.Common;

public class DebugState : BaseDebugState
{
    public int BattleNpcCount { get; set; }
    public string NpcInfo { get; set; } = "";

    public string AsylumState { get; set; } = "Idle";
    public string AsylumTarget { get; set; } = "None";
    public string ThinAirState { get; set; } = "Idle";
    public string PoMState { get; set; } = "Idle";
    public string AssizeState { get; set; } = "Idle";

    public string TemperanceState { get; set; } = "Idle";

    // Other healers map their own gauge values into the Lily fields for the debug UI.
    public int LilyCount { get; set; }
    public int BloodLilyCount { get; set; }
    public string LilyStrategy { get; set; } = "Balanced";
    public int SacredSightStacks { get; set; }
    public string MiseryState { get; set; } = "Idle";
}

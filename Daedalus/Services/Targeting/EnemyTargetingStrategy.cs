namespace Daedalus.Services.Targeting;

public enum EnemyTargetingStrategy
{
    /// <summary>Default.</summary>
    LowestHp,

    HighestHp,

    Nearest,

    TankAssist,

    /// <summary>The player's hard target; falls back to LowestHp.</summary>
    CurrentTarget,

    /// <summary>The player's focus target; falls back to LowestHp.</summary>
    FocusTarget
}

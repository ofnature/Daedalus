using Daedalus.Services.Targeting;

namespace Daedalus.Config;

/// <summary>Per-fight override of the <see cref="TargetingConfig"/> targeting fields, applied by <c>DutyConfigurationService</c>.</summary>
public sealed class RaidTargetingStrategy
{
    public bool Enabled { get; set; }

    /// <summary>Duty name captured when the override was created, so the saved list needs no lookup.</summary>
    public string DisplayName { get; set; } = string.Empty;

    public EnemyTargetingStrategy EnemyStrategy { get; set; } = EnemyTargetingStrategy.LowestHp;

    public bool RetargetUnreachableTarget { get; set; } = true;

    public bool StrictCurrentTargetStrategy { get; set; } = true;

    public bool EnableInvulnerabilityFiltering { get; set; } = true;

    public static RaidTargetingStrategy FromGlobal(TargetingConfig global) => new()
    {
        Enabled = true,
        EnemyStrategy = global.EnemyStrategy,
        RetargetUnreachableTarget = global.RetargetUnreachableTarget,
        StrictCurrentTargetStrategy = global.StrictCurrentTargetStrategy,
        EnableInvulnerabilityFiltering = global.EnableInvulnerabilityFiltering,
    };

    public void ApplyOnto(TargetingConfig target)
    {
        target.EnemyStrategy = EnemyStrategy;
        target.RetargetUnreachableTarget = RetargetUnreachableTarget;
        target.StrictCurrentTargetStrategy = StrictCurrentTargetStrategy;
        target.EnableInvulnerabilityFiltering = EnableInvulnerabilityFiltering;
    }
}

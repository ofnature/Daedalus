using Daedalus.Config;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Config;

/// <summary>
/// The Control window's "Manual Targeting" toggle: the Current Target strategy under a plainer name, with
/// a way back to whatever was selected before. Asked for 2026-12-12 to pull several open-world mobs by
/// clicking through them, which Lowest HP will not do — it stays on the weakest mob already in the fight.
/// </summary>
public class ManualTargetingToggleTests
{
    [Theory]
    [InlineData(EnemyTargetingStrategy.LowestHp)]
    [InlineData(EnemyTargetingStrategy.Nearest)]
    [InlineData(EnemyTargetingStrategy.TankAssist)]
    public void On_SelectsCurrentTarget_AndOff_ReturnsToWhatWasSelected(EnemyTargetingStrategy before)
    {
        var targeting = new TargetingConfig { EnemyStrategy = before };

        targeting.SetManualTargeting(true);
        Assert.Equal(EnemyTargetingStrategy.CurrentTarget, targeting.EnemyStrategy);

        targeting.SetManualTargeting(false);
        Assert.Equal(before, targeting.EnemyStrategy);
    }

    /// <summary>Ticking it twice must not overwrite the remembered strategy with Current Target itself.</summary>
    [Fact]
    public void On_WhenAlreadyManual_KeepsTheRememberedStrategy()
    {
        var targeting = new TargetingConfig { EnemyStrategy = EnemyTargetingStrategy.Nearest };
        targeting.SetManualTargeting(true);

        targeting.SetManualTargeting(true);
        targeting.SetManualTargeting(false);

        Assert.Equal(EnemyTargetingStrategy.Nearest, targeting.EnemyStrategy);
    }

    /// <summary>A strategy picked in Settings while manual was "on" is the user's newer choice.</summary>
    [Fact]
    public void Off_WhenTheStrategyWasChangedElsewhere_LeavesItAlone()
    {
        var targeting = new TargetingConfig { EnemyStrategy = EnemyTargetingStrategy.LowestHp };
        targeting.SetManualTargeting(true);
        targeting.EnemyStrategy = EnemyTargetingStrategy.HighestHp;

        targeting.SetManualTargeting(false);

        Assert.Equal(EnemyTargetingStrategy.HighestHp, targeting.EnemyStrategy);
    }

    /// <summary>
    /// Current Target chosen in Settings, never through the toggle: there is nothing remembered to go back
    /// to, and "off" must still leave manual targeting.
    /// </summary>
    [Fact]
    public void Off_WithNothingRemembered_FallsBackToLowestHp()
    {
        var targeting = new TargetingConfig
        {
            EnemyStrategy = EnemyTargetingStrategy.CurrentTarget,
            StrategyBeforeManual = EnemyTargetingStrategy.CurrentTarget,
        };

        targeting.SetManualTargeting(false);

        Assert.Equal(EnemyTargetingStrategy.LowestHp, targeting.EnemyStrategy);
    }

    [Fact]
    public void ManualTargeting_IsOffByDefault()
        => Assert.NotEqual(EnemyTargetingStrategy.CurrentTarget, new TargetingConfig().EnemyStrategy);
}

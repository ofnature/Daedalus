using Daedalus.Config;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

public sealed class TargetingServiceTests
{
    #region EnemyTargetingStrategy Enum Values

    [Fact]
    public void EnemyTargetingStrategy_HasExpectedValues()
    {
        Assert.Equal(0, (int)EnemyTargetingStrategy.LowestHp);
        Assert.Equal(1, (int)EnemyTargetingStrategy.HighestHp);
        Assert.Equal(2, (int)EnemyTargetingStrategy.Nearest);
        Assert.Equal(3, (int)EnemyTargetingStrategy.TankAssist);
        Assert.Equal(4, (int)EnemyTargetingStrategy.CurrentTarget);
        Assert.Equal(5, (int)EnemyTargetingStrategy.FocusTarget);
    }

    [Fact]
    public void EnemyTargetingStrategy_AllValuesAreDefined()
    {
        var values = Enum.GetValues<EnemyTargetingStrategy>();
        Assert.Equal(6, values.Length);
    }

    [Theory]
    [InlineData(EnemyTargetingStrategy.LowestHp)]
    [InlineData(EnemyTargetingStrategy.HighestHp)]
    [InlineData(EnemyTargetingStrategy.Nearest)]
    [InlineData(EnemyTargetingStrategy.TankAssist)]
    [InlineData(EnemyTargetingStrategy.CurrentTarget)]
    [InlineData(EnemyTargetingStrategy.FocusTarget)]
    public void EnemyTargetingStrategy_AllValues_AreCastable(EnemyTargetingStrategy strategy)
    {
        Assert.True(Enum.IsDefined(strategy));
    }

    #endregion

    #region TargetingConfig Default Values

    [Fact]
    public void TargetingConfig_DefaultStrategy_IsLowestHp()
    {
        var config = new TargetingConfig();

        Assert.Equal(EnemyTargetingStrategy.LowestHp, config.EnemyStrategy);
    }

    [Fact]
    public void TargetingConfig_DefaultTankAssistFallback_IsTrue()
    {
        var config = new TargetingConfig();

        Assert.True(config.UseTankAssistFallback);
    }

    [Fact]
    public void TargetingConfig_DefaultCacheTtl_Is100Ms()
    {
        var config = new TargetingConfig();

        Assert.Equal(100, config.TargetCacheTtlMs);
    }

    #endregion

    #region Strategy Description Coverage

    [Theory]
    [InlineData(EnemyTargetingStrategy.LowestHp, "lowest")]
    [InlineData(EnemyTargetingStrategy.HighestHp, "highest")]
    [InlineData(EnemyTargetingStrategy.Nearest, "nearest")]
    [InlineData(EnemyTargetingStrategy.TankAssist, "tank")]
    [InlineData(EnemyTargetingStrategy.CurrentTarget, "current")]
    [InlineData(EnemyTargetingStrategy.FocusTarget, "focus")]
    public void EnemyTargetingStrategy_Names_AreDescriptive(EnemyTargetingStrategy strategy, string expectedSubstring)
    {
        var name = strategy.ToString().ToLowerInvariant();
        Assert.Contains(expectedSubstring, name);
    }

    #endregion

    #region Fallback Strategy Tests

    [Fact]
    public void TargetingConfig_TankAssistWithFallback_DefaultConfiguration()
    {
        var config = new TargetingConfig
        {
            EnemyStrategy = EnemyTargetingStrategy.TankAssist,
            UseTankAssistFallback = true
        };

        Assert.Equal(EnemyTargetingStrategy.TankAssist, config.EnemyStrategy);
        Assert.True(config.UseTankAssistFallback);
    }

    [Fact]
    public void TargetingConfig_TankAssistWithoutFallback_Configuration()
    {
        var config = new TargetingConfig
        {
            EnemyStrategy = EnemyTargetingStrategy.TankAssist,
            UseTankAssistFallback = false
        };

        Assert.Equal(EnemyTargetingStrategy.TankAssist, config.EnemyStrategy);
        Assert.False(config.UseTankAssistFallback);
    }

    #endregion

    #region Cache Configuration Tests

    [Theory]
    [InlineData(50)]
    [InlineData(100)]
    [InlineData(200)]
    [InlineData(500)]
    public void TargetingConfig_CacheTtl_AcceptsVariousValues(int ttlMs)
    {
        var config = new TargetingConfig { TargetCacheTtlMs = ttlMs };

        Assert.Equal(ttlMs, config.TargetCacheTtlMs);
    }

    [Fact]
    public void TargetingConfig_CacheTtl_ZeroDisablesCache()
    {
        var config = new TargetingConfig { TargetCacheTtlMs = 0 };

        Assert.Equal(0, config.TargetCacheTtlMs);
    }

    #endregion
}

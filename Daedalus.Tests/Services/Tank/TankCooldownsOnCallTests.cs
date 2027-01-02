using Daedalus.Config;
using Daedalus.Services.Combat;
using Daedalus.Services.Tank;
using Xunit;

namespace Daedalus.Tests.Services.Tank;

// The flag is one static: these tests run alone so that no other test reads it while it is set.
[CollectionDefinition("TankCooldownsOnCall", DisableParallelization = true)]
public class TankCooldownsOnCallCollection;

[Collection("TankCooldownsOnCall")]
public class TankCooldownsOnCallTests
{
    private static TankCooldownService Service() => new(new TankConfig
    {
        EnableMitigation = true,
        MitigationThreshold = 0.70f,
        UseRampartOnCooldown = true,
    });

    private static void OnCall(System.Action body)
    {
        var before = FightTankbusterHint.CooldownsOnCall;
        try
        {
            FightTankbusterHint.CooldownsOnCall = true;
            body();
        }
        finally
        {
            FightTankbusterHint.CooldownsOnCall = before;
        }
    }

    [Fact]
    public void Off_call_low_health_spends_the_cooldowns_as_before()
    {
        Assert.False(FightTankbusterHint.CooldownsOnCall);
        Assert.True(Service().ShouldUseMitigation(0.5f, 0f, false));
        Assert.True(Service().ShouldUseMajorCooldown(0.3f, 0f));
    }

    [Theory]
    [InlineData(0.5f, 0f)]
    [InlineData(0.05f, 0f)]
    [InlineData(0.8f, 900f)]
    public void On_call_the_ninety_second_cooldown_is_not_spent_on_damage_taken(float hp, float rate)
        => OnCall(() => Assert.False(Service().ShouldUseMitigation(hp, rate, false)));

    [Theory]
    [InlineData(0.3f, 0f)]
    [InlineData(0.9f, 2000f)]
    [InlineData(0.9f, 300f)] // "on cooldown while taking damage"
    public void On_call_the_long_cooldown_is_not_spent_on_damage_taken(float hp, float rate)
        => OnCall(() => Assert.False(Service().ShouldUseMajorCooldown(hp, rate)));
}

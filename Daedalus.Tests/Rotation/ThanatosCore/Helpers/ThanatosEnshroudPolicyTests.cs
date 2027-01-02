using Daedalus.Rotation.ThanatosCore.Helpers;
using Daedalus.Services.Content;
using Xunit;

namespace Daedalus.Tests.Rotation.ThanatosCore.Helpers;

public sealed class ThanatosEnshroudPolicyTests
{
    [Fact]
    public void SkipsInDungeon_WhenHealthiestTargetBelowThreshold()
    {
        Assert.True(ThanatosEnshroudPolicy.ShouldSkipForLowHp(EffectiveDutyProfile.Dungeon, 0.03f, 5f));
    }

    [Fact]
    public void DoesNotSkipInDungeon_WhenAHealthyTargetExists()
    {
        // The argument is the healthiest enemy's HP, so one healthy mob keeps the gate open.
        Assert.False(ThanatosEnshroudPolicy.ShouldSkipForLowHp(EffectiveDutyProfile.Dungeon, 0.80f, 5f));
    }

    [Fact]
    public void AppliesInOpenWorld()
    {
        Assert.True(ThanatosEnshroudPolicy.ShouldSkipForLowHp(EffectiveDutyProfile.None, 0.02f, 5f));
    }

    [Theory]
    [InlineData(EffectiveDutyProfile.Trial)]
    [InlineData(EffectiveDutyProfile.Raid)]
    [InlineData(EffectiveDutyProfile.HighEndRaid)]
    public void NeverGatesInBossContent(EffectiveDutyProfile profile)
    {
        Assert.False(ThanatosEnshroudPolicy.ShouldSkipForLowHp(profile, 0.01f, 5f));
    }

    [Fact]
    public void ThresholdZeroDisablesGate()
    {
        Assert.False(ThanatosEnshroudPolicy.ShouldSkipForLowHp(EffectiveDutyProfile.Dungeon, 0.01f, 0f));
    }
}

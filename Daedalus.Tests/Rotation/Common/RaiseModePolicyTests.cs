using Daedalus.Config;
using Daedalus.Rotation.Common.Modules;
using Xunit;

namespace Daedalus.Tests.Rotation.Common;

/// <summary>
/// Raise priority sets the hardcast decision in time-to-raise: a Swiftcast raise lands when Swiftcast is
/// ready, a hardcast in 8 seconds.
/// </summary>
public sealed class RaiseModePolicyTests
{
    [Fact]
    public void RaiseFirst_WaitsOnlyWhenSwiftcastIsTheFasterPath()
    {
        Assert.Equal(RaiseModePolicy.HardcastSeconds,
            RaiseModePolicy.SwiftcastWaitThresholdSeconds(RaiseExecutionMode.RaiseFirst));
    }

    // Balanced accepts up to 2s of extra wait to stay free to heal.
    [Fact]
    public void Balanced_KeepsTheTenSecondWindow()
    {
        Assert.Equal(10f, RaiseModePolicy.SwiftcastWaitThresholdSeconds(RaiseExecutionMode.Balanced));
    }

    [Fact]
    public void HealFirst_NeverHardcastsInCombat()
    {
        Assert.Equal(float.PositiveInfinity,
            RaiseModePolicy.SwiftcastWaitThresholdSeconds(RaiseExecutionMode.HealFirst));
    }

    [Fact]
    public void TheModesActuallyDiffer()
    {
        var raiseFirst = RaiseModePolicy.SwiftcastWaitThresholdSeconds(RaiseExecutionMode.RaiseFirst);
        var balanced = RaiseModePolicy.SwiftcastWaitThresholdSeconds(RaiseExecutionMode.Balanced);
        var healFirst = RaiseModePolicy.SwiftcastWaitThresholdSeconds(RaiseExecutionMode.HealFirst);

        Assert.True(raiseFirst < balanced);
        Assert.True(balanced < healFirst);
    }
}

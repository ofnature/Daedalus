using Daedalus.Config;
using Xunit;

namespace Daedalus.Tests.Services.Positional.Navigation;

/// <summary>Ariadne and vnavmesh both take over movement, so Daedalus and Minerva must drive the same one.</summary>
public class NavmeshPluginChoiceTests
{
    // Auto follows Minerva's order: Ariadne when loaded.
    [Fact]
    public void AutoPrefersAriadne() => Assert.Equal("Ariadne", NavmeshPluginChoice.Resolve(NavmeshPlugin.Auto, ariadneLoaded: true));

    [Fact]
    public void AutoFallsBackToVnavmesh() => Assert.Equal("vnavmesh", NavmeshPluginChoice.Resolve(NavmeshPlugin.Auto, ariadneLoaded: false));

    // A named plugin is used even when absent; movement reports unavailable.
    [Fact]
    public void ANamedPluginIsNeverSwapped()
    {
        Assert.Equal("Ariadne", NavmeshPluginChoice.Resolve(NavmeshPlugin.Ariadne, ariadneLoaded: false));
        Assert.Equal("vnavmesh", NavmeshPluginChoice.Resolve(NavmeshPlugin.Vnavmesh, ariadneLoaded: true));
    }

    [Fact]
    public void TheDefaultIsAuto() => Assert.Equal(NavmeshPlugin.Auto, new NavConfig().NavmeshPlugin);

    // A start of long.MinValue would overflow the difference negative and the check would never run.
    [Theory]
    [InlineData(0L)]
    [InlineData(1_000_000_000L)]
    [InlineData(long.MaxValue)]
    public void TheFirstAriadneCheckAlwaysRuns(long now)
        => Assert.True(Daedalus.Services.Positional.Navigation.VNavService.AriadneCheckDue(now, lastChecked: null));

    [Fact]
    public void TheAriadneCheckRunsAgainAfterASecond()
    {
        Assert.False(Daedalus.Services.Positional.Navigation.VNavService.AriadneCheckDue(5_500, lastChecked: 5_000));
        Assert.True(Daedalus.Services.Positional.Navigation.VNavService.AriadneCheckDue(6_000, lastChecked: 5_000));
    }
}

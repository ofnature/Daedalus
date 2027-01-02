using Daedalus.Config;
using Xunit;

namespace Daedalus.Tests.Rotation.NyxCore.Modules;

// Weaving Shadowstride as filler darts the tank around the pack, so it is opt-in.
public sealed class NyxShadowstrideToggleTests
{
    [Fact]
    public void AutoShadowstride_DefaultsOff()
    {
        Assert.False(new TankConfig().AutoShadowstride);
    }

    [Fact]
    public void EnableShadowstride_StaysOn_ForGapClose()
    {
        Assert.True(new TankConfig().EnableShadowstride);
    }
}

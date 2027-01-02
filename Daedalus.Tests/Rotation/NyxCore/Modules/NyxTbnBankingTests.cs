using Daedalus.Rotation.NyxCore.Modules;
using Xunit;

namespace Daedalus.Tests.Rotation.NyxCore.Modules;

// A broken TBN shield grants Dark Arts, a free Edge/Flood.
public sealed class NyxTbnBankingTests
{
    [Fact]
    public void Banks_WhenTankingWithSpareMp()
    {
        Assert.True(MitigationModule.ShouldBankTbn(enabled: true, hasDarkArts: false, damageRate: 1200f, currentMp: 7000));
    }

    [Fact]
    public void DoesNotBank_WhenNotTakingDamage()
    {
        // Without incoming damage the shield does not break and the 3000 MP is wasted.
        Assert.False(MitigationModule.ShouldBankTbn(enabled: true, hasDarkArts: false, damageRate: 0f, currentMp: 9000));
    }

    [Fact]
    public void DoesNotBank_WhenDarkArtsAlreadyBanked()
    {
        // Dark Arts does not stack.
        Assert.False(MitigationModule.ShouldBankTbn(enabled: true, hasDarkArts: true, damageRate: 1200f, currentMp: 9000));
    }

    [Fact]
    public void DoesNotBank_BelowMpFloor()
    {
        Assert.False(MitigationModule.ShouldBankTbn(enabled: true, hasDarkArts: false, damageRate: 1200f, currentMp: 5000));
    }

    [Fact]
    public void DoesNotBank_WhenDisabled()
    {
        Assert.False(MitigationModule.ShouldBankTbn(enabled: false, hasDarkArts: false, damageRate: 1200f, currentMp: 9000));
    }
}

using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Rotation.NyxCore.Modules;

// Ids from XIVAPI: Salted Earth 3639 (Lv52), Salt and Darkness 25755 (Lv86).
public sealed class NyxSaltedEarthIdTests
{
    [Fact]
    public void SaltedEarth_HasCorrectActionId()
    {
        Assert.Equal(3639u, DRKActions.SaltedEarth.ActionId);
    }

    [Fact]
    public void SaltAndDarkness_HasCorrectActionId()
    {
        Assert.Equal(25755u, DRKActions.SaltAndDarkness.ActionId);
    }
}

using Daedalus.Data;

namespace Daedalus.Tests.Data;

public class SCHSeraphismStatusTests
{
    [Fact]
    public void Seraphism_AppliesTheSeraphismStatus()
    {
        Assert.Equal(SCHActions.SeraphismStatusId, SCHActions.Seraphism.AppliedStatusId);
    }
}

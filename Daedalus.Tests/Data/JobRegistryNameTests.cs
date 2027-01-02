using Daedalus.Data;

namespace Daedalus.Tests.Data;

public class JobRegistryNameTests
{
    [Fact]
    public void Beastmaster_HasAName()
    {
        Assert.Equal("Beastmaster", JobRegistry.GetJobName(JobRegistry.Beastmaster));
    }

    [Fact]
    public void BlueMage_HasAName()
    {
        Assert.Equal("Blue Mage", JobRegistry.GetJobName(JobRegistry.BlueMage));
    }

    [Fact]
    public void UnknownJob_IsUnknown()
    {
        Assert.Equal("Unknown", JobRegistry.GetJobName(999));
    }
}

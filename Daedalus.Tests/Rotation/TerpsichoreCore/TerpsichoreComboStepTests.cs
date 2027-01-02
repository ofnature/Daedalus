using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.TerpsichoreCore;

public class TerpsichoreComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(15989u, 0f, 0)]     // Cascade, timer expired
    [InlineData(15989u, 30f, 1)]    // Cascade
    [InlineData(15993u, 30f, 1)]    // Windmill
    [InlineData(99999u, 30f, 0)]
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Terpsichore.ComputeComboStep(comboAction, comboTimer));
    }
}

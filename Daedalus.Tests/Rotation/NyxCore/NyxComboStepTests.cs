using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.NyxCore;

public class NyxComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(3617u, 0f, 0)]     // Hard Slash, timer expired
    [InlineData(3617u, 30f, 1)]    // Hard Slash
    [InlineData(3623u, 30f, 2)]    // Syphon Strike
    [InlineData(3621u, 30f, 1)]    // Unleash
    [InlineData(99999u, 30f, 0)]
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Nyx.ComputeComboStep(comboAction, comboTimer));
    }
}

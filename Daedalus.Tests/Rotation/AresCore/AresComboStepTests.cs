using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.AresCore;

public class AresComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]       // No combo
    [InlineData(31u, 0f, 0)]       // Heavy Swing - timer expired
    [InlineData(31u, 30f, 1)]      // Heavy Swing
    [InlineData(37u, 30f, 2)]      // Maim
    [InlineData(41u, 30f, 1)]      // Overpower (AoE)
    [InlineData(99999u, 30f, 0)]   // Unknown action
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Ares.ComputeComboStep(comboAction, comboTimer));
    }
}

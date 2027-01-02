using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.KratosCore;

// Monk forms come from statuses, not a combo chain, so the step is always 0.
public class KratosComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(0u, 0f, 0)]
    [InlineData(53u, 30f, 0)]      // Bootshine
    [InlineData(56u, 30f, 0)]      // True Strike
    [InlineData(99999u, 30f, 0)]
    public void ComputeComboStep_AlwaysReturnsZero(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Kratos.ComputeComboStep(comboAction, comboTimer));
    }
}

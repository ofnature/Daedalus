using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.CalliopeCore;

/// <summary>
/// Bard has no combo, so ComputeComboStep always returns 0.
/// </summary>
public class CalliopeComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(0u, 0f, 0)]
    [InlineData(97u, 30f, 0)]      // Heavy Shot - still 0
    [InlineData(99999u, 30f, 0)]   // Unknown action - still 0
    public void ComputeComboStep_AlwaysReturnsZero(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Calliope.ComputeComboStep(comboAction, comboTimer));
    }
}

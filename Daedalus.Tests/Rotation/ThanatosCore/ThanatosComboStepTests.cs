using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.ThanatosCore;

public class ThanatosComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(24373u, 0f, 0)]     // Slice, timer expired
    [InlineData(24373u, 30f, 1)]    // Slice
    [InlineData(24374u, 30f, 2)]    // Waxing Slice
    [InlineData(24376u, 30f, 1)]    // Spinning Scythe
    [InlineData(99999u, 30f, 0)]    // unknown action
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Thanatos.ComputeComboStep(comboAction, comboTimer));
    }
}

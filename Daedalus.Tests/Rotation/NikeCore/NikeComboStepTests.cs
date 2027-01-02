using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.NikeCore;

public class NikeComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(7477u, 0f, 0)]      // Hakaze, timer expired
    [InlineData(7477u, 30f, 1)]     // Hakaze
    [InlineData(36963u, 30f, 1)]    // Gyofu, replaces Hakaze at Lv92
    [InlineData(7478u, 30f, 2)]     // Jinpu
    [InlineData(7479u, 30f, 2)]     // Shifu
    [InlineData(7483u, 30f, 1)]     // Fuga
    [InlineData(25780u, 30f, 1)]    // Fuko
    [InlineData(99999u, 30f, 0)]
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Nike.ComputeComboStep(comboAction, comboTimer));
    }
}

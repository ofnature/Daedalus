using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.HermesCore;

public class HermesComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(2240u, 0f, 0)]     // Spinning Edge, timer expired
    [InlineData(2240u, 30f, 1)]    // Spinning Edge
    [InlineData(2242u, 30f, 2)]    // Gust Slash
    [InlineData(2254u, 30f, 1)]    // Death Blossom
    [InlineData(16488u, 30f, 2)]   // Hakke Mujinsatsu
    [InlineData(99999u, 30f, 0)]
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Hermes.ComputeComboStep(comboAction, comboTimer));
    }
}

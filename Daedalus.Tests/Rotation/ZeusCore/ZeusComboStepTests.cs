using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.ZeusCore;

public class ZeusComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(75u, 0f, 0)]        // True Thrust, timer expired
    [InlineData(75u, 30f, 1)]       // True Thrust
    [InlineData(16479u, 30f, 1)]    // Raiden Thrust
    [InlineData(25770u, 30f, 1)]    // Draconian Fury
    [InlineData(78u, 30f, 2)]       // Vorpal Thrust
    [InlineData(87u, 30f, 2)]       // Disembowel
    [InlineData(84u, 30f, 3)]       // Full Thrust
    [InlineData(25771u, 30f, 3)]    // Heavens' Thrust
    [InlineData(88u, 30f, 3)]       // Chaos Thrust
    [InlineData(25772u, 30f, 3)]    // Chaotic Spring
    [InlineData(86u, 30f, 1)]       // Doom Spike
    [InlineData(7397u, 30f, 2)]     // Sonic Thrust
    [InlineData(16477u, 30f, 3)]    // Coerthan Torment
    [InlineData(99999u, 30f, 0)]    // unknown action
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Zeus.ComputeComboStep(comboAction, comboTimer));
    }
}

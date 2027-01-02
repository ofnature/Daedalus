using Daedalus.Rotation;
using Daedalus.Services.Positional;
using Xunit;

namespace Daedalus.Tests.Rotation.ZeusCore;

/// <summary>
/// Chaotic Spring and Wheeling Thrust are rear, Fang and Claw is flank; Drakesbane, Heavens' Thrust
/// and Spiral Blow have none. Each step must list both the base and the upgraded id.
/// </summary>
public class ZeusNextPositionalTests
{
    [Theory]
    [InlineData(87u)]     // Disembowel, Chaotic Spring next
    [InlineData(36955u)]  // Spiral Blow (Lv96 upgrade), Chaotic Spring next
    [InlineData(88u)]     // Chaos Thrust, Wheeling Thrust next
    [InlineData(25772u)]  // Chaotic Spring (Lv86 upgrade), Wheeling Thrust next
    public void RearAnticipated_AfterDisembowelAndChaosSteps(uint lastComboAction)
    {
        Assert.Equal(PositionalType.Rear, Zeus.ComputeNextPositional(lastComboAction));
    }

    [Theory]
    [InlineData(84u)]     // Full Thrust, Fang and Claw next
    [InlineData(25771u)]  // Heavens' Thrust, Fang and Claw next
    public void FlankAnticipated_AfterFullThrustStep(uint lastComboAction)
    {
        Assert.Equal(PositionalType.Flank, Zeus.ComputeNextPositional(lastComboAction));
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(75u)]     // True Thrust
    [InlineData(16479u)]  // Raiden Thrust
    [InlineData(78u)]     // Vorpal Thrust
    [InlineData(3554u)]   // Fang and Claw
    [InlineData(3556u)]   // Wheeling Thrust
    public void NoPositional_ForNonPositionalNextSteps(uint lastComboAction)
    {
        Assert.Null(Zeus.ComputeNextPositional(lastComboAction));
    }
}

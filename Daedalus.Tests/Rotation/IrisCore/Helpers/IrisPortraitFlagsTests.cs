using Daedalus.Services;
using Xunit;

namespace Daedalus.Tests.Rotation.IrisCore.Helpers;

// Gauge CreatureFlags bits (ClientStructs JobGaugeEnums.CreatureFlags): Pom 1, Wings 2, Claw 4,
// Moogle portrait 16, Madeen portrait 32.
public class IrisPortraitFlagsTests
{
    [Theory]
    [InlineData(19)] // Pom + Wings + Mog portrait
    [InlineData(23)] // Pom + Wings + Claw + Mog portrait
    [InlineData(16)]
    public void MogOnly(byte flags)
    {
        Assert.True(SafeGameAccess.IsPctMogPortraitFlagSet(flags));
        Assert.False(SafeGameAccess.IsPctMadeenPortraitFlagSet(flags));
    }

    [Theory]
    [InlineData(32)]
    [InlineData(33)] // Madeen portrait + Pom
    public void MadeenOnly(byte flags)
    {
        Assert.False(SafeGameAccess.IsPctMogPortraitFlagSet(flags));
        Assert.True(SafeGameAccess.IsPctMadeenPortraitFlagSet(flags));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)] // Pom + Wings
    [InlineData(7)] // Pom + Wings + Claw
    public void Neither(byte flags)
    {
        Assert.False(SafeGameAccess.IsPctMogPortraitFlagSet(flags));
        Assert.False(SafeGameAccess.IsPctMadeenPortraitFlagSet(flags));
    }
}

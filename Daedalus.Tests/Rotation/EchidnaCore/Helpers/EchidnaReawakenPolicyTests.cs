using Daedalus.Rotation.EchidnaCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.EchidnaCore.Helpers;

/// <summary>
/// Hunter's Instinct and Swiftscaled must cover the burst. Noxious Gnash is per target and not a factor.
/// </summary>
public sealed class EchidnaReawakenPolicyTests
{
    [Fact]
    public void BuffsReady_WhenBothSelfBuffsComfortablyRemain()
    {
        Assert.True(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: true, huntersInstinctRemaining: 20f,
            hasSwiftscaled: true, swiftscaledRemaining: 20f));
    }

    [Fact]
    public void Blocks_WhenHuntersInstinctMissing()
    {
        Assert.False(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: false, huntersInstinctRemaining: 0f,
            hasSwiftscaled: true, swiftscaledRemaining: 20f));
    }

    [Fact]
    public void Blocks_WhenHuntersInstinctTooShort()
    {
        Assert.False(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: true, huntersInstinctRemaining: 5f,
            hasSwiftscaled: true, swiftscaledRemaining: 20f));
    }

    [Fact]
    public void Blocks_WhenSwiftscaledMissing()
    {
        Assert.False(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: true, huntersInstinctRemaining: 20f,
            hasSwiftscaled: false, swiftscaledRemaining: 0f));
    }

    [Fact]
    public void Blocks_WhenSwiftscaledTooShort()
    {
        Assert.False(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: true, huntersInstinctRemaining: 20f,
            hasSwiftscaled: true, swiftscaledRemaining: 9.9f));
    }

    [Fact]
    public void AllowsAtExactThreshold()
    {
        Assert.True(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: true, huntersInstinctRemaining: EchidnaReawakenPolicy.MinBuffSeconds,
            hasSwiftscaled: true, swiftscaledRemaining: EchidnaReawakenPolicy.MinBuffSeconds));
    }

    [Fact]
    public void NoxiousGnashIsNotAFactor_SelfBuffsAloneDecide()
    {
        // The policy has no Noxious Gnash input, so a target swap cannot block the burst.
        Assert.True(EchidnaReawakenPolicy.BuffsReadyForReawaken(
            hasHuntersInstinct: true, huntersInstinctRemaining: 15f,
            hasSwiftscaled: true, swiftscaledRemaining: 15f));
    }
}

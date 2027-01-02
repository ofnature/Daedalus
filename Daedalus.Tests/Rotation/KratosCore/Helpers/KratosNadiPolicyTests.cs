using Daedalus.Rotation.KratosCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.KratosCore.Helpers;

// Each Perfect Balance builds the missing nadi, so both are held for Phantom Rush.
public sealed class KratosNadiPolicyTests
{
    [Fact]
    public void NoNadi_BuildsSolarFirst()
    {
        // No nadi: build Solar (3 different forms) first.
        Assert.True(KratosNadiPolicy.ShouldBuildSolar(hasLunarNadi: false, hasSolarNadi: false));
    }

    [Fact]
    public void LunarOnly_BuildsSolar()
    {
        Assert.True(KratosNadiPolicy.ShouldBuildSolar(hasLunarNadi: true, hasSolarNadi: false));
    }

    [Fact]
    public void SolarOnly_BuildsLunar()
    {
        Assert.False(KratosNadiPolicy.ShouldBuildSolar(hasLunarNadi: false, hasSolarNadi: true));
    }

    [Fact]
    public void BothNadi_BuildsLunarPattern_ForPhantomRush()
    {
        // Both: 3 Opo, since Phantom Rush ignores the pattern and Opo has the highest potency.
        Assert.False(KratosNadiPolicy.ShouldBuildSolar(hasLunarNadi: true, hasSolarNadi: true));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    public void Solar_FillsOneOfEachForm_InOrder(bool lunar, bool solar)
    {
        // Empty slots → Opo first.
        Assert.Equal(MnkPbForm.OpoOpo, KratosNadiPolicy.NextForm(lunar, solar, false, false, false));
        // Opo filled → Raptor next.
        Assert.Equal(MnkPbForm.Raptor, KratosNadiPolicy.NextForm(lunar, solar, true, false, false));
        // Opo + Raptor filled → Coeurl last.
        Assert.Equal(MnkPbForm.Coeurl, KratosNadiPolicy.NextForm(lunar, solar, true, true, false));
    }

    [Fact]
    public void Lunar_AlwaysOpo_RegardlessOfSlots()
    {
        // Solar only: Lunar is 3 Opo whatever slots are filled.
        Assert.Equal(MnkPbForm.OpoOpo, KratosNadiPolicy.NextForm(false, true, false, false, false));
        Assert.Equal(MnkPbForm.OpoOpo, KratosNadiPolicy.NextForm(false, true, true, false, false));
        Assert.Equal(MnkPbForm.OpoOpo, KratosNadiPolicy.NextForm(false, true, true, true, false));
    }

    [Fact]
    public void BothNadi_AlwaysOpo()
    {
        Assert.Equal(MnkPbForm.OpoOpo, KratosNadiPolicy.NextForm(true, true, true, false, false));
    }
}

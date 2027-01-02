using Daedalus.Rotation.AsclepiusCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.AsclepiusCore;

/// <summary>
/// Inferring Kardion onto the tank is a last resort for a tank whose statuses cannot be read.
/// </summary>
public sealed class KardionInferenceTests
{
    [Fact]
    public void CanInfer_IsFalseWhenTheTankStatusesAreReadable()
    {
        Assert.False(AsclepiusStatusHelper.CanInferKardionOnTank(
            playerHasKardia: true,
            coSagePresent: false,
            tankStatusesReadable: true,
            anotherAllyBearsKardion: false));
    }

    [Fact]
    public void CanInfer_IsTrueOnlyForAnUnreadableTank()
    {
        Assert.True(AsclepiusStatusHelper.CanInferKardionOnTank(
            playerHasKardia: true,
            coSagePresent: false,
            tankStatusesReadable: false,
            anotherAllyBearsKardion: false));
    }

    [Fact]
    public void CanInfer_IsFalseWhenAnotherAllyCarriesKardion()
    {
        Assert.False(AsclepiusStatusHelper.CanInferKardionOnTank(
            playerHasKardia: true,
            coSagePresent: false,
            tankStatusesReadable: false,
            anotherAllyBearsKardion: true));
    }

    // Another Sage's Kardion on the tank says nothing about ours.
    [Fact]
    public void CanInfer_IsFalseWithACoSage()
    {
        Assert.False(AsclepiusStatusHelper.CanInferKardionOnTank(
            playerHasKardia: true,
            coSagePresent: true,
            tankStatusesReadable: false,
            anotherAllyBearsKardion: false));
    }

    [Fact]
    public void CanInfer_IsFalseWithoutKardiaAtAll()
    {
        Assert.False(AsclepiusStatusHelper.CanInferKardionOnTank(
            playerHasKardia: false,
            coSagePresent: false,
            tankStatusesReadable: false,
            anotherAllyBearsKardion: false));
    }
}

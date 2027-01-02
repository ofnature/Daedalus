using Daedalus.Services.Debug;
using Xunit;

namespace Daedalus.Tests.Services.Debug;

/// <summary>Tells a raise from a release by the distance moved, then reports the elapsed time.</summary>
public sealed class DeathReleaseWatchTests
{
    /// <summary>A raise leaves you exactly where you fell.</summary>
    [Theory]
    [InlineData(0f)]
    [InlineData(2f)]
    [InlineData(29.9f)]
    public void Classify_TreatsStayingPutAsARaise(float moved)
    {
        Assert.Equal(RevivalKind.Raised, DeathReleaseWatch.Classify(moved));
    }

    /// <summary>A release relocates you to a spawn point.</summary>
    [Theory]
    [InlineData(30.1f)]
    [InlineData(250f)]
    [InlineData(4000f)]
    public void Classify_TreatsRelocationAsARelease(float moved)
    {
        Assert.Equal(RevivalKind.Released, DeathReleaseWatch.Classify(moved));
    }

    /// <summary>Distance decides, since a slow raise and a fast release can take the same time.</summary>
    [Fact]
    public void Classify_UsesTheDocumentedBoundary()
    {
        Assert.Equal(RevivalKind.Raised, DeathReleaseWatch.Classify(DeathReleaseWatch.ReleaseDistanceYalms));
        Assert.Equal(RevivalKind.Released, DeathReleaseWatch.Classify(DeathReleaseWatch.ReleaseDistanceYalms + 0.1f));
    }
}

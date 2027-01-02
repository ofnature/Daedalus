using Daedalus.Rotation.Common.Modules;
using Xunit;

namespace Daedalus.Tests.Rotation.Common;

/// <summary>
/// The raise finder filters by spell range, so an out-of-range corpse must be described apart from no target.
/// </summary>
public sealed class RaiseTargetDescriptionTests
{
    private static string Describe(float? nearest, float range, bool blocked = false)
        => RaiseTargetDescription.Describe(nearest, range, blocked);

    [Fact]
    public void NobodyDead_StillReadsAsNoTarget()
    {
        Assert.Equal("No target", Describe(null, 30f));
    }

    [Fact]
    public void CorpseBeyondRange_SaysSoAndGivesTheDistance()
    {
        var description = Describe(240f, 30f);

        Assert.Contains("240y", description);
        Assert.Contains("out of 30y raise range", description);
    }

    // In range but not returned means something else rejected it, such as a pending Raise or the alliance gate.
    [Fact]
    public void CorpseInRange_DoesNotClaimARangeProblem()
    {
        Assert.Equal("No target", Describe(12f, 30f));
        Assert.Equal("No target", Describe(30f, 30f));
    }

    // Occult content can forbid ordinary raises (statuses 4262/4263); that block is reported first.
    [Fact]
    public void ResurrectionBlocked_OutranksEveryOtherExplanation()
    {
        var adjacent = Describe(2f, 30f, blocked: true);
        var distant = Describe(500f, 30f, blocked: true);
        var nobody = Describe(null, 30f, blocked: true);

        Assert.Contains("Resurrection blocked", adjacent);
        Assert.Equal(adjacent, distant);
        Assert.Equal(adjacent, nobody);
    }

    [Fact]
    public void NotBlocked_KeepsTheOrdinaryExplanations()
    {
        Assert.Equal("No target", Describe(null, 30f, blocked: false));
        Assert.Contains("out of 30y raise range", Describe(200f, 30f, blocked: false));
    }
}

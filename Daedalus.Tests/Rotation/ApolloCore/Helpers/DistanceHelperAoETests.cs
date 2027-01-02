using System.Numerics;
using Daedalus.Rotation.ApolloCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.ApolloCore.Helpers;

/// <summary>
/// A target-circle AoE reaches the action radius from the anchor's centre; only the candidate's hitbox widens the ring.
/// </summary>
public class DistanceHelperAoETests
{
    [Fact]
    public void IsWithinTargetCircleAoE_CandidateInsideRadiusPlusOwnHitbox_ReturnsTrue()
    {
        // 5y radius + 4y candidate hitbox = 9y ring; candidate at 8.5y is hit.
        Assert.True(DistanceHelper.IsWithinTargetCircleAoE(
            Vector3.Zero, new Vector3(8.5f, 0, 0), radius: 5f, candidateHitboxRadius: 4f));
    }

    [Fact]
    public void IsWithinTargetCircleAoE_AnchorHitboxDoesNotExtendCircle_ReturnsFalse()
    {
        // Two mobs 10y apart with 4y hitboxes: the game reaches 5 + 4 = 9y, not 5 + 4 + 4.
        Assert.False(DistanceHelper.IsWithinTargetCircleAoE(
            Vector3.Zero, new Vector3(10f, 0, 0), radius: 5f, candidateHitboxRadius: 4f));
    }

    [Fact]
    public void IsWithinTargetCircleAoE_ExactBoundary_ReturnsTrue()
    {
        Assert.True(DistanceHelper.IsWithinTargetCircleAoE(
            Vector3.Zero, new Vector3(9f, 0, 0), radius: 5f, candidateHitboxRadius: 4f));
    }

    [Fact]
    public void IsWithinTargetCircleAoE_ZeroHitbox_UsesPureRadius()
    {
        Assert.True(DistanceHelper.IsWithinTargetCircleAoE(
            Vector3.Zero, new Vector3(5f, 0, 0), radius: 5f, candidateHitboxRadius: 0f));
        Assert.False(DistanceHelper.IsWithinTargetCircleAoE(
            Vector3.Zero, new Vector3(5.1f, 0, 0), radius: 5f, candidateHitboxRadius: 0f));
    }
}

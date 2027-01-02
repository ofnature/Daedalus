using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>
/// When the followed enemy cannot be hit but another one can, the hard target moves. A boss part
/// in range but behind a floor (Shinryu) is unreachable.
/// </summary>
public class UnreachableRetargetTests
{
    [Fact]
    public void Writes_the_hard_target_even_when_the_strategy_already_found_one()
    {
        // The strategy found the reachable part, so the hard target still has to be rewritten.
        Assert.True(CombatRetargetPolicy.ShouldWriteReachableHardTarget(
            heldTargetUnreachable: true,
            haveReachableCandidate: true,
            candidateIsAlreadyHardTarget: false));
    }

    [Fact]
    public void Does_nothing_when_the_held_target_is_fine()
    {
        Assert.False(CombatRetargetPolicy.ShouldWriteReachableHardTarget(
            heldTargetUnreachable: false,
            haveReachableCandidate: true,
            candidateIsAlreadyHardTarget: false));
    }

    [Fact]
    public void Does_nothing_when_there_is_nowhere_to_switch()
    {
        // With no alternative the target is kept and movement has to solve it.
        Assert.False(CombatRetargetPolicy.ShouldWriteReachableHardTarget(
            heldTargetUnreachable: true,
            haveReachableCandidate: false,
            candidateIsAlreadyHardTarget: false));
    }

    [Fact]
    public void Never_rewrites_the_target_it_already_holds()
    {
        // Writing the same id again would re-arm the manual control grace every frame.
        Assert.False(CombatRetargetPolicy.ShouldWriteReachableHardTarget(
            heldTargetUnreachable: true,
            haveReachableCandidate: true,
            candidateIsAlreadyHardTarget: true));
    }

    [Fact]
    public void Sustained_unreachability_is_still_required_before_acting()
    {
        // The grace window keeps a flickering line-of-sight raycast from bouncing the target.
        Assert.False(CombatRetargetPolicy.ShouldRetargetUnreachable(
            featureEnabled: true,
            playerInCombat: true,
            heldTargetIsLivingEnemy: true,
            heldTargetInRange: false,
            gracePassed: false,
            hasReachableAlternative: true));

        Assert.True(CombatRetargetPolicy.ShouldRetargetUnreachable(
            featureEnabled: true,
            playerInCombat: true,
            heldTargetIsLivingEnemy: true,
            heldTargetInRange: false,
            gracePassed: true,
            hasReachableAlternative: true));
    }

    [Fact]
    public void The_feature_toggle_still_wins()
    {
        Assert.False(CombatRetargetPolicy.ShouldRetargetUnreachable(
            featureEnabled: false,
            playerInCombat: true,
            heldTargetIsLivingEnemy: true,
            heldTargetInRange: false,
            gracePassed: true,
            hasReachableAlternative: true));
    }
}

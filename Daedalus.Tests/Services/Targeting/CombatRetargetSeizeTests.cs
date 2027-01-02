using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>
/// The auto-retarget recovers from a dead target and never takes the target from a player holding
/// something else.
/// </summary>
public class CombatRetargetSeizeTests
{
    /// <summary>Defaults to the recovery case: the enemy died and nothing else is held.</summary>
    private static bool Seize(
        bool scenario = true,
        bool validEnemy = false,
        bool nonEnemy = false,
        bool grace = false)
        => CombatRetargetPolicy.ShouldSeizeHardTarget(scenario, validEnemy, nonEnemy, grace);

    [Fact]
    public void Seizes_when_the_enemy_died_and_nothing_else_is_held()
    {
        Assert.True(Seize());
    }

    [Fact]
    public void Never_seizes_an_ally_target()
    {
        // A party member is not an IBattleNpc, so the damage code calls it invalid.
        Assert.False(Seize(nonEnemy: true));
    }

    [Fact]
    public void Never_seizes_right_after_the_player_changed_target()
    {
        // Controller cycling and mouse clicks both land here via ManualControlGrace.
        Assert.False(Seize(grace: true));
    }

    [Fact]
    public void Leaves_a_valid_enemy_target_alone()
    {
        Assert.False(Seize(validEnemy: true));
    }

    [Fact]
    public void Does_nothing_outside_the_retarget_scenario()
    {
        // Not in combat, or the target is fine, or there is nothing else to hit.
        Assert.False(Seize(scenario: false));
        Assert.False(Seize(scenario: false, nonEnemy: true));
        Assert.False(Seize(scenario: false, grace: true));
    }

    [Fact]
    public void Player_intent_wins_over_every_combination()
    {
        foreach (var validEnemy in new[] { true, false })
        {
            Assert.False(Seize(validEnemy: validEnemy, nonEnemy: true));
            Assert.False(Seize(validEnemy: validEnemy, grace: true));
            Assert.False(Seize(validEnemy: validEnemy, nonEnemy: true, grace: true));
        }
    }

    [Fact]
    public void Recovery_resumes_once_the_grace_expires_and_the_ally_is_dropped()
    {
        Assert.True(Seize(nonEnemy: false, grace: false));
    }
}

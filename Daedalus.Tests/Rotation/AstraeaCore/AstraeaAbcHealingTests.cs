using Daedalus.Config;
using Daedalus.Rotation.AstraeaCore.Modules.Healing;
using Xunit;

namespace Daedalus.Tests.Rotation.AstraeaCore;

/// <summary>
/// oGCD heals come before GCD heals (RSR thresholds: ability 70/75%, spell 65%).
/// </summary>
public class AstraeaAbcHealingTests
{
    [Fact]
    public void SingleTarget_FreeHealFiresBeforeTheGcdHeal()
    {
        var c = new AstrologianConfig();
        Assert.True(c.EssentialDignitySpareChargeThreshold > c.AspectedBeneficThreshold);
        Assert.True(c.AspectedBeneficThreshold > c.BeneficIIThreshold);
        Assert.True(c.BeneficIIThreshold > c.BeneficThreshold);
    }

    [Fact]
    public void Group_FreeHealsFireBeforeHelios()
    {
        var c = new AstrologianConfig();
        Assert.True(c.CelestialOppositionThreshold > c.AoEHealThreshold);
        Assert.True(c.LadyOfCrownsThreshold > c.AoEHealThreshold);
        Assert.True(c.EarthlyStarDetonateThreshold > c.AoEHealThreshold);
    }

    // Below Lv78 there is one charge, so the spare-charge threshold applies.
    [Theory]
    [InlineData(1u, 1u, 0.70f)] // level 71: the only charge
    [InlineData(2u, 2u, 0.70f)] // a spare charge
    [InlineData(1u, 2u, 0.60f)] // the last of two, banked
    public void EssentialDignityThreshold(uint current, uint max, float expected)
        => Assert.Equal(expected, EssentialDignityHandler.ThresholdFor(current, max, spare: 0.70f, last: 0.60f));

    [Fact]
    public void Migration_MovesTheOldDefaults()
    {
        var c = new AstrologianConfig
        {
            AspectedBeneficThreshold = 0.75f,
            AoEHealThreshold = 0.70f,
            EarthlyStarDetonateThreshold = 0.65f,
            LadyOfCrownsThreshold = 0.60f,
        };

        Assert.True(c.MigrateToOgcdFirstHealDefaults());
        Assert.Equal(0.65f, c.AspectedBeneficThreshold);
        Assert.Equal(0.65f, c.AoEHealThreshold);
        Assert.Equal(0.75f, c.EarthlyStarDetonateThreshold);
        Assert.Equal(0.75f, c.LadyOfCrownsThreshold);
    }

    [Fact]
    public void Migration_KeepsWhatThePlayerChose()
    {
        var c = new AstrologianConfig { AspectedBeneficThreshold = 0.80f, AoEHealThreshold = 0.55f };
        c.MigrateToOgcdFirstHealDefaults();
        Assert.Equal(0.80f, c.AspectedBeneficThreshold);
        Assert.Equal(0.55f, c.AoEHealThreshold);
    }

    [Fact]
    public void Migration_OfFreshDefaultsChangesNothing() => Assert.False(new AstrologianConfig().MigrateToOgcdFirstHealDefaults());

    [Theory]
    [InlineData(true, true, 3, float.MaxValue, true)]  // no estimate yet (pull start, a boss): place
    [InlineData(true, true, 1, 45f, true)]             // a boss with 45 s left
    [InlineData(true, true, 3, 12f, true)]             // a pack that outlives the 10 s maturing
    [InlineData(true, true, 3, 6f, false)]             // a pack about to die: keep the cooldown
    [InlineData(true, false, 3, 45f, false)]           // out of combat
    [InlineData(true, true, 0, 45f, false)]            // nothing to hit
    [InlineData(false, true, 3, 45f, false)]           // setting off: reactive only
    public void EarthlyStarOnCooldown(bool enabled, bool inCombat, int engaged, float ttk, bool place)
        => Assert.Equal(place, EarthlyStarPlacementHandler.PlaceOnCooldown(enabled, inCombat, engaged, ttk));

    // Tank at 85% and three others near 60%: average 68%.
    [Fact]
    public void TwoLowMembersGetAGroupHealEvenWithTheTankFull()
        => Assert.True(AoEHealingHandler.ShouldGroupHeal(avgHp: 0.68f, threshold: 0.65f, injured: 4, lowMembers: 2, minTargets: 2));

    [Fact]
    public void OneLowMemberIsASingleHeal()
        => Assert.False(AoEHealingHandler.ShouldGroupHeal(avgHp: 0.80f, threshold: 0.65f, injured: 3, lowMembers: 1, minTargets: 2));

    [Fact]
    public void ALowAverageStillCounts()
        => Assert.True(AoEHealingHandler.ShouldGroupHeal(avgHp: 0.60f, threshold: 0.65f, injured: 2, lowMembers: 1, minTargets: 2));
}

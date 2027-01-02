using Daedalus.Services.Combat;
using Xunit;

namespace Daedalus.Tests.Services.Combat;

public class FightTankbusterHintTests
{
    [Theory]
    [InlineData(1.5f)]
    [InlineData(3f)]
    [InlineData(4f)]
    public void A_timeline_buster_in_its_window_is_acted_on(float seconds)
        => Assert.Equal(seconds, FightTankbusterHint.Pick(seconds, float.MaxValue, false));

    [Theory]
    [InlineData(1.4f)]
    [InlineData(4.1f)]
    public void A_timeline_buster_outside_its_window_is_not(float seconds)
        => Assert.Null(FightTankbusterHint.Pick(seconds, float.MaxValue, false));

    [Theory]
    [InlineData(1f)]
    [InlineData(4.5f)]
    [InlineData(6f)]
    public void With_no_timeline_the_engines_buster_is_acted_on(float seconds)
        => Assert.Equal(seconds, FightTankbusterHint.Pick(null, seconds, false));

    [Theory]
    [InlineData(0.5f)]
    [InlineData(6.1f)]
    [InlineData(float.MaxValue)]
    [InlineData(float.NaN)]
    public void The_engines_buster_outside_its_window_is_not(float seconds)
        => Assert.Null(FightTankbusterHint.Pick(null, seconds, false));

    [Fact]
    public void The_timeline_comes_first()
        => Assert.Equal(2f, FightTankbusterHint.Pick(2f, 5f, false));

    [Fact]
    public void A_timeline_buster_too_far_off_leaves_the_engines()
        => Assert.Equal(5f, FightTankbusterHint.Pick(9f, 5f, false));

    [Fact]
    public void The_engines_buster_waits_while_the_invulnerability_is_due()
    {
        Assert.Null(FightTankbusterHint.Pick(null, 3f, true));
        Assert.Equal(3f, FightTankbusterHint.Pick(3f, 3f, true));
    }

    [Fact]
    public void The_call_is_the_engines_when_only_the_engine_has_one()
    {
        Assert.True(FightTankbusterHint.IsEnginesCall(null, 4f, false));
        Assert.True(FightTankbusterHint.IsEnginesCall(9f, 4f, false));
    }

    [Fact]
    public void The_call_is_not_the_engines_when_the_timeline_answers_or_nothing_is_due()
    {
        Assert.False(FightTankbusterHint.IsEnginesCall(2f, 4f, false));
        Assert.False(FightTankbusterHint.IsEnginesCall(null, float.MaxValue, false));
        Assert.False(FightTankbusterHint.IsEnginesCall(null, 4f, true));
    }

    [Theory]
    [InlineData(float.NaN)]
    [InlineData(-1f)]
    public void The_engines_none_is_stored_as_no_hit(float fromEngine)
        => Assert.Equal(float.MaxValue, FightTankbusterHint.FromEngine(fromEngine));

    [Fact]
    public void A_real_answer_is_kept()
        => Assert.Equal(4.2f, FightTankbusterHint.FromEngine(4.2f));
}

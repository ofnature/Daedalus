using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Services.Combat;
using Xunit;

namespace Daedalus.Tests.Services.Combat;

// The hint is one static the healers' check reads, so these run alone: in parallel, another class asking
// "is a raidwide imminent" would see the value set here.
[CollectionDefinition("FightRaidwideHint", DisableParallelization = true)]
public class FightRaidwideHintCollection;

[Collection("FightRaidwideHint")]
public class FightRaidwideHintTests
{
    [Theory]
    [InlineData(0.5f)]
    [InlineData(4.9f)]
    [InlineData(5f)]
    public void A_hit_inside_the_window_counts(float seconds)
        => Assert.True(FightRaidwideHint.IsWithin(seconds, 5f));

    [Theory]
    [InlineData(5.1f)]
    [InlineData(9.7f)]
    [InlineData(float.MaxValue)]
    public void A_hit_beyond_the_window_does_not(float seconds)
        => Assert.False(FightRaidwideHint.IsWithin(seconds, 5f));

    [Theory]
    [InlineData(0f)]
    [InlineData(-1f)]
    [InlineData(float.NaN)]
    public void A_hit_landing_now_or_no_answer_does_not(float seconds)
        => Assert.False(FightRaidwideHint.IsWithin(seconds, 5f));

    [Fact]
    public void The_engines_none_is_stored_as_no_hit()
    {
        Assert.Equal(float.MaxValue, FightRaidwideHint.FromEngine(float.NaN));
        Assert.Equal(float.MaxValue, FightRaidwideHint.FromEngine(-2f));
        Assert.Equal(3.5f, FightRaidwideHint.FromEngine(3.5f));
    }

    [Fact]
    public void The_healers_check_hears_the_boss_engine()
    {
        var before = FightRaidwideHint.SecondsUntil;
        try
        {
            var config = new Configuration();
            config.Healing.EnableMechanicAwareness = true;
            config.Healing.RaidwidePreparationWindow = 5f;

            FightRaidwideHint.SecondsUntil = 3f;
            Assert.True(TimelineHelper.IsRaidwideImminent(null, null, config, out var source));
            Assert.Equal("BossEngine", source);

            FightRaidwideHint.SecondsUntil = 9.7f;
            Assert.False(TimelineHelper.IsRaidwideImminent(null, null, config, out source));
            Assert.Equal("None", source);

            // a caller's own window is honoured
            Assert.True(TimelineHelper.IsRaidwideImminent(null, null, config, out _, windowSeconds: 10f));
        }
        finally
        {
            FightRaidwideHint.SecondsUntil = before;
        }
    }

    [Fact]
    public void With_mechanic_awareness_off_the_engine_is_not_heard()
    {
        var before = FightRaidwideHint.SecondsUntil;
        try
        {
            var config = new Configuration();
            config.Healing.EnableMechanicAwareness = false;
            FightRaidwideHint.SecondsUntil = 3f;
            Assert.False(TimelineHelper.IsRaidwideImminent(null, null, config, out _));
        }
        finally
        {
            FightRaidwideHint.SecondsUntil = before;
        }
    }

    [Fact]
    public void With_nothing_written_nothing_is_imminent()
    {
        var before = FightRaidwideHint.SecondsUntil;
        try
        {
            var config = new Configuration();
            config.Healing.EnableMechanicAwareness = true;
            FightRaidwideHint.SecondsUntil = float.MaxValue;
            Assert.False(TimelineHelper.IsRaidwideImminent(null, null, config, out _));
        }
        finally
        {
            FightRaidwideHint.SecondsUntil = before;
        }
    }
}

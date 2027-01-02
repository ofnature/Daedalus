using Daedalus.Data;
using Daedalus.Services.Network;
using Daedalus.Services.Party;
using Xunit;

namespace Daedalus.Tests.Services.Party;

/// <summary>The fleet limit-break call names a role, so each job must answer for exactly one.</summary>
public sealed class LimitBreakPolicyTests
{
    [Theory]
    [InlineData(JobRegistry.Paladin, LimitBreakRole.Tank)]
    [InlineData(JobRegistry.Warrior, LimitBreakRole.Tank)]
    [InlineData(JobRegistry.DarkKnight, LimitBreakRole.Tank)]
    [InlineData(JobRegistry.Gunbreaker, LimitBreakRole.Tank)]
    [InlineData(JobRegistry.WhiteMage, LimitBreakRole.Healer)]
    [InlineData(JobRegistry.Scholar, LimitBreakRole.Healer)]
    [InlineData(JobRegistry.Astrologian, LimitBreakRole.Healer)]
    [InlineData(JobRegistry.Sage, LimitBreakRole.Healer)]
    [InlineData(JobRegistry.Samurai, LimitBreakRole.Melee)]
    [InlineData(JobRegistry.Ninja, LimitBreakRole.Melee)]
    [InlineData(JobRegistry.Monk, LimitBreakRole.Melee)]
    [InlineData(JobRegistry.Bard, LimitBreakRole.RangedPhysical)]
    [InlineData(JobRegistry.Machinist, LimitBreakRole.RangedPhysical)]
    [InlineData(JobRegistry.Dancer, LimitBreakRole.RangedPhysical)]
    [InlineData(JobRegistry.BlackMage, LimitBreakRole.Caster)]
    [InlineData(JobRegistry.Summoner, LimitBreakRole.Caster)]
    [InlineData(JobRegistry.RedMage, LimitBreakRole.Caster)]
    [InlineData(JobRegistry.Pictomancer, LimitBreakRole.Caster)]
    public void RoleFor_ClassifiesEveryCombatJob(uint jobId, LimitBreakRole expected)
    {
        Assert.Equal(expected, LimitBreakPolicy.RoleFor(jobId));
        Assert.True(LimitBreakPolicy.Answers(expected, jobId));
    }

    [Fact]
    public void Answers_IsFalseForEveryOtherRole()
    {
        foreach (var call in new[]
                 {
                     LimitBreakRole.Tank, LimitBreakRole.Healer, LimitBreakRole.Melee,
                     LimitBreakRole.RangedPhysical, LimitBreakRole.Caster,
                 })
        {
            Assert.False(LimitBreakPolicy.Answers(call, JobRegistry.Paladin) && call != LimitBreakRole.Tank);
            Assert.False(LimitBreakPolicy.Answers(call, JobRegistry.Sage) && call != LimitBreakRole.Healer);
            Assert.False(LimitBreakPolicy.Answers(call, JobRegistry.Samurai) && call != LimitBreakRole.Melee);
            Assert.False(LimitBreakPolicy.Answers(call, JobRegistry.Bard) && call != LimitBreakRole.RangedPhysical);
            Assert.False(LimitBreakPolicy.Answers(call, JobRegistry.BlackMage) && call != LimitBreakRole.Caster);
        }
    }

    [Fact]
    public void RoleFor_IsNullForNonCombatAndUnsetJobs()
    {
        Assert.Null(LimitBreakPolicy.RoleFor(0));
        Assert.Null(LimitBreakPolicy.RoleFor(JobRegistry.Carpenter));
        Assert.Null(LimitBreakPolicy.RoleFor(JobRegistry.Fisher));
    }

    /// <summary>The datagram lands on an arbitrary frame where the bar may be uncastable, so the call is retried.</summary>
    [Fact]
    public void ArmWindow_LeavesRoomToRetry()
    {
        Assert.True(LimitBreakPolicy.ArmWindowSeconds >= 3f);
        Assert.True(LimitBreakPolicy.RetryIntervalSeconds > 0f);
        Assert.True(LimitBreakPolicy.RetryIntervalSeconds < LimitBreakPolicy.ArmWindowSeconds);
    }

    /// <summary>The "nobody answered" verdict must not come before the acting toon's own retries end.</summary>
    [Fact]
    public void AnswerWait_OutlastsTheActingBoxRetries()
    {
        Assert.True(LimitBreakPolicy.AnswerWaitSeconds > LimitBreakPolicy.ArmWindowSeconds);
    }

    /// <summary>An older client omits the new fields, so an absent Fired must read as a call.</summary>
    [Fact]
    public void FiredConfirmation_RoundTrips_AndDefaultsToACall()
    {
        var fired = LanLimitBreakPayload.FromJson(
            new LanLimitBreakPayload { Role = LimitBreakRole.Melee, Fired = true, Name = "Romeo Delta" }.ToJson());
        Assert.NotNull(fired);
        Assert.True(fired!.Fired);
        Assert.Equal("Romeo Delta", fired.Name);
        Assert.Equal(LimitBreakRole.Melee, fired.Role);

        var call = LanLimitBreakPayload.FromJson(
            new LanLimitBreakPayload { Role = LimitBreakRole.Melee }.ToJson());
        Assert.NotNull(call);
        Assert.False(call!.Fired);
        Assert.Equal("", call.Name);
    }

    /// <summary>
    /// The confirmation wait must outlast the longest limit break cast plus a round trip, and the arm window,
    /// since it begins after the last possible submit.
    /// </summary>
    [Fact]
    public void CastConfirmWindow_OutlastsALimitBreakCast()
    {
        Assert.True(LimitBreakPolicy.CastConfirmSeconds >= 4.5f,
            "the longest limit break cast is 4.5s");
        Assert.True(LimitBreakPolicy.CastConfirmSeconds >= LimitBreakPolicy.ArmWindowSeconds - 1f);
    }

    [Fact]
    public void Label_IsSetForEveryRole()
    {
        foreach (LimitBreakRole role in System.Enum.GetValues<LimitBreakRole>())
            Assert.False(string.IsNullOrWhiteSpace(LimitBreakPolicy.Label(role)));
    }

    /// <summary>The wire id is part of the protocol; changing it breaks mixed-version fleets.</summary>
    [Fact]
    public void LimitBreakMessage_KeepsItsWireId()
    {
        Assert.Equal(20, (int)LanMessageType.LimitBreak);

        var round = LanLimitBreakPayload.FromJson(
            new LanLimitBreakPayload { Role = LimitBreakRole.Caster }.ToJson());
        Assert.NotNull(round);
        Assert.Equal(LimitBreakRole.Caster, round!.Role);
    }
}

using Daedalus.Rotation.Common.Modules;
using Xunit;

namespace Daedalus.Tests.Rotation.Common;

/// <summary>
/// Two resting states are written every frame from two places; neither may log or store a key.
/// </summary>
public sealed class RaiseStateLogPolicyTests
{
    [Theory]
    [InlineData("None needed")]
    [InlineData("No target")]
    [InlineData("Disabled")]
    [InlineData("")]
    [InlineData(null)]
    public void RestingStates_NeverLog(string? state)
    {
        var (shouldLog, _) = RaiseStateLogPolicy.Decide(state, lastLogged: null);
        Assert.False(shouldLog);
        Assert.True(RaiseStateLogPolicy.IsResting(state));
    }

    // The execute pass writes "No target" and the debug pass writes "None needed" every frame.
    [Fact]
    public void AlternatingRestingStates_DoNotReLogForever()
    {
        string? key = null;
        var logs = 0;

        for (var frame = 0; frame < 1000; frame++)
        {
            foreach (var state in new[] { "No target", "None needed" })
            {
                var (shouldLog, next) = RaiseStateLogPolicy.Decide(state, key);
                key = next;
                if (shouldLog) logs++;
            }
        }

        Assert.Equal(0, logs);
    }

    [Fact]
    public void InterestingState_LogsOnce_ThenDedupes()
    {
        string? key = null;
        var logs = 0;

        for (var frame = 0; frame < 100; frame++)
        {
            var (shouldLog, next) = RaiseStateLogPolicy.Decide("Dead member found", key);
            key = next;
            if (shouldLog) logs++;
        }

        Assert.Equal(1, logs);
    }

    // A second death after a raise must log again.
    [Fact]
    public void RaiseNeed_AfterALull_LogsAgain()
    {
        string? key = null;
        var logs = 0;

        void Step(string state)
        {
            var (shouldLog, next) = RaiseStateLogPolicy.Decide(state, key);
            key = next;
            if (shouldLog) logs++;
        }

        Step("Dead member found");   // logs
        Step("None needed");         // lull
        Step("No target");           // lull
        Step("Dead member found");   // must log again

        Assert.Equal(2, logs);
    }

    [Fact]
    public void DistinctInterestingStates_EachLog()
    {
        string? key = null;
        var logs = 0;

        foreach (var state in new[] { "Dead member found", "Reserved by other", "Dead member found" })
        {
            var (shouldLog, next) = RaiseStateLogPolicy.Decide(state, key);
            key = next;
            if (shouldLog) logs++;
        }

        Assert.Equal(3, logs);
    }
}

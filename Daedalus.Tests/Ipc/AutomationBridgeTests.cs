using Daedalus.Ipc;
using Xunit;

namespace Daedalus.Tests.Ipc;

public class AutomationBridgeTests
{
    [Fact]
    public void Observe_IdleFromStart_NoAction()
    {
        var tracker = new AutomationOverrideTracker();
        Assert.Equal(AutomationOverrideTracker.OverrideAction.None, tracker.Observe(false));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.None, tracker.Observe(false));
    }

    [Fact]
    public void Observe_Busy_AssertsEveryPoll()
    {
        // Level-triggered on: if something else cleared the override mid-task, the next poll sets it again.
        var tracker = new AutomationOverrideTracker();
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Assert, tracker.Observe(true));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Assert, tracker.Observe(true));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Assert, tracker.Observe(true));
    }

    [Fact]
    public void Observe_BusyToIdle_ClearsExactlyOnce()
    {
        // Edge-triggered off: clear once when the task ends, so an idle Henchman leaves Questionable's override alone.
        var tracker = new AutomationOverrideTracker();
        tracker.Observe(true);
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Clear, tracker.Observe(false));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.None, tracker.Observe(false));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.None, tracker.Observe(false));
    }

    [Fact]
    public void Observe_BusyIdleBusy_ReassertsAfterRestart()
    {
        var tracker = new AutomationOverrideTracker();
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Assert, tracker.Observe(true));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Clear, tracker.Observe(false));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Assert, tracker.Observe(true));
        Assert.Equal(AutomationOverrideTracker.OverrideAction.Clear, tracker.Observe(false));
    }
}

/// <summary>
/// Kill loops pull one fresh mob at a time: everything aggroed is cleared, then a brief calm pause before the next
/// fresh pull. Aggroed mobs are never delayed.
/// </summary>
public class FreshPullSettleGateTests
{
    [Fact]
    public void FreshPull_AllowedImmediately_WhenNeverInCombat()
    {
        // The bridge just started out of combat: the first pull is instant.
        var gate = new QuestionableIpc.FreshPullSettleGate();
        Assert.True(gate.CanFreshPull());
    }

    [Fact]
    public void FreshPull_Blocked_UntilSettleWindowElapses()
    {
        var now = new DateTime(2026, 7, 20, 12, 0, 0, DateTimeKind.Utc);
        var gate = new QuestionableIpc.FreshPullSettleGate { UtcNow = () => now };

        gate.ReportCombatContact(); // last mob of the pull just died

        now = now.AddSeconds(1);
        Assert.False(gate.CanFreshPull()); // next poll: still settling

        now = now.AddSeconds(1.5);
        Assert.False(gate.CanFreshPull()); // 2.5s: still settling

        now = now.AddSeconds(0.6);
        Assert.True(gate.CanFreshPull()); // 3.1s of calm: next deliberate pull allowed
    }

    [Fact]
    public void FreshPull_WindowRestarts_OnNewCombatContact()
    {
        // A wanderer aggroed during the pause resets the calm clock.
        var now = new DateTime(2026, 7, 20, 12, 0, 0, DateTimeKind.Utc);
        var gate = new QuestionableIpc.FreshPullSettleGate { UtcNow = () => now };

        gate.ReportCombatContact();
        now = now.AddSeconds(2);
        gate.ReportCombatContact();
        now = now.AddSeconds(2);
        Assert.False(gate.CanFreshPull());
        now = now.AddSeconds(1.1);
        Assert.True(gate.CanFreshPull());
    }
}

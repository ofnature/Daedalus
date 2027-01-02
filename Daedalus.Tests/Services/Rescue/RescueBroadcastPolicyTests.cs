using Daedalus.Services.Rescue;
using Xunit;

namespace Daedalus.Tests.Services.Rescue;

/// <summary>
/// Sender-side gates. The toon asks for help only when it is still unsafe inside the panic window.
/// </summary>
public sealed class RescueBroadcastPolicyTests
{
    /// <summary>A situation that fires; each test breaks one gate.</summary>
    private static RescueBroadcastSituation Firing() => new(
        BroadcastEnabled: true,
        SelfAlive: true,
        InCombat: true,
        BossModAvailable: true,
        PositionSafe: false,
        UnsafeStreakFrames: RescueBroadcastPolicy.MinUnsafeSamples,
        ActivationInSeconds: 1.5f,
        DashActive: false);

    [Fact]
    public void StillUnsafeInsideThePanicWindow_Broadcasts()
    {
        var (broadcast, reason) = RescueBroadcastPolicy.Decide(Firing());

        Assert.True(broadcast, reason);
    }

    [Fact]
    public void SafePosition_NeverBroadcasts_EvenWithActivationImminent()
    {
        // An assigned tower is not forbidden to its soaker, so its own hints read safe.
        var s = Firing() with { PositionSafe = true, ActivationInSeconds = 0.5f };

        var (broadcast, reason) = RescueBroadcastPolicy.Decide(s);

        Assert.False(broadcast);
        Assert.Equal("position safe", reason);
    }

    [Fact]
    public void UnsafeButTimeRemains_Holds()
    {
        var s = Firing() with { ActivationInSeconds = RescueBroadcastPolicy.PanicSeconds + 0.1f };

        var (broadcast, reason) = RescueBroadcastPolicy.Decide(s);

        Assert.False(broadcast);
        Assert.Contains("still time", reason);
    }

    [Fact]
    public void SingleUnsafeFrame_IsDebounced()
    {
        var s = Firing() with { UnsafeStreakFrames = RescueBroadcastPolicy.MinUnsafeSamples - 1 };

        var (broadcast, reason) = RescueBroadcastPolicy.Decide(s);

        Assert.False(broadcast);
        Assert.Contains("debouncing", reason);
    }

    [Theory]
    [InlineData("disabled")]
    [InlineData("dead")]
    [InlineData("ooc")]
    [InlineData("nobmr")]
    [InlineData("dash")]
    public void EachStructuralGate_Holds(string gate)
    {
        var s = gate switch
        {
            "disabled" => Firing() with { BroadcastEnabled = false },
            "dead" => Firing() with { SelfAlive = false },
            "ooc" => Firing() with { InCombat = false },
            "nobmr" => Firing() with { BossModAvailable = false },
            _ => Firing() with { DashActive = true },
        };

        Assert.False(RescueBroadcastPolicy.Decide(s).Broadcast);
    }

    [Fact]
    public void PanicWindow_ExceedsTheEndToEndBudget()
    {
        // Signal to pull takes about 150 to 400 ms, and the healer's abort floor sits inside the panic window.
        Assert.True(RescueBroadcastPolicy.PanicSeconds > RescuePolicy.AbortSeconds + 0.4f);
        Assert.True(RescuePolicy.RequestTtlSeconds > RescueBroadcastPolicy.RebroadcastIntervalSeconds * 2,
            "one dropped datagram must not expire a live danger");
    }
}

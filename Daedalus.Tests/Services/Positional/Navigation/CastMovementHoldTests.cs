using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Services.Positional.Navigation;

/// <summary>Hold movement only when nothing dangerous lands before the cast completes.</summary>
public class CastHoldRulesTests
{
    [Fact]
    public void Holds_WhenNothingDangerousInbound()
    {
        Assert.True(CastHoldRules.ShouldHold(
            castRemainingSeconds: 3.5f,
            nextDamageInSeconds: 30f,
            forbiddenZoneActivationInSeconds: 25f,
            forbiddenZonesCount: 2));
    }

    [Fact]
    public void Releases_WhenDamageLandsInsideCastWindow()
    {
        Assert.False(CastHoldRules.ShouldHold(
            castRemainingSeconds: 3.5f,
            nextDamageInSeconds: 3f,
            forbiddenZoneActivationInSeconds: float.MaxValue,
            forbiddenZonesCount: 0));
    }

    [Fact]
    public void Releases_WhenZoneActivatesInsideCastWindow()
    {
        Assert.False(CastHoldRules.ShouldHold(
            castRemainingSeconds: 2f,
            nextDamageInSeconds: float.MaxValue,
            forbiddenZoneActivationInSeconds: 1.5f,
            forbiddenZonesCount: 1));
    }

    [Fact]
    public void Releases_WhenZoneAlreadyLive()
    {
        // Activation 0 means the zone is live.
        Assert.False(CastHoldRules.ShouldHold(
            castRemainingSeconds: 1f,
            nextDamageInSeconds: float.MaxValue,
            forbiddenZoneActivationInSeconds: 0f,
            forbiddenZonesCount: 1));
    }

    [Fact]
    public void Holds_WhenNoBmrData()
    {
        // No BMR hints: MaxValue sentinels and zero zones.
        Assert.True(CastHoldRules.ShouldHold(
            castRemainingSeconds: 4f,
            nextDamageInSeconds: float.MaxValue,
            forbiddenZoneActivationInSeconds: float.MaxValue,
            forbiddenZonesCount: 0));
    }

    [Fact]
    public void BufferExtendsTheWindow()
    {
        // Cast 3.5s with a 1.5s reaction buffer: damage at 4.6s releases, at 5.2s holds.
        Assert.False(CastHoldRules.ShouldHold(3.5f, 4.6f, float.MaxValue, 0));
        Assert.True(CastHoldRules.ShouldHold(3.5f, 5.2f, float.MaxValue, 0));
    }
}

public class CastMovementHoldServiceTests
{
    private readonly Mock<IBossModSafetyService> _bossMod = new();
    private readonly Mock<IObjectTable> _objectTable = new();
    private readonly Mock<IPlayerCharacter> _player;
    private readonly Configuration _config = new();
    private readonly List<bool> _pauseCalls = new();
    private readonly CastMovementHoldService _service;
    private DateTime _now = new(2026, 7, 20, 12, 0, 0, DateTimeKind.Utc);

    public CastMovementHoldServiceTests()
    {
        _bossMod.Setup(x => x.IsAvailable).Returns(true);
        _bossMod.Setup(x => x.NextDamageInSeconds).Returns(float.MaxValue);
        _bossMod.Setup(x => x.ForbiddenZoneActivationInSeconds).Returns(float.MaxValue);
        _bossMod.Setup(x => x.ForbiddenZonesCount).Returns(0);

        _player = MockBuilders.CreateMockPlayerCharacter();
        _objectTable.Setup(x => x.LocalPlayer).Returns(_player.Object);

        _service = new CastMovementHoldService(
            new Mock<IDalamudPluginInterface>().Object,
            _config,
            _bossMod.Object,
            _objectTable.Object,
            new Mock<IPluginLog>().Object)
        {
            UtcNow = () => _now,
            PauseInvokerOverride = paused => _pauseCalls.Add(paused),
        };
    }

    private void SetCasting(bool casting, float total = 3.5f, float progress = 0.5f)
    {
        _player.Setup(x => x.IsCasting).Returns(casting);
        _player.Setup(x => x.TotalCastTime).Returns(total);
        _player.Setup(x => x.CurrentCastTime).Returns(progress);
    }

    // Every sequence starts with the startup stale-hold clear (a lone false): BMR saves ForbidMovement in its
    // config, so a hold left by a crash survives a reload.

    [Fact]
    public void StartupStaleHoldClear_ReleasesOnce_ThenNeverAgain()
    {
        _service.Update();
        _service.Update();
        Assert.Equal(new[] { false }, _pauseCalls);
    }

    [Fact]
    public void PausesOncePerCast_ReleasesOnCastEnd()
    {
        SetCasting(true);
        _service.Update();
        _service.Update(); // still casting, so no second IPC call
        Assert.Equal(new[] { false, true }, _pauseCalls);

        SetCasting(false);
        _service.Update();
        Assert.Equal(new[] { false, true, false }, _pauseCalls);
    }

    [Fact]
    public void ReleasesImmediately_WhenDangerAppearsMidCast()
    {
        SetCasting(true);
        _service.Update();
        Assert.Equal(new[] { false, true }, _pauseCalls);

        _bossMod.Setup(x => x.NextDamageInSeconds).Returns(1f);
        _service.Update();
        Assert.Equal(new[] { false, true, false }, _pauseCalls); // dodging wins; the cast dies
    }

    [Fact]
    public void Watchdog_ForceReleasesAndLatchesForTheCast()
    {
        SetCasting(true);
        _service.Update();

        _now = _now.AddSeconds(9);
        _service.Update();
        Assert.Equal(new[] { false, true, false }, _pauseCalls);

        // The same stuck cast does not pause again; a fresh cast may.
        _service.Update();
        Assert.Equal(new[] { false, true, false }, _pauseCalls);

        SetCasting(false);
        _service.Update();
        SetCasting(true);
        _service.Update();
        Assert.Equal(new[] { false, true, false, true }, _pauseCalls);
    }

    [Fact]
    public void Disabled_StillClearsStaleHold_ButNeverPauses()
    {
        // A stale hold may date from before the feature was disabled.
        _config.Nav.HoldBmrMovementWhileCasting = false;
        SetCasting(true);
        _service.Update();
        Assert.Equal(new[] { false }, _pauseCalls);
    }

    [Fact]
    public void BmrMissing_NeverTouchesIpc()
    {
        _bossMod.Setup(x => x.IsAvailable).Returns(false);
        SetCasting(true);
        _service.Update();
        Assert.Empty(_pauseCalls);
    }

    [Fact]
    public void Dispose_ReleasesAnActiveHold()
    {
        SetCasting(true);
        _service.Update();
        _service.Dispose();
        Assert.Equal(new[] { false, true, false }, _pauseCalls);
    }
}

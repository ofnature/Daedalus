using System;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Ipc;
using Daedalus.Services.Party;
using Xunit;

namespace Daedalus.Tests.Services.Party;

/// <summary>Covers only the pure-logic methods that need no live Dalamud IPC.</summary>
public class PartyCoordinationServiceTests
{
    private static PartyCoordinationService CreateService(
        bool enableCoordination = true,
        int expiryMs = 3000,
        bool enableHealerRoleCoord = true,
        Func<DateTime>? clock = null)
    {
        var config = new PartyCoordinationConfig
        {
            EnablePartyCoordination = enableCoordination,
            EnableCooldownCoordination = true,
            EnableRaidBuffCoordination = true,
            HealReservationExpiryMs = expiryMs,
            EnableHealerRoleCoordination = enableHealerRoleCoord,
        };
        var log = new Mock<IPluginLog>();
        return new PartyCoordinationService(config, log.Object, clock);
    }

    [Fact]
    public void WasPartyMitigationUsedRecently_WhenNoRecentUsage_ReturnsFalse()
    {
        var service = CreateService();

        var result = service.WasPartyMitigationUsedRecently(withinSeconds: 3f);

        Assert.False(result);
    }

    [Fact]
    public void WasPartyMitigationUsedRecently_WhenMitigationUsedRecently_ReturnsTrue()
    {
        var service = CreateService();

        // Temperance is a party mitigation; a message from our own instance id would be filtered.
        var remoteInstanceId = Guid.NewGuid();
        var message = new CooldownUsedMessage(remoteInstanceId, ActionIds.Temperance, recastTimeMs: 120_000);

        service.HandleRemoteCooldownUsed(message);
        var result = service.WasPartyMitigationUsedRecently(withinSeconds: 3f);

        Assert.False(service.WasPartyMitigationUsedRecently(withinSeconds: 0f));
        Assert.True(result);
    }

    [Fact]
    public void WasPartyMitigationUsedRecently_WhenCoordinationDisabled_ReturnsFalse()
    {
        var service = CreateService(enableCoordination: false);
        var remoteInstanceId = Guid.NewGuid();
        var message = new CooldownUsedMessage(remoteInstanceId, ActionIds.Temperance, recastTimeMs: 120_000);
        service.HandleRemoteCooldownUsed(message);

        var result = service.WasPartyMitigationUsedRecently(withinSeconds: 3f);

        Assert.False(result);
    }

    [Fact]
    public void GetBurstWindowState_WhenNoBurstAnnounced_ReturnsNoInfoState()
    {
        // No remote DPS instances are registered, so the state is NoInfo.
        var service = CreateService();

        var state = service.GetBurstWindowState();

        Assert.False(state.IsActive);
        Assert.False(state.IsImminent);
        Assert.False(state.HasBurstInfo);
    }

    [Fact]
    public void IsTargetReservedByOther_WhenNoReservations_ReturnsFalse()
    {
        var service = CreateService();

        var result = service.IsTargetReservedByOther(entityId: 100u);

        Assert.False(result);
    }

    [Fact]
    public void IsTargetReservedByOther_AfterRemoteHealIntent_ReturnsTrue()
    {
        var service = CreateService();

        var remoteInstanceId = Guid.NewGuid();
        var message = new HealIntentMessage(
            instanceId: remoteInstanceId,
            targetEntityId: 100u,
            estimatedHealAmount: 5000,
            actionId: 1u,
            castTimeMs: 0);

        service.HandleRemoteHealIntent(message);
        var result = service.IsTargetReservedByOther(entityId: 100u);

        Assert.True(result);
    }

    [Fact]
    public void IsTargetReservedByOther_WhenReservationExpired_ReturnsFalse()
    {
        var fakeTime = DateTime.UtcNow;
        var service = CreateService(expiryMs: 1000, clock: () => fakeTime);
        var remoteInstanceId = Guid.NewGuid();
        var message = new HealIntentMessage(
            instanceId: remoteInstanceId,
            targetEntityId: 0x1111,
            estimatedHealAmount: 5000,
            actionId: 1u,
            castTimeMs: 0);

        service.HandleRemoteHealIntent(message);

        fakeTime = fakeTime.AddSeconds(2);

        Assert.False(service.IsTargetReservedByOther(entityId: 0x1111));
    }

    [Fact]
    public void IsTargetReservedByOther_ForDifferentEntity_ReturnsFalse()
    {
        var service = CreateService();

        var remoteInstanceId = Guid.NewGuid();
        var message = new HealIntentMessage(
            instanceId: remoteInstanceId,
            targetEntityId: 100u,
            estimatedHealAmount: 5000,
            actionId: 1u,
            castTimeMs: 0);

        service.HandleRemoteHealIntent(message);

        var result = service.IsTargetReservedByOther(entityId: 999u);

        Assert.False(result);
    }

    [Fact]
    public void GetRemotePendingHealAmount_WhenNoReservations_ReturnsZero()
    {
        var service = CreateService();

        Assert.Equal(0, service.GetRemotePendingHealAmount(entityId: 100u));
    }

    [Fact]
    public void GetRemotePendingHealAmount_AfterRemoteHealIntent_ReturnsEstimatedAmount()
    {
        var service = CreateService();

        var remoteInstanceId = Guid.NewGuid();
        var message = new HealIntentMessage(
            instanceId: remoteInstanceId,
            targetEntityId: 200u,
            estimatedHealAmount: 7500,
            actionId: 1u,
            castTimeMs: 0);

        service.HandleRemoteHealIntent(message);

        var amount = service.GetRemotePendingHealAmount(entityId: 200u);

        Assert.Equal(7500, amount);
    }

    [Fact]
    public void IsPrimaryHealer_WhenNoRemoteHealers_ReturnsTrue()
    {
        var service = CreateService();

        Assert.True(service.IsPrimaryHealer);
    }

    [Fact]
    public void IsPrimaryHealer_WhenCoordinationDisabled_ReturnsTrue()
    {
        var service = CreateService(enableCoordination: false);

        Assert.True(service.IsPrimaryHealer);
    }

    [Fact]
    public void IsPrimaryHealer_WhenHealerRoleCoordinationDisabled_ReturnsTrue()
    {
        var service = CreateService(enableHealerRoleCoord: false);

        Assert.True(service.IsPrimaryHealer);
    }

    [Fact]
    public void IsPartyCoordinationEnabled_WhenConfigTrue_ReturnsTrue()
    {
        var service = CreateService(enableCoordination: true);

        Assert.True(service.IsPartyCoordinationEnabled);
    }

    [Fact]
    public void IsPartyCoordinationEnabled_WhenConfigFalse_ReturnsFalse()
    {
        var service = CreateService(enableCoordination: false);

        Assert.False(service.IsPartyCoordinationEnabled);
    }

    [Fact]
    public void RemoteInstanceCount_AfterConstruction_ReturnsZero()
    {
        var service = CreateService();

        Assert.Equal(0, service.RemoteInstanceCount);
    }

    [Fact]
    public void GetRemoteReservations_WhenEmpty_ReturnsEmptyDictionary()
    {
        var service = CreateService();

        Assert.Empty(service.GetRemoteReservations());
    }

    [Fact]
    public void HandleRemoteCooldownUsed_OwnInstanceId_IsIgnored()
    {
        var service = CreateService();
        var ownId = service.InstanceId;
        var message = new CooldownUsedMessage(ownId, ActionIds.Temperance, recastTimeMs: 120_000);

        service.HandleRemoteCooldownUsed(message);

        Assert.False(service.WasPartyMitigationUsedRecently(withinSeconds: 3f));
    }

    private const uint ReprisalActionId = 7535;
    private const uint FeintActionId = 7549;

    [Fact]
    public void WasActionUsedByOther_WhenCoordinationDisabled_ReturnsFalse()
    {
        var service = CreateService(enableCoordination: false);
        var message = new CooldownUsedMessage(Guid.NewGuid(), ReprisalActionId, recastTimeMs: 60_000);
        service.HandleRemoteCooldownUsed(message);

        Assert.False(service.WasActionUsedByOther(ReprisalActionId, withinSeconds: 10f));
    }

    [Fact]
    public void WasActionUsedByOther_WhenNoRemoteCooldown_ReturnsFalse()
    {
        var service = CreateService();

        Assert.False(service.WasActionUsedByOther(ReprisalActionId, withinSeconds: 10f));
    }

    [Fact]
    public void WasActionUsedByOther_WhenRemoteFiredRecently_ReturnsTrue()
    {
        var service = CreateService();
        var remote = Guid.NewGuid();
        service.HandleRemoteCooldownUsed(new CooldownUsedMessage(remote, ReprisalActionId, recastTimeMs: 60_000));

        Assert.True(service.WasActionUsedByOther(ReprisalActionId, withinSeconds: 10f));
    }

    [Fact]
    public void WasActionUsedByOther_QueryingDifferentAction_ReturnsFalse()
    {
        var service = CreateService();
        var remote = Guid.NewGuid();
        service.HandleRemoteCooldownUsed(new CooldownUsedMessage(remote, ReprisalActionId, recastTimeMs: 60_000));

        Assert.False(service.WasActionUsedByOther(FeintActionId, withinSeconds: 15f));
    }

    [Fact]
    public void WasActionUsedByOther_OwnFire_NotCountedAsRemote()
    {
        var service = CreateService();
        var ownId = service.InstanceId;
        service.HandleRemoteCooldownUsed(new CooldownUsedMessage(ownId, ReprisalActionId, recastTimeMs: 60_000));

        Assert.False(service.WasActionUsedByOther(ReprisalActionId, withinSeconds: 10f));
    }

    [Fact]
    public void WasActionUsedByOther_ZeroWindow_IsNeverWithinWindow()
    {
        var service = CreateService();
        var remote = Guid.NewGuid();
        service.HandleRemoteCooldownUsed(new CooldownUsedMessage(remote, ReprisalActionId, recastTimeMs: 60_000));

        // The delay puts the timestamp at least one tick in the past.
        System.Threading.Thread.Sleep(2);

        Assert.False(service.WasActionUsedByOther(ReprisalActionId, withinSeconds: 0f));
    }
}

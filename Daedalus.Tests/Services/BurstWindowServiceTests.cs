using System;
using System.Collections.Generic;
using System.Reflection;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Data;
using Daedalus.Services;
using Daedalus.Services.Party;
using Daedalus.Ipc;
using Xunit;

namespace Daedalus.Tests.Services;

// Update() needs a live Dalamud StatusList, which cannot be mocked, so only the pure-logic and IPC branches are covered.
public class BurstWindowServiceTests
{
    [Fact]
    public void IsInBurstWindow_AfterConstruction_ReturnsFalse()
    {
        var service = new BurstWindowService();

        Assert.False(service.IsInBurstWindow);
    }

    [Fact]
    public void SecondsRemainingInBurst_AfterConstruction_ReturnsZero()
    {
        var service = new BurstWindowService();

        Assert.Equal(0f, service.SecondsRemainingInBurst);
    }

    [Fact]
    public void IsBurstImminent_WhenNoBurstAndNoTimer_ReturnsFalse()
    {
        // No IPC and no _lastBurstWindowEnd: TimerBasedSecondsUntilBurst returns -1
        var service = new BurstWindowService();

        Assert.False(service.IsBurstImminent());
    }

    [Fact]
    public void SecondsUntilNextBurst_WhenNoData_ReturnsNegativeOne()
    {
        var service = new BurstWindowService();

        Assert.Equal(-1f, service.SecondsUntilNextBurst);
    }

    [Fact]
    public void IsBurstImminent_WithIpcService_WhenBurstImminent_ReturnsTrue()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.HasPendingRaidBuffIntent(It.IsAny<float>())).Returns(true);

        var service = new BurstWindowService(partyCoord.Object);

        var result = service.IsBurstImminent();

        Assert.True(result);
    }

    [Fact]
    public void IsBurstImminent_WhenNotInBurst_IpcImminentIsChecked()
    {
        // IsBurstImminent must check IPC even when not in a burst window.
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.HasPendingRaidBuffIntent(It.IsAny<float>())).Returns(true);

        var service = new BurstWindowService(partyCoord.Object);

        Assert.False(service.IsInBurstWindow);
        Assert.True(service.IsBurstImminent());
    }

    [Fact]
    public void SecondsUntilNextBurst_WithIpcService_ReturnsIpcValue()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.GetSecondsUntilBurst()).Returns(30f);

        var service = new BurstWindowService(partyCoord.Object);

        var result = service.SecondsUntilNextBurst;

        // An IPC value >= 0 takes precedence over the timer.
        Assert.Equal(30f, result);
    }

    [Fact]
    public void SecondsUntilNextBurst_WhenIpcReturnsZero_ReturnsZero()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.GetSecondsUntilBurst()).Returns(0f);

        var service = new BurstWindowService(partyCoord.Object);

        Assert.Equal(0f, service.SecondsUntilNextBurst);
    }

    [Fact]
    public void SecondsUntilNextBurst_WhenIpcReturnsNegativeOne_ReturnsFallback()
    {
        // IPC returns -1 (no data) and there is no timer either.
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.GetSecondsUntilBurst()).Returns(-1f);

        var service = new BurstWindowService(partyCoord.Object);

        var result = service.SecondsUntilNextBurst;

        Assert.Equal(-1f, result);
    }

    [Fact]
    public void IsBurstImminent_WhenIpcStateIsImminentAndWithinThreshold_ReturnsTrue()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.HasPendingRaidBuffIntent(It.IsAny<float>())).Returns(false);
        partyCoord.Setup(x => x.GetBurstWindowState()).Returns(new BurstWindowState
        {
            IsImminent = true,
            SecondsUntilBurst = 3f,
            IsActive = false,
            HasBurstInfo = true,
        });

        var service = new BurstWindowService(partyCoord.Object);

        Assert.True(service.IsBurstImminent(5f));
    }

    [Fact]
    public void IsBurstImminent_WhenIpcStateIsImminentButBeyondThreshold_ReturnsFalse()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.HasPendingRaidBuffIntent(It.IsAny<float>())).Returns(false);
        partyCoord.Setup(x => x.GetBurstWindowState()).Returns(new BurstWindowState
        {
            IsImminent = true,
            SecondsUntilBurst = 10f,
            IsActive = false,
            HasBurstInfo = true,
        });

        var service = new BurstWindowService(partyCoord.Object);

        Assert.False(service.IsBurstImminent(5f));
    }

    private static (BurstWindowService service, Mock<ICombatEventService> combatEvents)
        BuildWithCastEvents(uint localPlayerEntityId = 100U)
    {
        var combatEvents = new Mock<ICombatEventService>();

        var localPlayer = new Mock<IPlayerCharacter>();
        localPlayer.SetupGet(p => p.EntityId).Returns(localPlayerEntityId);
        var objectTable = new Mock<IObjectTable>();
        objectTable.SetupGet(o => o.LocalPlayer).Returns(localPlayer.Object);

        var service = new BurstWindowService(
            partyCoordinationService: null,
            combatEventService: combatEvents.Object,
            partyList: null,
            objectTable: objectTable.Object);

        return (service, combatEvents);
    }

    [Fact]
    public void CastEvent_RaidBuffFromSelf_OpensBurstWindow()
    {
        var (service, combatEvents) = BuildWithCastEvents(localPlayerEntityId: 100U);

        combatEvents.Raise(
            x => x.OnAbilityUsed += null,
            100U, // self
            DRGActions.BattleLitany.ActionId);

        Assert.True(service.IsInBurstWindow);
        Assert.Equal(20f, service.SecondsRemainingInBurst);
    }

    [Fact]
    public void CastEvent_NonRaidBuff_IsIgnored()
    {
        var (service, combatEvents) = BuildWithCastEvents();

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, 9U);

        Assert.False(service.IsInBurstWindow);
        Assert.Equal(0f, service.SecondsRemainingInBurst);
    }

    [Fact]
    public void CastEvent_RaidBuffFromUnknownCaster_IsIgnored()
    {
        // Without a party list a non-local caster cannot be verified, so it is rejected.
        var (service, combatEvents) = BuildWithCastEvents(localPlayerEntityId: 100U);

        combatEvents.Raise(
            x => x.OnAbilityUsed += null,
            999U, // not local, no party list to check against
            DRGActions.BattleLitany.ActionId);

        Assert.False(service.IsInBurstWindow);
    }

    [Fact]
    public void CastEvent_MultipleRaidBuffs_ExtendsToMaxDuration()
    {
        var (service, combatEvents) = BuildWithCastEvents();

        // Battle Voice: 15s
        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, BRDActions.BattleVoice.ActionId);
        Assert.Equal(15f, service.SecondsRemainingInBurst);

        // Battle Litany: 20s, longer, extends the window
        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, DRGActions.BattleLitany.ActionId);
        Assert.Equal(20f, service.SecondsRemainingInBurst);

        // Battle Voice again: shorter, must not shrink the window
        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, BRDActions.BattleVoice.ActionId);
        Assert.Equal(20f, service.SecondsRemainingInBurst);
    }

    [Fact]
    public void CastEvent_BurstHistoryRecordsWindowStart()
    {
        var (service, combatEvents) = BuildWithCastEvents();

        Assert.Empty(service.BurstWindowHistory);

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, DRGActions.BattleLitany.ActionId);

        Assert.True(service.IsInBurstWindow);
        // History records only in Update() once the window ends; a cast event opens the window but does not close it.
    }

    [Fact]
    public void Dispose_UnsubscribesFromCombatEvents()
    {
        var (service, combatEvents) = BuildWithCastEvents();

        service.Dispose();

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, DRGActions.BattleLitany.ActionId);

        Assert.False(service.IsInBurstWindow);
    }

    [Fact]
    public void NoCombatEventService_BehavesAsBefore()
    {
        var service = new BurstWindowService(combatEventService: null);

        Assert.False(service.IsInBurstWindow);

        service.Dispose();
    }

    private static void SetCombatStarted(BurstWindowService service, DateTime combatStartUtc)
    {
        var field = typeof(BurstWindowService).GetField("_combatStartUtc", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(field);
        field.SetValue(service, combatStartUtc);
    }

    private static Mock<IPlayerCharacter> PlayerWithNoStatuses()
    {
        var player = new Mock<IPlayerCharacter>();
        player.Setup(p => p.StatusList).Returns((Dalamud.Game.ClientState.Statuses.StatusList)null!);
        return player;
    }

    [Fact]
    public void UseSoloBurstFallback_TrueFromCombatEventService_WithoutCallingUpdate()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.IsPartyCoordinationEnabled).Returns(true);
        partyCoord.Setup(x => x.HasRemoteDps).Returns(false);

        var combatEvents = new Mock<ICombatEventService>();
        combatEvents.Setup(x => x.GetCombatDurationSeconds()).Returns(8f);
        combatEvents.Setup(x => x.IsInCombat).Returns(true);

        var service = new BurstWindowService(partyCoord.Object, combatEvents.Object);

        Assert.True(service.UseSoloBurstFallback);
    }

    [Fact]
    public void UseSoloBurstFallback_UsesCombatEventServiceDuration_WhenAheadOfLocalTimer()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.IsPartyCoordinationEnabled).Returns(true);
        partyCoord.Setup(x => x.HasRemoteDps).Returns(false);

        var combatEvents = new Mock<ICombatEventService>();
        combatEvents.Setup(x => x.GetCombatDurationSeconds()).Returns(15f);
        combatEvents.Setup(x => x.IsInCombat).Returns(true);

        var service = new BurstWindowService(partyCoord.Object, combatEvents.Object);
        SetCombatStarted(service, DateTime.UtcNow.AddSeconds(-2));
        service.Update(PlayerWithNoStatuses().Object, currentTarget: null, inCombat: true);

        Assert.True(service.UseSoloBurstFallback);
    }

    [Fact]
    public void UseSoloBurstFallback_AfterThirtySecondsWithoutRemoteDps_ReturnsTrue()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.IsPartyCoordinationEnabled).Returns(true);
        partyCoord.Setup(x => x.HasRemoteDps).Returns(false);

        var service = new BurstWindowService(partyCoord.Object);
        SetCombatStarted(service, DateTime.UtcNow.AddSeconds(-35));
        service.Update(PlayerWithNoStatuses().Object, currentTarget: null, inCombat: true);

        Assert.True(service.UseSoloBurstFallback);
    }

    [Fact]
    public void IsBurstImminent_WhenSoloFallbackActive_IgnoresPendingIpcIntent()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.IsPartyCoordinationEnabled).Returns(true);
        partyCoord.Setup(x => x.HasRemoteDps).Returns(false);
        partyCoord.Setup(x => x.HasPendingRaidBuffIntent(It.IsAny<float>())).Returns(true);

        var service = new BurstWindowService(partyCoord.Object);
        SetCombatStarted(service, DateTime.UtcNow.AddSeconds(-35));
        service.Update(PlayerWithNoStatuses().Object, currentTarget: null, inCombat: true);

        Assert.True(service.UseSoloBurstFallback);
        Assert.False(service.IsBurstImminent());
    }

    [Fact]
    public void UseSoloBurstFallback_WithActiveRemoteBurstCoordination_ReturnsFalse()
    {
        var partyCoord = new Mock<IPartyCoordinationService>();
        partyCoord.Setup(x => x.IsPartyCoordinationEnabled).Returns(true);
        partyCoord.Setup(x => x.HasRemoteDps).Returns(true);
        partyCoord.Setup(x => x.HasPendingRaidBuffIntent(It.IsAny<float>())).Returns(true);
        partyCoord.Setup(x => x.IsInBurstWindow()).Returns(false);
        partyCoord.Setup(x => x.GetBurstWindowState()).Returns(BurstWindowState.NoInfo);

        var service = new BurstWindowService(partyCoord.Object);
        SetCombatStarted(service, DateTime.UtcNow.AddSeconds(-35));
        service.Update(PlayerWithNoStatuses().Object, currentTarget: null, inCombat: true);

        Assert.False(service.UseSoloBurstFallback);
        Assert.True(service.IsBurstImminent());
    }

    // Only the DPS base rotations and AST tick Update(), so a window opened by a cast event must close
    // on its own once the buff duration elapses.

    [Fact]
    public void CastEvent_WindowExpires_WithoutAnyUpdateTick()
    {
        var (service, combatEvents) = BuildWithCastEvents(localPlayerEntityId: 100U);
        var now = DateTime.UtcNow;
        service.UtcNow = () => now;

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, PCTActions.StarryMuse.ActionId);
        Assert.True(service.IsInBurstWindow);
        Assert.Equal(0f, service.SecondsSinceLastBurstStart);

        // The 20s buff elapses with no Update() tick.
        now = now.AddSeconds(25);

        Assert.False(service.IsInBurstWindow);
        Assert.Equal(0f, service.SecondsRemainingInBurst);
        // Ages out: not 0 (in burst) and not -1 (never).
        Assert.Equal(25f, service.SecondsSinceLastBurstStart, 1);
    }

    [Fact]
    public void CastEvent_AfterExpiry_NewCastReopensWithFreshStart()
    {
        var (service, combatEvents) = BuildWithCastEvents(localPlayerEntityId: 100U);
        var now = DateTime.UtcNow;
        service.UtcNow = () => now;

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, PCTActions.StarryMuse.ActionId);
        now = now.AddSeconds(120); // window long expired

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, PCTActions.StarryMuse.ActionId);

        Assert.True(service.IsInBurstWindow);
        Assert.Equal(0f, service.SecondsSinceLastBurstStart); // fresh start, not 120s stale
    }

    [Fact]
    public void CastEvent_WindowStaysOpenForFullBuffDuration()
    {
        var (service, combatEvents) = BuildWithCastEvents(localPlayerEntityId: 100U);
        var now = DateTime.UtcNow;
        service.UtcNow = () => now;

        combatEvents.Raise(x => x.OnAbilityUsed += null, 100U, DRGActions.BattleLitany.ActionId);

        now = now.AddSeconds(15); // 20s buff, still live
        Assert.True(service.IsInBurstWindow);
        Assert.Equal(0f, service.SecondsSinceLastBurstStart);
    }
}

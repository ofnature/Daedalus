using System;
using Dalamud.Plugin.Services;
using Daedalus.Services.Network;
using Moq;
using Xunit;

namespace Daedalus.Tests.Services.Network;

/// <summary>
/// <c>CoordinationBus.IsFleetToon</c>: the tank's loose-mob pickup acts only for toons on the LAN roster, so
/// strangers, Trust allies and duty-finder members never count.
/// </summary>
public sealed class FleetToonRosterTests
{
    private const uint Healer = 0x1000_0A01;

    [Fact]
    public void ARosterToonWithAFreshHeartbeat_IsAFleetToon()
    {
        var bus = NewBus(localGroup: 100);
        Hear(bus, "Healer@World", Healer, group: 100);

        Assert.True(bus.IsFleetToon(Healer));
    }

    [Theory]
    [InlineData(0UL)]               // no target
    [InlineData(0xE000_0000UL)]     // the game's "no target" id
    [InlineData(0x1000_0BEEUL)]     // a stranger, a Trust ally, a duty-finder member: not on the roster
    public void AnythingNotOnTheRoster_IsNotAFleetToon(ulong objectId)
    {
        var bus = NewBus(localGroup: 100);
        Hear(bus, "Healer@World", Healer, group: 100);

        Assert.False(bus.IsFleetToon(objectId));
    }

    /// <summary>A heartbeat from a pre-entity-id client carries 0, which must never match "no target".</summary>
    [Fact]
    public void ARosterToonWithoutAnEntityId_MatchesNothing()
    {
        var bus = NewBus(localGroup: 100);
        Hear(bus, "Old@World", entityId: 0, group: 100);

        Assert.False(bus.IsFleetToon(0));
    }

    /// <summary>After 5 seconds without a heartbeat the toon has logged off or changed zone.</summary>
    [Fact]
    public void AToonWhoseHeartbeatWentQuiet_IsNotAFleetToon()
    {
        var bus = NewBus(localGroup: 100);
        Hear(bus, "Healer@World", Healer, group: 100);

        Assert.True(bus.IsFleetToon(Healer, DateTime.UtcNow.AddSeconds(4)));
        Assert.False(bus.IsFleetToon(Healer, DateTime.UtcNow.AddSeconds(6)));
    }

    /// <summary>A second party on the same LAN has its own tank.</summary>
    [Fact]
    public void AToonInAnotherParty_IsNotAFleetToon()
    {
        var bus = NewBus(localGroup: 100);
        Hear(bus, "Healer@World", Healer, group: 200);

        Assert.False(bus.IsFleetToon(Healer));
    }

    /// <summary>Party id 0 on either side matches, as it does for the group-scoped signals.</summary>
    [Theory]
    [InlineData(0UL, 100UL)]
    [InlineData(100UL, 0UL)]
    [InlineData(0UL, 0UL)]
    public void AnUngroupedToonOnEitherSide_StillCounts(ulong localGroup, ulong peerGroup)
    {
        var bus = NewBus(localGroup);
        Hear(bus, "Healer@World", Healer, peerGroup);

        Assert.True(bus.IsFleetToon(Healer));
    }

    private static long _ts;

    private static void Hear(CoordinationBus bus, string senderId, uint entityId, ulong group)
    {
        bus.InjectForTest(new LanMessage
        {
            SenderId = senderId,
            MachineId = "machine-B",
            Type = LanMessageType.Heartbeat,
            Payload = new LanHeartbeatPayload
            {
                CharacterName = senderId,
                PlayerEntityId = entityId,
                PartyGroupId = group,
            }.ToJson(),
            Timestamp = System.Threading.Interlocked.Increment(ref _ts),
        });
        bus.Update();
    }

    private static CoordinationBus NewBus(ulong localGroup)
    {
        var log = new Mock<IPluginLog>().Object;
        // The coordinator is never started, so Send() is a no-op and no socket is bound.
        var lan = new LanCoordinator(log, "machine-A", 47200) { SenderId = "Tank@World" };
        var bus = new CoordinationBus(log, lan, partyService: null, localMachineId: "machine-A")
        {
            HeartbeatProvider = () => new LanHeartbeatPayload
            {
                CharacterName = "Tank@World", PlayerEntityId = 0x1000_0001, PartyGroupId = localGroup,
            },
        };
        bus.Update(); // sends the heartbeat and self-registers the group id
        return bus;
    }
}

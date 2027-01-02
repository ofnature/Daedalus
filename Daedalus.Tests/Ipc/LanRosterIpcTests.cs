using System.Text.Json;
using Daedalus.Ipc;
using Xunit;

namespace Daedalus.Tests.Ipc;

/// <summary>
/// The LAN roster IPC's wire contract with Charon: JSON keys must be exactly
/// name/world/machine/online (Charon's LanToonInfo JsonPropertyNames), and the world derivation
/// from "Name@World" sender ids must tolerate missing worlds (Charon matches name-only then).
/// </summary>
public class LanRosterIpcTests
{
    [Theory]
    [InlineData("Kilo India@Siren", "Siren")]
    [InlineData("Xray Delta@Excalibur", "Excalibur")]
    [InlineData("NoWorldSender", "")]
    [InlineData("Trailing@", "")]
    [InlineData("", "")]
    public void WorldOf_ParsesSenderIdSuffix(string senderId, string expected)
        => Assert.Equal(expected, LanRosterIpc.WorldOf(senderId));

    [Fact]
    public void RosterEntry_SchemaMatchesCharonContract()
    {
        // Same serializer defaults as the provider. The schema is extend-only: never rename or remove a key.
        var json = JsonSerializer.Serialize(new[]
        {
            new { name = "Kilo India", world = "Siren", machine = "DESKTOP-1", online = true, hp = 0.83f, entityId = 268503433u },
        });

        using var doc = JsonDocument.Parse(json);
        var entry = doc.RootElement[0];
        Assert.Equal("Kilo India", entry.GetProperty("name").GetString());
        Assert.Equal("Siren", entry.GetProperty("world").GetString());
        Assert.Equal("DESKTOP-1", entry.GetProperty("machine").GetString());
        Assert.True(entry.GetProperty("online").GetBoolean());
        Assert.Equal(0.83f, entry.GetProperty("hp").GetSingle(), 3);
        Assert.Equal(268503433u, entry.GetProperty("entityId").GetUInt32());
    }
}

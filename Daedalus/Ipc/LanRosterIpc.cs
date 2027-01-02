using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;
using Daedalus.Services.Network;

namespace Daedalus.Ipc;

/// <summary>Read-only LAN roster IPC; Charon consumes both endpoints.</summary>
/// <remarks>
/// - Daedalus.Party.GetRosterJson: JSON array of RosterEntryDto, one per LAN toon
/// - Daedalus.Party.GetTrustListJson: JSON array of trusted character names (the roster's names)
/// Both stay registered while the LAN coordinator is off and return "[]" then, so a call-gate failure
/// means Daedalus is absent.
/// </remarks>
public sealed class LanRosterIpc : IDisposable
{
    private readonly Func<CoordinationBus?> _getBus;
    private readonly IPluginLog _log;

    private readonly ICallGateProvider<string> _getRosterJson;
    private readonly ICallGateProvider<string> _getTrustListJson;

    // Extend-only schema: Charon ignores unknown fields, so fields may be added but never renamed or removed.
    private sealed record RosterEntryDto(
        [property: JsonPropertyName("name")] string Name,
        [property: JsonPropertyName("world")] string World,
        [property: JsonPropertyName("machine")] string Machine,
        [property: JsonPropertyName("online")] bool Online,
        [property: JsonPropertyName("hp")] float Hp,
        [property: JsonPropertyName("entityId")] uint EntityId,
        // For the native InviteToParty call; 0 when the toon's heartbeat lacks them.
        [property: JsonPropertyName("contentId")] ulong ContentId,
        [property: JsonPropertyName("worldId")] ushort WorldId,
        // "role" is the standard eight-slot code (MT/OT/H1/H2/M1/M2/R1/R2, "" when it cannot be
        // expressed), ordered as BossMod's AutoAssignRoles; "slot" and "roleKind" are Daedalus's own values.
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("slot")] string AssignedSlot,
        [property: JsonPropertyName("roleKind")] string RoleKind);

    public LanRosterIpc(IDalamudPluginInterface pluginInterface, Func<CoordinationBus?> getBus, IPluginLog log)
    {
        _getBus = getBus;
        _log = log;

        _getRosterJson = pluginInterface.GetIpcProvider<string>("Daedalus.Party.GetRosterJson");
        _getRosterJson.RegisterFunc(GetRosterJson);

        _getTrustListJson = pluginInterface.GetIpcProvider<string>("Daedalus.Party.GetTrustListJson");
        _getTrustListJson.RegisterFunc(GetTrustListJson);

        _log.Info("LAN roster IPC initialized (Daedalus.Party.GetRosterJson / GetTrustListJson)");
    }

    private string GetRosterJson()
    {
        try
        {
            return JsonSerializer.Serialize(BuildRoster());
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "GetRosterJson failed — returning empty roster");
            return "[]";
        }
    }

    private string GetTrustListJson()
    {
        try
        {
            return JsonSerializer.Serialize(BuildRoster().Select(e => e.Name).ToList());
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "GetTrustListJson failed — returning empty list");
            return "[]";
        }
    }

    /// <summary>Roster in the LAN window's display order: local machine first, then by machine/slot.</summary>
    private List<RosterEntryDto> BuildRoster()
    {
        var bus = _getBus();
        if (bus == null)
            return new List<RosterEntryDto>();

        var now = DateTime.UtcNow;
        var peers = bus.Roster.Where(p => p.CharacterName.Length > 0).ToList();

        // Codes come from the content-id order inside PartySlotCode, not the display order below,
        // which differs per box; every machine must derive the same code for each toon.
        var codes = PartySlotCode.Assign(
            peers.Select(p => (p.SenderId, p.Role, p.JobId, p.ContentId)));

        return peers
            .OrderBy(p => p.MachineId == bus.LocalMachineId ? 0 : 1)
            .ThenBy(p => p.MachineId, StringComparer.Ordinal)
            .ThenBy(p => p.AssignedSlot.Length == 0 ? p.SenderId : p.AssignedSlot, StringComparer.Ordinal)
            .Select(p => new RosterEntryDto(
                p.CharacterName,
                WorldOf(p.SenderId),
                p.MachineId,
                !p.IsStale(now),
                // Up to 1-2s stale (heartbeat).
                p.HpPercent,
                p.PlayerEntityId,
                p.ContentId,
                p.HomeWorldId,
                codes.TryGetValue(p.SenderId, out var code) ? code : "",
                p.AssignedSlot,
                p.Role))
            .ToList();
    }

    /// <summary>The World of a "Name@World" sender id, or "" when absent.</summary>
    internal static string WorldOf(string senderId)
    {
        var at = senderId.LastIndexOf('@');
        return at >= 0 && at < senderId.Length - 1 ? senderId[(at + 1)..] : "";
    }

    public void Dispose()
    {
        _getRosterJson.UnregisterFunc();
        _getTrustListJson.UnregisterFunc();
        _log.Info("LAN roster IPC disposed");
    }
}

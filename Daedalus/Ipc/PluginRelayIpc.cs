using System;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;
using Daedalus.Services.Network;

namespace Daedalus.Ipc;

/// <summary>
/// Relays opaque {channel, json} messages for companion plugins over the CoordinationBus UDP broadcast,
/// reaching other machines and sibling clients on this one (Dalamud IPC is per-process).
/// </summary>
/// <remarks>
/// Extend-only contract:
/// - Daedalus.Relay.Publish (Action&lt;string channel, string json&gt;): broadcast to every other
///   toon's client; the publisher never receives its own frame.
/// - Daedalus.Relay.Message (event, &lt;string channel, string json&gt;): fired on the framework
///   thread for every received relay message.
/// Both stay registered while the LAN coordinator is off (Publish is then a no-op), so a call-gate
/// failure means Daedalus is absent.
/// </remarks>
public sealed class PluginRelayIpc : IDisposable
{
    private readonly Func<CoordinationBus?> _getBus;
    private readonly IPluginLog _log;

    private readonly ICallGateProvider<string, string, object?> _publish;
    private readonly ICallGateProvider<string, string, object?> _message;

    private CoordinationBus? _subscribedBus;

    public PluginRelayIpc(IDalamudPluginInterface pluginInterface, Func<CoordinationBus?> getBus, IPluginLog log)
    {
        _getBus = getBus;
        _log = log;

        _publish = pluginInterface.GetIpcProvider<string, string, object?>("Daedalus.Relay.Publish");
        _publish.RegisterAction(Publish);

        _message = pluginInterface.GetIpcProvider<string, string, object?>("Daedalus.Relay.Message");

        _log.Info("Plugin relay IPC initialized (Daedalus.Relay.Publish / Daedalus.Relay.Message)");
    }

    /// <summary>The bus is created after this IPC; call once it exists. Safe to call repeatedly.</summary>
    public void WireBusEvents()
    {
        var bus = _getBus();
        if (bus == null || ReferenceEquals(bus, _subscribedBus)) return;

        bus.OnPluginRelay += OnRelayReceived;
        _subscribedBus = bus;
    }

    private void Publish(string channel, string json)
    {
        try
        {
            _getBus()?.PublishPluginRelay(channel, json);
        }
        catch (Exception ex)
        {
            _log.Warning(ex, $"Relay publish failed (channel '{channel}')");
        }
    }

    private void OnRelayReceived(string sender, string channel, string json)
    {
        try
        {
            _message.SendMessage(channel, json);
        }
        catch (Exception ex)
        {
            // A subscriber threw; keep it from breaking the bus pump.
            _log.Warning(ex, $"Relay message delivery failed (channel '{channel}' from {sender})");
        }
    }

    public void Dispose()
    {
        if (_subscribedBus != null)
            _subscribedBus.OnPluginRelay -= OnRelayReceived;
        _publish.UnregisterAction();
        _log.Info("Plugin relay IPC disposed");
    }
}

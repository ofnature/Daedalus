using System;
using System.Diagnostics;
using System.Linq;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Daedalus.Ipc;

/// <summary>
/// Polls a bool IPC gate on an automation plugin and holds the external-combat override while it
/// reports a running task. Gates: <c>Henchman.IsBusy</c>, <c>Theseus.IsBusy</c>, <c>Odysseus.IsBusy</c>
/// and <c>Parcae.IsBusy</c> are true while busy; <c>AutoDuty.IsStopped</c> is false while a run is active.
/// Henchman and AutoDuty pick their rotation plugin by internal name, so the RSR-compat gates never see them.
/// </summary>
/// <remarks>
/// A missing plugin or an IPC error reads as idle. The override is re-asserted every poll while busy
/// and cleared only on the busy-to-idle edge, so an idle bridge never clears another source's override.
/// </remarks>
public sealed class AutomationBusyBridge : IDisposable
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(1);

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly Configuration _configuration;
    private readonly IPluginLog _log;
    private readonly string _pluginInternalName;
    private readonly string _gateName;
    private readonly bool _busyGateValue;
    private readonly AutomationOverrideTracker _tracker = new();
    private readonly Stopwatch _pollClock = Stopwatch.StartNew();

    private ICallGateSubscriber<bool>? _gate;
    private bool? _lastLoggedBusy;

    public event Action<bool>? OverrideChanged;

    /// <param name="pluginInternalName">Dalamud internal name of the automation plugin, also shown in log and chat text.</param>
    /// <param name="busyGateValue">The gate value that means a task is running: true for IsBusy, false for IsStopped.</param>
    public AutomationBusyBridge(
        IDalamudPluginInterface pluginInterface,
        Configuration configuration,
        IPluginLog log,
        string pluginInternalName,
        string gateName,
        bool busyGateValue)
    {
        _pluginInterface = pluginInterface;
        _configuration = configuration;
        _log = log;
        _pluginInternalName = pluginInternalName;
        _gateName = gateName;
        _busyGateValue = busyGateValue;
    }

    public string PluginName => _pluginInternalName;

    /// <summary>Framework thread; throttled to once per second.</summary>
    public void Update()
    {
        if (_pollClock.Elapsed < PollInterval)
            return;
        _pollClock.Restart();

        var busy = ReadIsBusy();
        if (busy != _lastLoggedBusy)
        {
            _log.Debug("[AutomationBridge:{0}] {1} -> busy={2}", _pluginInternalName, _gateName, busy);
            _lastLoggedBusy = busy;
        }

        switch (_tracker.Observe(busy))
        {
            case AutomationOverrideTracker.OverrideAction.Assert:
                if (!_configuration.ExternalCombatOverride)
                {
                    _configuration.ExternalCombatOverride = true;
                    ExternalCombatOverrideState.Source = _pluginInternalName;
                    _log.Info("{0} task running — external-combat override on.", _pluginInternalName);
                    OverrideChanged?.Invoke(true);
                }
                break;

            case AutomationOverrideTracker.OverrideAction.Clear:
                if (_configuration.ExternalCombatOverride)
                {
                    _configuration.ExternalCombatOverride = false;
                    ExternalCombatOverrideState.Source = "";
                    _log.Info("{0} task finished — external-combat override off.", _pluginInternalName);
                    OverrideChanged?.Invoke(false);
                }
                break;
        }
    }

    private bool ReadIsBusy()
    {
        if (!IsPluginLoaded())
            return false;

        try
        {
            _gate ??= _pluginInterface.GetIpcSubscriber<bool>(_gateName);
            return _gate.InvokeFunc() == _busyGateValue;
        }
        catch (Exception ex)
        {
            // Gate missing or not ready yet (old plugin version, plugin mid-load): read as idle.
            if (_lastLoggedBusy != false)
                _log.Debug("[AutomationBridge:{0}] {1} unavailable ({2}) — reading idle.", _pluginInternalName, _gateName, ex.GetType().Name);
            return false;
        }
    }

    private bool IsPluginLoaded()
    {
        try
        {
            return _pluginInterface.InstalledPlugins.Any(p =>
                p.InternalName.Equals(_pluginInternalName, StringComparison.OrdinalIgnoreCase) && p.IsLoaded);
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        // Release the override only if this bridge was busy.
        if (_tracker.Observe(false) == AutomationOverrideTracker.OverrideAction.Clear)
        {
            _configuration.ExternalCombatOverride = false;
            ExternalCombatOverrideState.Source = "";
        }
    }
}

/// <summary>Assert on every busy poll, clear only on the busy-to-idle edge.</summary>
public sealed class AutomationOverrideTracker
{
    public enum OverrideAction
    {
        None,
        Assert,
        Clear,
    }

    private bool _wasBusy;

    public OverrideAction Observe(bool busy)
    {
        var wasBusy = _wasBusy;
        _wasBusy = busy;

        if (busy)
            return OverrideAction.Assert;

        return wasBusy ? OverrideAction.Clear : OverrideAction.None;
    }
}

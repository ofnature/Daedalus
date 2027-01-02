using System;
using System.Linq;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;
using Daedalus.Rotation;
using Daedalus.Services.Targeting;

namespace Daedalus.Ipc;

/// <remarks>
/// Endpoints:
/// - Daedalus.Test: availability check, no args, no return
/// - Daedalus.IsEnabled: bool
/// - Daedalus.IsDisabledByUser: bool, true only when the user switched Daedalus off
/// - Daedalus.SetEnabled: takes bool
/// - Daedalus.GetVersion: string
/// - Daedalus.GetActiveRotation: rotation name, or empty
/// - Daedalus.GetSupportedJobs: uint[] of job ids
/// - Daedalus.Targeting.RecordExternalWrite: takes the ulong GameObjectId about to be hard-targeted
/// - Daedalus.HoldActions: takes string owner, bool hold; take or renew (true) or release (false) a
///   lease on every action that lapses unless re-asserted. Returns false only when another owner holds it.
/// - Daedalus.IsHoldingActions: bool
/// - Daedalus.OnStateChanged: event with the new enabled state
/// </remarks>
public sealed class DaedalusIpc : IDisposable
{
    private readonly Configuration _configuration;
    private readonly Action _saveConfiguration;
    private readonly IPluginLog _log;
    private readonly Func<RotationManager?> _getRotationManager;
    private readonly string _version;

    private readonly ICallGateProvider<object> _test;
    private readonly ICallGateProvider<bool, object> _setEnabled;
    private readonly ICallGateProvider<bool> _isEnabled;
    private readonly ICallGateProvider<bool> _isDisabledByUser;

    private readonly ICallGateProvider<string> _getVersion;
    private readonly ICallGateProvider<string> _getActiveRotation;
    private readonly ICallGateProvider<uint[]> _getSupportedJobs;
    private readonly ICallGateProvider<ulong, object> _recordExternalTargetWrite;
    private readonly ICallGateProvider<string, bool, bool> _holdActions;
    private readonly ICallGateProvider<bool> _isHoldingActions;

    private readonly ICallGateProvider<bool, object> _onStateChanged;

    public DaedalusIpc(
        IDalamudPluginInterface pluginInterface,
        Configuration configuration,
        Action saveConfiguration,
        IPluginLog log,
        string version = "",
        Func<RotationManager?>? getRotationManager = null)
    {
        _configuration = configuration;
        _saveConfiguration = saveConfiguration;
        _log = log;
        _version = string.IsNullOrEmpty(version) ? Plugin.PluginVersion : version;
        _getRotationManager = getRotationManager ?? (() => null);

        _test =pluginInterface.GetIpcProvider<object>("Daedalus.Test");
        _test.RegisterAction(Test);

        _setEnabled = pluginInterface.GetIpcProvider<bool, object>("Daedalus.SetEnabled");
        _setEnabled.RegisterAction(SetEnabled);

        _isEnabled = pluginInterface.GetIpcProvider<bool>("Daedalus.IsEnabled");
        _isEnabled.RegisterFunc(IsEnabled);

        _isDisabledByUser = pluginInterface.GetIpcProvider<bool>("Daedalus.IsDisabledByUser");
        _isDisabledByUser.RegisterFunc(IsDisabledByUser);

        _getVersion = pluginInterface.GetIpcProvider<string>("Daedalus.GetVersion");
        _getVersion.RegisterFunc(GetVersion);

        _getActiveRotation = pluginInterface.GetIpcProvider<string>("Daedalus.GetActiveRotation");
        _getActiveRotation.RegisterFunc(GetActiveRotation);

        _getSupportedJobs = pluginInterface.GetIpcProvider<uint[]>("Daedalus.GetSupportedJobs");
        _getSupportedJobs.RegisterFunc(GetSupportedJobs);

        _recordExternalTargetWrite = pluginInterface.GetIpcProvider<ulong, object>("Daedalus.Targeting.RecordExternalWrite");
        _recordExternalTargetWrite.RegisterAction(RecordExternalTargetWrite);

        // Never throws to the caller; a failure reads as not held.
        _holdActions = pluginInterface.GetIpcProvider<string, bool, bool>("Daedalus.HoldActions");
        _holdActions.RegisterFunc((owner, hold) =>
        {
            try { return Daedalus.Rotation.Base.RotationServices.ActionHold.Set(owner, hold, DateTime.UtcNow); }
            catch { return false; }
        });

        _isHoldingActions = pluginInterface.GetIpcProvider<bool>("Daedalus.IsHoldingActions");
        _isHoldingActions.RegisterFunc(() =>
        {
            try { return Daedalus.Rotation.Base.RotationServices.ActionHold.IsHeld(DateTime.UtcNow); }
            catch { return false; }
        });

        _onStateChanged = pluginInterface.GetIpcProvider<bool, object>("Daedalus.OnStateChanged");

        _log.Info("Daedalus IPC initialized (v{0})", _version);
    }

    #region Basic Endpoints

    private void Test()
    {
    }

    private void SetEnabled(bool enabled)
    {
        if (_configuration.Enabled != enabled)
        {
            _configuration.SetEnabledByUser(enabled);
            _saveConfiguration();

            try
            {
                _onStateChanged.SendMessage(enabled);
            }
            catch (Exception ex)
            {
                _log.Warning(ex, "Failed to send OnStateChanged event");
            }

            var status = enabled ? "enabled" : "disabled";
            _log.Info($"Daedalus {status} via IPC");
        }
    }

    private bool IsEnabled()
    {
        return _configuration.Enabled;
    }

    /// <summary>
    /// True when the user switched Daedalus off, so it will not fight even for an automation plugin.
    /// Differs from <c>!IsEnabled</c>: the switch starts off on a fresh install, and automation still drives combat then.
    /// </summary>
    private bool IsDisabledByUser() => DisabledByUser(_configuration);

    internal static bool DisabledByUser(Configuration configuration)
        => !configuration.Enabled && configuration.AutomationSuppressedByDisable;

    #endregion

    #region Extended Endpoints

    private string GetVersion()
    {
        return _version;
    }

    private string GetActiveRotation()
    {
        var manager = _getRotationManager();
        return manager?.ActiveRotation?.Name ?? string.Empty;
    }

    private uint[] GetSupportedJobs()
    {
        var manager = _getRotationManager();
        if (manager == null)
            return Array.Empty<uint>();

        var jobSet = new System.Collections.Generic.HashSet<uint>();
        foreach (var rotation in manager.RegisteredRotations)
        {
            foreach (var jobId in rotation.SupportedJobIds)
            {
                jobSet.Add(jobId);
            }
        }
        return jobSet.ToArray();
    }

    #endregion

    #region Targeting

    /// <summary>
    /// Lets an automation plugin claim a hard-target write so the manual-control grace does not read it as a user click.
    /// Call immediately before writing the target: the claim holds for one second.
    /// </summary>
    private void RecordExternalTargetWrite(ulong targetId)
    {
        ManualControlGrace.RecordOwnWrite(targetId);
    }

    #endregion

    /// <summary>For enabled-state changes that did not come through IPC (UI, command).</summary>
    public void NotifyStateChanged(bool enabled)
    {
        try
        {
            _onStateChanged.SendMessage(enabled);
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "Failed to send OnStateChanged event");
        }
    }

    public void Dispose()
    {
        _test.UnregisterAction();
        _setEnabled.UnregisterAction();
        _isEnabled.UnregisterFunc();
        _isDisabledByUser.UnregisterFunc();
        _getVersion.UnregisterFunc();
        _getActiveRotation.UnregisterFunc();
        _getSupportedJobs.UnregisterFunc();
        _recordExternalTargetWrite.UnregisterAction();
        _holdActions.UnregisterFunc();
        _isHoldingActions.UnregisterFunc();

        // _onStateChanged is send-only; Dalamud releases it on unload.

        _log.Info("Daedalus IPC disposed");
    }
}

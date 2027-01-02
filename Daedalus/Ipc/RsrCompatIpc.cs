using System;
using System.Linq;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Daedalus.Ipc;

/// <summary>
/// Registers RSR's <c>RotationSolverReborn.Test</c> and <c>RotationSolverReborn.ChangeOperatingMode</c>
/// gates so plugins that drive RSR (Questionable's combat module: Manual on fight start, Off on fight end)
/// drive Daedalus instead. Those plugins pick the hard target themselves.
/// </summary>
/// <remarks>
/// The override is never persisted, so a crash cannot leave the rotation on. Registration is skipped
/// while the real RSR is loaded: call gate names are global.
/// </remarks>
public sealed class RsrCompatIpc : IDisposable
{
    private const string RsrInternalName = "RotationSolverReborn";

    /// <summary>RSR ActionUpdater event gates (EzIPC naming), read by positional-following movement plugins. Never rename.</summary>
    public const string NextGcdActionChangedGate = "RotationSolverReborn.ActionUpdater.NextGCDActionChanged";
    public const string NextActionChangedGate = "RotationSolverReborn.ActionUpdater.NextActionChanged";

    /// <summary>
    /// Mirror of RSR's <c>StateCommandType</c>: names and values must match RSR, since callers declare
    /// their own copy and Dalamud converts by serialized value. Never reorder or insert members.
    /// </summary>
    public enum StateCommandType : byte
    {
        Off,
        Auto,
        TargetOnly,
        Manual,
        AutoDuty,
        Henched,
    }

    // BNpcName ids: 541 striking dummy (as RSR's ObjectHelper.IsDummy), 13078 timeworn striking dummy.
    private static readonly uint[] TrainingDummyNameIds = [541, 13078];

    private readonly Configuration _configuration;
    private readonly IPluginLog _log;

    private readonly ICallGateProvider<string, object>? _test;
    private readonly ICallGateProvider<StateCommandType, object>? _changeOperatingMode;

    // Carry the anticipated positional finisher's action id; subscribers derive flank or rear from it.
    private readonly ICallGateProvider<uint, object>? _nextGcdActionChanged;
    private readonly ICallGateProvider<uint, object>? _nextActionChanged;
    private uint _lastBroadcastActionId;

    public bool Registered { get; }

    /// <summary>Fired on the IPC caller's thread.</summary>
    public event Action<bool>? OverrideChanged;

    public RsrCompatIpc(IDalamudPluginInterface pluginInterface, Configuration configuration, IPluginLog log)
    {
        _configuration = configuration;
        _log = log;

        if (IsRealRsrLoaded(pluginInterface))
        {
            _log.Warning("RotationSolverReborn is loaded — skipping RSR-compat IPC registration (quest plugins will drive RSR, not Daedalus).");
            return;
        }

        try
        {
            _test = pluginInterface.GetIpcProvider<string, object>("RotationSolverReborn.Test");
            _test.RegisterAction(Test);

            _changeOperatingMode = pluginInterface.GetIpcProvider<StateCommandType, object>("RotationSolverReborn.ChangeOperatingMode");
            _changeOperatingMode.RegisterAction(ChangeOperatingMode);

            // Send-only event gates.
            _nextGcdActionChanged = pluginInterface.GetIpcProvider<uint, object>(NextGcdActionChangedGate);
            _nextActionChanged = pluginInterface.GetIpcProvider<uint, object>(NextActionChangedGate);

            Registered = true;
            _log.Info("RSR-compat IPC registered (RotationSolverReborn.Test / .ChangeOperatingMode) — quest plugins can drive Daedalus.");
        }
        catch (Exception ex)
        {
            _log.Warning(ex, "Failed to register RSR-compat IPC gates; quest-plugin integration disabled.");
            _test = null;
            _changeOperatingMode = null;
        }
    }

    /// <summary>Sent only on change; 0 means no anticipated action and clears the consumer's positional.</summary>
    public void PublishNextGcd(uint actionId)
    {
        if (!Registered || actionId == _lastBroadcastActionId)
            return;

        _lastBroadcastActionId = actionId;
        try
        {
            _nextGcdActionChanged?.SendMessage(actionId);
            _nextActionChanged?.SendMessage(actionId);
        }
        catch
        {
            // A subscriber threw; keep it out of the rotation frame.
        }
    }

    /// <summary>Whether the rotation should run in this mode; TargetOnly performs no actions.</summary>
    public static bool MapsToEnabled(StateCommandType stateCommand)
    {
        return stateCommand switch
        {
            StateCommandType.Off => false,
            StateCommandType.TargetOnly => false,
            _ => true,
        };
    }

    /// <summary>Quest-driven combat must never grind on a striking dummy.</summary>
    public static bool IsTrainingDummy(uint nameId)
    {
        return Array.IndexOf(TrainingDummyNameIds, nameId) >= 0;
    }

    private void Test(string param)
    {
        // Questionable's availability probe.
        _log.Debug("RSR-compat IPC Test called. Param: {0}", param);
    }

    private void ChangeOperatingMode(StateCommandType stateCommand)
    {
        var enable = MapsToEnabled(stateCommand);
        _log.Debug("RSR-compat IPC ChangeOperatingMode: {0} -> override {1}", stateCommand, enable ? "on" : "off");

        if (_configuration.ExternalCombatOverride == enable)
            return;

        _configuration.ExternalCombatOverride = enable;
        ExternalCombatOverrideState.Source = enable ? "Quest" : "";
        OverrideChanged?.Invoke(enable);
    }

    private static bool IsRealRsrLoaded(IDalamudPluginInterface pluginInterface)
    {
        try
        {
            return pluginInterface.InstalledPlugins.Any(p =>
                p.InternalName.Equals(RsrInternalName, StringComparison.OrdinalIgnoreCase) && p.IsLoaded);
        }
        catch
        {
            return false;
        }
    }

    public void Dispose()
    {
        _configuration.ExternalCombatOverride = false;
        ExternalCombatOverrideState.Source = "";
        _test?.UnregisterAction();
        _changeOperatingMode?.UnregisterAction();
    }
}

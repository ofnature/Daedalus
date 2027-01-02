using System;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// Navmesh IPC adapter for vnavmesh or Ariadne (same call shapes under <c>Ariadne.*</c>); fails open.
/// Only movement calls follow the choice. The floor query stays on <c>vnavmesh.*</c>, which Ariadne's
/// compatibility gates also answer, because Ariadne's own version returns a task.
/// </summary>
public sealed class VNavService : IVNavService
{
    private const float DefaultFloorQueryHalfExtent = 1f;

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly IPluginLog? _log;
    private readonly Func<Daedalus.Config.NavmeshPlugin> _choice;

    private sealed class Gates
    {
        public ICallGateSubscriber<bool>? NavIsReady;
        public ICallGateSubscriber<bool>? PathIsRunning;
        public ICallGateSubscriber<bool>? PathfindInProgress;
        public ICallGateSubscriber<Vector3, bool, bool>? PathfindAndMoveTo;
        public ICallGateSubscriber<Vector3, bool, float, bool>? PathfindAndMoveCloseTo;
        public ICallGateSubscriber<object>? PathStop;
    }

    private readonly System.Collections.Generic.Dictionary<string, Gates> _gates = new();
    private ICallGateSubscriber<Vector3, bool, float, Vector3?>? _queryPointOnFloor;

    // Kept so a setting switch mid-path still stops the walk the old plugin is running.
    private string? _lastMover;

    /// <summary>Static because the settings page reads it.</summary>
    public static string ActivePlugin { get; private set; } = Daedalus.Config.NavmeshPluginChoice.VnavmeshName;

    public VNavService(IDalamudPluginInterface pluginInterface, IPluginLog? log = null,
        Func<Daedalus.Config.NavmeshPlugin>? choice = null)
    {
        _pluginInterface = pluginInterface;
        _log = log;
        _choice = choice ?? (() => Daedalus.Config.NavmeshPlugin.Vnavmesh);
    }

    private string Mover
    {
        get
        {
            var name = Daedalus.Config.NavmeshPluginChoice.Resolve(_choice(), AriadneLoaded);
            ActivePlugin = name;
            return name;
        }
    }

    // Cached for a second: the check walks the installed-plugin list and movement asks several times a frame.
    private bool _ariadneLoaded;
    private long? _ariadneCheckedAt;

    /// <summary>Due when never checked or a second has passed. Nullable because <c>now - long.MinValue</c> overflows.</summary>
    internal static bool AriadneCheckDue(long now, long? lastChecked) => lastChecked is not { } last || now - last >= 1000;

    private bool AriadneLoaded
    {
        get
        {
            var now = Environment.TickCount64;
            if (AriadneCheckDue(now, _ariadneCheckedAt))
            {
                _ariadneLoaded = IsPluginLoaded(Daedalus.Config.NavmeshPluginChoice.AriadneName);
                _ariadneCheckedAt = now;
            }
            return _ariadneLoaded;
        }
    }

    private Gates GatesFor(string plugin)
    {
        if (!_gates.TryGetValue(plugin, out var g))
        {
            var p = plugin + ".";
            g = new Gates
            {
                NavIsReady = _pluginInterface.GetIpcSubscriber<bool>(p + "Nav.IsReady"),
                PathIsRunning = _pluginInterface.GetIpcSubscriber<bool>(p + "Path.IsRunning"),
                PathfindInProgress = _pluginInterface.GetIpcSubscriber<bool>(p + "SimpleMove.PathfindInProgress"),
                PathfindAndMoveTo = _pluginInterface.GetIpcSubscriber<Vector3, bool, bool>(p + "SimpleMove.PathfindAndMoveTo"),
                PathfindAndMoveCloseTo = _pluginInterface.GetIpcSubscriber<Vector3, bool, float, bool>(p + "SimpleMove.PathfindAndMoveCloseTo"),
                PathStop = _pluginInterface.GetIpcSubscriber<object>(p + "Path.Stop"),
            };
            _gates[plugin] = g;
        }
        return g;
    }

    private Gates Current => GatesFor(Mover);

    public bool IsAvailable => IsPluginLoaded(Mover);

    public bool IsNavReady => TryInvoke(() => Current.NavIsReady?.InvokeFunc() ?? false);

    public bool IsPathRunning => TryInvoke(() => Current.PathIsRunning?.InvokeFunc() ?? false);

    public bool IsPathfindInProgress => TryInvoke(() => Current.PathfindInProgress?.InvokeFunc() ?? false);

    public VNavMoveResult PathfindAndMoveTo(Vector3 destination, bool fly = false)
    {
        if (!IsAvailable)
            return VNavMoveResult.PluginUnavailable;

        if (!IsNavReady)
            return VNavMoveResult.NavmeshNotReady;

        _lastMover = Mover;

        try
        {
            return Current.PathfindAndMoveTo?.InvokeFunc(destination, fly) == true
                ? VNavMoveResult.Queued
                : VNavMoveResult.Busy;
        }
        catch (Exception ex)
        {
            _log?.Warning(ex, "[VNavService] PathfindAndMoveTo failed.");
            return VNavMoveResult.PluginUnavailable;
        }
    }

    public VNavMoveResult PathfindAndMoveCloseTo(Vector3 destination, float toleranceYalms, bool fly = false)
    {
        if (!IsAvailable)
            return VNavMoveResult.PluginUnavailable;

        if (!IsNavReady)
            return VNavMoveResult.NavmeshNotReady;

        _lastMover = Mover;

        try
        {
            return Current.PathfindAndMoveCloseTo?.InvokeFunc(destination, fly, toleranceYalms) == true
                ? VNavMoveResult.Queued
                : VNavMoveResult.Busy;
        }
        catch (Exception ex)
        {
            // Older vnavmesh builds lack SimpleMove.PathfindAndMoveCloseTo.
            _log?.Warning(ex, "[VNavService] PathfindAndMoveCloseTo unavailable — falling back to PathfindAndMoveTo.");
            return PathfindAndMoveTo(destination, fly);
        }
    }

    public void Stop()
    {
        if (_lastMover is { } last && last != Mover && IsPluginLoaded(last))
            TryInvoke(() => GatesFor(last).PathStop?.InvokeAction());

        if (!IsAvailable)
            return;

        TryInvoke(() => Current.PathStop?.InvokeAction());
    }

    public Vector3 SnapToFloor(Vector3 position)
    {
        if (!IsFloorQueryAvailable)
            return position;

        EnsureSubscribers();

        try
        {
            var snapped = _queryPointOnFloor?.InvokeFunc(position, false, DefaultFloorQueryHalfExtent);
            return snapped ?? position;
        }
        catch (Exception ex)
        {
            _log?.Debug(ex, "[VNavService] SnapToFloor failed; using raw position.");
            return position;
        }
    }

    public bool TryGetFloorPoint(Vector3 position, out Vector3 floor)
    {
        floor = position;
        if (!IsFloorQueryAvailable)
            return false;

        EnsureSubscribers();

        try
        {
            var snapped = _queryPointOnFloor?.InvokeFunc(position, false, DefaultFloorQueryHalfExtent);
            if (snapped is not { } value)
                return false;

            floor = value;
            return true;
        }
        catch (Exception ex)
        {
            _log?.Debug(ex, "[VNavService] TryGetFloorPoint failed.");
            return false;
        }
    }

    private bool IsFloorQueryAvailable =>
        IsPluginLoaded(Daedalus.Config.NavmeshPluginChoice.VnavmeshName)
        || IsPluginLoaded(Daedalus.Config.NavmeshPluginChoice.AriadneName);

    private void EnsureSubscribers()
    {
        _queryPointOnFloor ??= _pluginInterface.GetIpcSubscriber<Vector3, bool, float, Vector3?>("vnavmesh.Query.Mesh.PointOnFloor");
    }

    private bool IsPluginLoaded(string internalName)
    {
        return _pluginInterface.InstalledPlugins.Any(p =>
            (p.InternalName.Equals(internalName, StringComparison.OrdinalIgnoreCase)
             || p.Name.Equals(internalName, StringComparison.OrdinalIgnoreCase))
            && p.IsLoaded);
    }

    private static T TryInvoke<T>(Func<T> func, T fallback = default!)
    {
        try
        {
            return func();
        }
        catch
        {
            return fallback;
        }
    }

    private static void TryInvoke(System.Action action)
    {
        try
        {
            action();
        }
        catch
        {
        }
    }
}

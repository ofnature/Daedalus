using System;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// Minerva IPC adapter for the <see cref="IBossModSafetyService"/> questions; fails open throughout.
/// Minerva answers "can I stand here and cast for N seconds" rather than BMR's "is that position safe",
/// so some members are approximations, noted on each.
/// </summary>
public sealed class MinervaSafetyService : IBossModSafetyService
{
    private const string PluginInternalName = "Minerva";

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly IPluginLog? _log;

    private ICallGateSubscriber<bool>? _mustNotMove;
    private ICallGateSubscriber<float>? _maxCastTime;
    private ICallGateSubscriber<float>? _secondsUntilMustNotAct;
    private ICallGateSubscriber<float>? _secondsUntilMustNotMove;
    private ICallGateSubscriber<float>? _secondsUntilRaidwide;
    private ICallGateSubscriber<bool>? _isSteering;
    private ICallGateSubscriber<int, double, bool>? _requestPositional;
    private ICallGateSubscriber<double, bool>? _requestHold;
    private ICallGateSubscriber<Vector3, float, double, bool>? _requestStandNear;

    private float _snapshotMustNotMoveIn = float.MaxValue;

    public MinervaSafetyService(IDalamudPluginInterface pluginInterface, IPluginLog? log = null)
    {
        _pluginInterface = pluginInterface;
        _log = log;
    }

    public bool IsAvailable => IsPluginLoaded(PluginInternalName);

    /// <summary>
    /// Reader of the shared-data flag <c>minerva.MustNotTurn</c> (bool[1]), true while a gaze constrains facing.
    /// Whichever plugin creates the array first owns it; with Minerva absent it stays false.
    /// </summary>
    public Func<bool> MustNotTurnReader()
    {
        var flag = _pluginInterface.GetOrCreateData<bool[]>("minerva.MustNotTurn", () => new[] { false });
        return () => flag.Length != 0 && flag[0];
    }

    /// <summary>
    /// Reader of the shared-data flag <c>minerva.MustNotAct</c> (bool[1]), true while any action would punish.
    /// It rises before the status (Pyretic shows about half a second after the cast resolves).
    /// </summary>
    public Func<bool> MustNotActReader()
    {
        var flag = _pluginInterface.GetOrCreateData<bool[]>("minerva.MustNotAct", () => new[] { false });
        return () => flag.Length != 0 && flag[0];
    }

    /// <summary>Approximation: Minerva has no next-damage gate, so this is the lead time before acting is punished.</summary>
    public float NextDamageInSeconds => ReadSeconds(EnsureSecondsUntilMustNotAct());

    public float NextRaidwideInSeconds
        => ReadSeconds(Ensure(ref _secondsUntilRaidwide, "Minerva.Hints.SecondsUntilRaidwide"));

    /// <summary>Approximation: the lead time before movement is punished.</summary>
    public float ForbiddenZoneActivationInSeconds => ReadSeconds(EnsureSecondsUntilMustNotMove());

    /// <summary>Approximation: Minerva publishes no count, so 1 while movement is punished; callers only test for any.</summary>
    public int ForbiddenZonesCount => ReadMustNotMove() ? 1 : 0;

    /// <summary><c>Minerva.IsSteering</c>; Minerva also moves for positionals, so Daedalus's own hop stands down.</summary>
    public bool IsBmrNavigating => ReadBool(ref _isSteering, "Minerva.IsSteering");

    /// <summary>
    /// <c>Minerva.RequestPositional</c>, mask Front 1, Flank 2, Rear 4. Expires on its own, so re-assert every frame
    /// the side is wanted. False when Minerva is absent.
    /// </summary>
    public bool RequestPositional(int mask, double seconds)
    {
        if (!IsAvailable)
            return false;

        try
        {
            return (_requestPositional ??= _pluginInterface
                .GetIpcSubscriber<int, double, bool>("Minerva.RequestPositional")).InvokeFunc(mask, seconds);
        }
        catch
        {
            return false;
        }
    }

    public bool RequestHold(double seconds)
    {
        if (!IsAvailable)
            return false;

        try
        {
            return (_requestHold ??= _pluginInterface
                .GetIpcSubscriber<double, bool>("Minerva.RequestHold")).InvokeFunc(seconds);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// <c>Minerva.RequestStandNear</c>: keep this toon within <paramref name="range"/> yalms of a point, replacing
    /// the uptime goal. Timed and re-asserted; 0 releases. False when Minerva or the endpoint is absent.
    /// </summary>
    public bool RequestStandNear(Vector3 point, float range, double seconds)
    {
        if (!IsAvailable)
            return false;

        try
        {
            return (_requestStandNear ??= _pluginInterface
                .GetIpcSubscriber<Vector3, float, double, bool>("Minerva.RequestStandNear")).InvokeFunc(point, range, seconds);
        }
        catch
        {
            return false;
        }
    }

    private bool ReadBool(ref ICallGateSubscriber<bool>? slot, string name)
    {
        if (!IsAvailable)
            return false;

        try
        {
            return (slot ??= _pluginInterface.GetIpcSubscriber<bool>(name)).InvokeFunc();
        }
        catch
        {
            return false;
        }
    }

    public Vector3? BmrNaviTarget => null;

    private ICallGateSubscriber<ulong[]>? _forbiddenTargets;
    private ICallGateSubscriber<ulong[]>? _priorityTargets;
    private ICallGateSubscriber<bool>? _isConnected;
    private ICallGateSubscriber<string>? _activeModule;

    /// <summary><c>Minerva.ActiveModule</c>, read only while <c>Minerva.IsConnected</c>.</summary>
    public string FightModuleName
    {
        get
        {
            if (!ReadBool(ref _isConnected, "Minerva.IsConnected"))
                return "";
            try
            {
                return (_activeModule ??= _pluginInterface.GetIpcSubscriber<string>("Minerva.ActiveModule")).InvokeFunc() ?? "";
            }
            catch
            {
                return "";
            }
        }
    }

    private ICallGateSubscriber<ulong>? _interactTarget;
    private ICallGateSubscriber<bool>? _wantSprint;

    /// <summary><c>Minerva.Hints.WantSprint</c>: the dodge is too long to walk before the ground fires.</summary>
    public bool WantSprint => ReadBool(ref _wantSprint, "Minerva.Hints.WantSprint");
    private ICallGateSubscriber<ulong>? _pullTarget;

    /// <summary><c>Minerva.Hints.InteractTarget</c>: the object the fight needs this toon to click; 0 for none.</summary>
    public ulong InteractTargetId => ReadId(ref _interactTarget, "Minerva.Hints.InteractTarget");

    public ulong PullTargetId => ReadId(ref _pullTarget, "Minerva.Hints.PullTarget");

    // Tuple shape is the wire contract of Minerva.Hints.RoleplayActions.
    private ICallGateSubscriber<(uint, ulong, float, Vector3, float)[]>? _roleplayActions;

    public Daedalus.Rotation.Roleplay.RoleplayRequest[] RoleplayActions
    {
        get
        {
            if (!IsAvailable)
                return [];
            try
            {
                var raw = (_roleplayActions ??= _pluginInterface.GetIpcSubscriber<(uint, ulong, float, Vector3, float)[]>(
                    "Minerva.Hints.RoleplayActions")).InvokeFunc();
                if (raw is not { Length: > 0 })
                    return [];
                var requests = new Daedalus.Rotation.Roleplay.RoleplayRequest[raw.Length];
                for (var i = 0; i < raw.Length; ++i)
                    requests[i] = new(raw[i].Item1, raw[i].Item2, raw[i].Item3, raw[i].Item4, raw[i].Item5);
                return requests;
            }
            catch
            {
                return [];
            }
        }
    }

    private ulong ReadId(ref ICallGateSubscriber<ulong>? slot, string name)
    {
        if (!IsAvailable)
            return 0;

        try
        {
            return (slot ??= _pluginInterface.GetIpcSubscriber<ulong>(name)).InvokeFunc();
        }
        catch
        {
            return 0;
        }
    }

    public ulong[] ForbiddenTargets => ReadIds(ref _forbiddenTargets, "Minerva.Hints.ForbiddenTargets");

    public ulong[] PriorityTargets => ReadIds(ref _priorityTargets, "Minerva.Hints.PriorityTargets");

    private ulong[] ReadIds(ref ICallGateSubscriber<ulong[]>? slot, string name)
    {
        if (!IsAvailable)
            return [];

        try
        {
            return (slot ??= _pluginInterface.GetIpcSubscriber<ulong[]>(name)).InvokeFunc() ?? [];
        }
        catch
        {
            return [];
        }
    }

    public void BeginUpdateSnapshot()
        => _snapshotMustNotMoveIn = ForbiddenZoneActivationInSeconds;

    /// <summary>True when the time until movement is punished dropped since the snapshot.</summary>
    public bool ShouldAbortMovement()
    {
        if (!IsAvailable)
            return false;

        var now = ForbiddenZoneActivationInSeconds;
        return now < _snapshotMustNotMoveIn - PositionalMovementConstants.TelegraphAbortEpsilonSeconds;
    }

    /// <summary>
    /// Unsafe when <c>Minerva.Hints.IsPositionSafe</c> forbids the destination. The time budget comes from
    /// <c>Minerva.MaxCastTime</c>, which is exact only for the spot the player stands on.
    /// </summary>
    public PositionSafety QueryPositionSafety(
        Vector3 destination,
        float imminentWindowSeconds = PositionalMovementConstants.DefaultImminentWindowSeconds)
    {
        if (!IsAvailable)
            return PositionSafety.Safe;

        if (!ReadPositionSafe(destination))
            return PositionSafety.Unsafe;

        var castable = ReadSeconds(EnsureMaxCastTime());
        if (castable >= imminentWindowSeconds)
            return PositionSafety.Safe;

        // Standing here is already punished, versus merely about to be.
        return ReadMustNotMove() ? PositionSafety.Unsafe : PositionSafety.Imminent;
    }

    public bool IsSegmentSafe(Vector3 from, Vector3 to)
    {
        if (!IsAvailable)
            return true;

        try
        {
            return (_isDashSafe ??= _pluginInterface.GetIpcSubscriber<Vector3, Vector3, bool>("Minerva.Hints.IsDashSafe")).InvokeFunc(from, to);
        }
        catch
        {
            return true;
        }
    }

    private ICallGateSubscriber<Vector3, bool>? _isPositionSafe;
    private ICallGateSubscriber<Vector3, Vector3, bool>? _isDashSafe;

    private bool ReadPositionSafe(Vector3 destination)
    {
        try
        {
            return (_isPositionSafe ??= _pluginInterface.GetIpcSubscriber<Vector3, bool>("Minerva.Hints.IsPositionSafe")).InvokeFunc(destination);
        }
        catch
        {
            return true;
        }
    }

    private bool ReadMustNotMove()
    {
        if (!IsAvailable)
            return false;

        try
        {
            return (_mustNotMove ??= _pluginInterface
                .GetIpcSubscriber<bool>("Minerva.MustNotMove")).InvokeFunc();
        }
        catch
        {
            return false;
        }
    }

    private ICallGateSubscriber<float>? EnsureMaxCastTime()
        => Ensure(ref _maxCastTime, "Minerva.MaxCastTime");

    private ICallGateSubscriber<float>? EnsureSecondsUntilMustNotAct()
        => Ensure(ref _secondsUntilMustNotAct, "Minerva.SecondsUntilMustNotAct");

    private ICallGateSubscriber<float>? EnsureSecondsUntilMustNotMove()
        => Ensure(ref _secondsUntilMustNotMove, "Minerva.SecondsUntilMustNotMove");

    private ICallGateSubscriber<float>? Ensure(ref ICallGateSubscriber<float>? slot, string name)
    {
        if (!IsAvailable)
            return null;

        try
        {
            return slot ??= _pluginInterface.GetIpcSubscriber<float>(name);
        }
        catch (Exception ex)
        {
            _log?.Debug(ex, "Minerva: could not subscribe to {Gate}", name);
            return null;
        }
    }

    // Minerva reports "nothing pending" as NaN and "no limit" as MaxValue; both become MaxValue.
    private float ReadSeconds(ICallGateSubscriber<float>? gate)
    {
        if (gate is null)
            return float.MaxValue;

        try
        {
            var v = gate.InvokeFunc();
            return float.IsNaN(v) ? float.MaxValue : v;
        }
        catch
        {
            return float.MaxValue;
        }
    }

    private bool IsPluginLoaded(string internalName)
    {
        return _pluginInterface.InstalledPlugins.Any(p =>
            (p.InternalName.Equals(internalName, StringComparison.OrdinalIgnoreCase)
             || p.Name.Equals(internalName, StringComparison.OrdinalIgnoreCase))
            && p.IsLoaded);
    }
}

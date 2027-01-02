using System;
using Daedalus.Config;
using Dalamud.Plugin;
using Dalamud.Plugin.Ipc;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// Pauses the mechanics engine's movement while a cast bar is up and no danger lands before it ends,
/// so the engine does not step in and interrupt the cast.
/// BMR's pause is a persisted config value (AIConfig.ForbidMovement), so every path releases it:
/// cast end, danger, IPC error, dispose, and a watchdog.
/// </summary>
public sealed class CastMovementHoldService : IDisposable
{
    /// <summary>Watchdog limit; the longest legitimate cast is a ~5s teleport.</summary>
    public const float MaxHoldSeconds = 8f;

    /// <summary>Minerva's hold is asked for per frame; the slack covers a dropped frame.</summary>
    private const double MinervaHoldSlackSeconds = 0.5d;

    private readonly Func<BossHandling> _engine;
    private readonly Func<double, bool> _minervaHold;

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly Configuration _configuration;
    private readonly IBossModSafetyService _bossModSafety;
    private readonly IObjectTable _objectTable;
    private readonly IPluginLog _log;

    private ICallGateSubscriber<bool, object>? _pauseMovement;

    private bool _wePaused;
    private DateTime _holdStartUtc;
    private bool _watchdogTrippedThisCast;
    private bool _startupStaleHoldCleared;

    // Test seams.
    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;
    internal Action<bool>? PauseInvokerOverride;

    public string Status { get; private set; } = "idle";

    public CastMovementHoldService(
        IDalamudPluginInterface pluginInterface,
        Configuration configuration,
        IBossModSafetyService bossModSafety,
        IObjectTable objectTable,
        IPluginLog log,
        Func<BossHandling>? engine = null,
        Func<double, bool>? minervaHold = null)
    {
        _pluginInterface = pluginInterface;
        _configuration = configuration;
        _bossModSafety = bossModSafety;
        _objectTable = objectTable;
        _log = log;
        _engine = engine ?? (() => BossHandling.BossMod);
        _minervaHold = minervaHold ?? (_ => false);
    }

    private bool MinervaEngine => _engine() == BossHandling.Minerva;

    /// <summary>Framework-thread tick.</summary>
    public void Update()
    {
        // A crash during a hold leaves BMR's persisted pause set, so clear it once per plugin lifetime.
        // One attempt only: BMR builds without the endpoint fail every time.
        if (!_startupStaleHoldCleared && !MinervaEngine && _bossModSafety.IsAvailable)
        {
            SetPaused(false);
            _startupStaleHoldCleared = true;
        }

        var player = _objectTable.LocalPlayer;
        var casting = player is { IsCasting: true };
        if (!casting)
            _watchdogTrippedThisCast = false;

        var castRemaining = casting
            ? MathF.Max(0f, player!.TotalCastTime - player.CurrentCastTime)
            : 0f;

        var hold = _configuration.Nav.HoldBmrMovementWhileCasting
            && casting
            && !_watchdogTrippedThisCast
            && _bossModSafety.IsAvailable
            && CastHoldRules.ShouldHold(
                castRemaining,
                _bossModSafety.NextDamageInSeconds,
                _bossModSafety.ForbiddenZoneActivationInSeconds,
                _bossModSafety.ForbiddenZonesCount);

        if (hold && _wePaused && (UtcNow() - _holdStartUtc).TotalSeconds > MaxHoldSeconds)
        {
            // Latched off until this cast ends.
            _watchdogTrippedThisCast = true;
            hold = false;
            _log.Warning("[CastMovementHold] watchdog released a {0:F1}s hold — check cast detection.",
                (UtcNow() - _holdStartUtc).TotalSeconds);
        }

        if (MinervaEngine)
        {
            // Minerva's hold is timed: re-asked every frame the cast needs it, released with 0.
            // Danger still moves the character under it.
            if (hold)
            {
                if (!_wePaused)
                    _holdStartUtc = UtcNow();
                _wePaused = _minervaHold(castRemaining + MinervaHoldSlackSeconds);
            }
            else if (_wePaused)
            {
                _minervaHold(0d);
                _wePaused = false;
            }
        }
        else if (hold && !_wePaused)
        {
            if (SetPaused(true))
            {
                _wePaused = true;
                _holdStartUtc = UtcNow();
            }
        }
        else if (!hold && _wePaused)
        {
            SetPaused(false);
            _wePaused = false;
        }

        Status = _wePaused
            ? $"holding {(MinervaEngine ? "Minerva" : "BMR")} ({castRemaining:F1}s cast left)"
            : casting ? "casting (no hold needed)" : "idle";
    }

    private bool SetPaused(bool paused)
    {
        // Dispose and the stale-hold path come through here too; on Minerva they mean "release".
        if (MinervaEngine)
            return _minervaHold(paused ? MinervaHoldSlackSeconds : 0d);

        try
        {
            if (PauseInvokerOverride is { } seam)
            {
                seam(paused);
                return true;
            }

            _pauseMovement ??= _pluginInterface.GetIpcSubscriber<bool, object>("BossMod.AI.PauseMovement");
            _pauseMovement.InvokeAction(paused);
            return true;
        }
        catch (Exception ex)
        {
            _log.Debug(ex, "[CastMovementHold] AI.PauseMovement({0}) failed.", paused);
            return false;
        }
    }

    public void Dispose()
    {
        if (_wePaused)
        {
            SetPaused(false);
            _wePaused = false;
        }
    }
}

public static class CastHoldRules
{
    /// <summary>Calm required beyond the cast end: BMR needs time to path after release.</summary>
    public const float DangerBufferSeconds = 1.5f;

    public static bool ShouldHold(
        float castRemainingSeconds,
        float nextDamageInSeconds,
        float forbiddenZoneActivationInSeconds,
        int forbiddenZonesCount,
        float dangerBufferSeconds = DangerBufferSeconds)
    {
        var horizon = castRemainingSeconds + dangerBufferSeconds;

        if (nextDamageInSeconds <= horizon)
            return false;

        if (forbiddenZonesCount > 0 && forbiddenZoneActivationInSeconds <= horizon)
            return false;

        return true;
    }
}

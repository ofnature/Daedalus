using System;
using System.Numerics;

namespace Daedalus.Services.Positional.Navigation;

/// <summary>
/// Decorator over <see cref="IVNavService"/> that yields to BossMod: BMR steering or imminent danger stops
/// our own path and denies submissions until calm plus a regrab cooldown. Churn rules apply with or without BMR.
/// <c>Stop()</c> is never gated, and foreign paths (AutoDuty, manual /vnav) are never stopped.
/// </summary>
public sealed class MovementArbiter : IMovementArbiter
{
    private readonly IVNavService _inner;
    private readonly IBossModSafetyService _bossMod;
    private readonly Func<bool> _yieldEnabled;
    private readonly Func<DateTime> _utcNow;
    private readonly Daedalus.Services.Debug.DebugLogService? _debugLog;

    private bool _dangerThisFrame;
    private bool _dangerLastFrame;
    private bool _steeringThisFrame;
    private bool _realDangerThisFrame;
    private bool _rawDangerLastFrame;
    private bool _escalatedSinceGrant;
    private int _zonesThisFrame;
    private DateTime _lastNavigatingUtc = DateTime.MinValue;
    private DateTime _lastDangerUtc = DateTime.MinValue;
    private DateTime _lastRealDangerUtc = DateTime.MinValue;
    private DateTime _lastQueuedUtc = DateTime.MinValue;
    private Vector3 _lastDestination;
    private bool _weIssuedActivePath;
    private MovementIntent _lastGrantIntent = MovementIntent.MaxMelee;

    // Staggered mechanics have calm gaps longer than the base cooldown, and a regrab mid-sequence freezes BMR's
    // next dodge (BMR defers to vNav). Each grant danger interrupts doubles it, capped; sustained calm resets it.
    private float _regrabCooldownSeconds = PositionalMovementConstants.BmrRegrabCooldownSeconds;

    public MovementArbiter(
        IVNavService inner,
        IBossModSafetyService bossMod,
        Func<bool> yieldEnabled,
        Func<DateTime>? utcNow = null,
        Daedalus.Services.Debug.DebugLogService? debugLog = null)
    {
        _inner = inner;
        _bossMod = bossMod;
        _yieldEnabled = yieldEnabled;
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
        _debugLog = debugLog;
    }

    public MovementArbiterSnapshot Snapshot { get; private set; }

    public bool IsExternalMovementActive { get; private set; }

    public bool IsAvailable => _inner.IsAvailable;
    public bool IsNavReady => _inner.IsNavReady;
    public bool IsPathRunning => _inner.IsPathRunning;
    public bool IsPathfindInProgress => _inner.IsPathfindInProgress;
    public Vector3 SnapToFloor(Vector3 position) => _inner.SnapToFloor(position);
    public bool TryGetFloorPoint(Vector3 position, out Vector3 floor) => _inner.TryGetFloorPoint(position, out floor);

    public void BeginFrame()
    {
        var now = _utcNow();

        // Once the granted path finishes, the next running path is foreign.
        if (_weIssuedActivePath && !_inner.IsPathRunning && !_inner.IsPathfindInProgress)
            _weIssuedActivePath = false;

        var yieldActive = _bossMod.IsAvailable && _yieldEnabled();
        var zones = yieldActive ? _bossMod.ForbiddenZonesCount : 0;
        var navigating = yieldActive && _bossMod.IsBmrNavigating;
        var nextDamageIn = yieldActive ? _bossMod.NextDamageInSeconds : float.MaxValue;
        var forbiddenIn = yieldActive ? _bossMod.ForbiddenZoneActivationInSeconds : float.MaxValue;

        // Raw IsNavigating flickers within ~300ms while BMR adjusts follow distance, so it is debounced.
        if (navigating)
            _lastNavigatingUtc = now;
        var bmrSteering = navigating
            || (_lastNavigatingUtc > DateTime.MinValue
                && (now - _lastNavigatingUtc).TotalSeconds < PositionalMovementConstants.BmrSteeringStickySeconds);

        // Not ForbiddenZonesCount > 0: zones appear at cast start, 5-7s before activation on trash.
        // Real danger is kept apart from steering because positional arcs may run while BMR merely steers.
        _realDangerThisFrame = yieldActive
            && (nextDamageIn <= PositionalMovementConstants.BmrYieldWindowSeconds
                || forbiddenIn <= PositionalMovementConstants.BmrYieldWindowSeconds);
        _dangerThisFrame = bmrSteering || _realDangerThisFrame;
        _zonesThisFrame = zones;

        // Danger onset right after a grant means we regrabbed mid-sequence. Keyed on the raw signals, since a
        // walk-in may be granted inside the sticky window; escalates once per grant.
        var rawDanger = navigating || _realDangerThisFrame;
        if (rawDanger && !_rawDangerLastFrame && !_escalatedSinceGrant
            && _lastQueuedUtc > DateTime.MinValue
            && (now - _lastQueuedUtc).TotalSeconds < PositionalMovementConstants.BmrRegrabBackoffTriggerSeconds)
        {
            _regrabCooldownSeconds = Math.Min(
                _regrabCooldownSeconds * 2f,
                PositionalMovementConstants.BmrRegrabCooldownMaxSeconds);
            _escalatedSinceGrant = true;
            LogNav($"regrab backoff escalated to {_regrabCooldownSeconds:0.00}s (grant interrupted by danger)");
        }

        _rawDangerLastFrame = rawDanger;

        if (_dangerThisFrame)
        {
            if (!_dangerLastFrame)
                LogNav($"yielding to BossMod (steering {bmrSteering}, zones {zones}, damage {FormatIn(nextDamageIn)}, zone-in {FormatIn(forbiddenIn)})");

            _lastDangerUtc = now;
            if (_realDangerThisFrame)
                _lastRealDangerUtc = now;

            // BMR skips its own steering while a vNav path runs, so our path must stop for a dodge. An arc path
            // survives steering with no zones live; steering with zones live is a dodge. A walk-in stops on raw
            // steering only, since it was granted after the settle.
            if (_weIssuedActivePath && _inner.IsPathRunning
                && (_realDangerThisFrame
                    || (_lastGrantIntent == MovementIntent.MaxMelee ? navigating : bmrSteering && zones > 0)))
            {
                LogNav("stopped owned vNav path for BMR dodge");
                Stop();
            }
        }
        else
        {
            if (_dangerLastFrame)
                LogNav($"danger cleared — regrab in {_regrabCooldownSeconds:0.00}s");

            if (_regrabCooldownSeconds > PositionalMovementConstants.BmrRegrabCooldownSeconds
                && _lastDangerUtc > DateTime.MinValue
                && (now - _lastDangerUtc).TotalSeconds >= PositionalMovementConstants.BmrRegrabResetCalmSeconds)
            {
                _regrabCooldownSeconds = PositionalMovementConstants.BmrRegrabCooldownSeconds;
                LogNav("regrab backoff reset (sustained calm)");
            }
        }

        _dangerLastFrame = _dangerThisFrame;

        // Cast-hold signal: nav target with a short sticky over the flicker, or a zone activating inside the
        // yield window. Not NextDamageIn, which also fires on raidwides nobody dodges.
        IsExternalMovementActive = navigating
            || (_lastNavigatingUtc > DateTime.MinValue
                && (now - _lastNavigatingUtc).TotalSeconds < PositionalMovementConstants.BmrCastHoldStickySeconds)
            || forbiddenIn <= PositionalMovementConstants.BmrYieldWindowSeconds;

        var regrabRemaining = Math.Max(
            0d,
            _regrabCooldownSeconds - (now - _lastDangerUtc).TotalSeconds);

        _steeringThisFrame = bmrSteering;

        Snapshot = new MovementArbiterSnapshot(
            Owner: _dangerThisFrame
                ? MovementOwner.BossMod
                : _weIssuedActivePath && _inner.IsPathRunning ? MovementOwner.Daedalus : MovementOwner.None,
            Suppression: _dangerThisFrame
                ? (bmrSteering ? MovementSuppression.BmrNavigating : MovementSuppression.BmrDanger)
                : regrabRemaining > 0d && _lastDangerUtc > DateTime.MinValue
                    ? MovementSuppression.RegrabCooldown
                    : MovementSuppression.None,
            ForbiddenZonesCount: zones,
            BmrNavigating: navigating,
            NextDamageInSeconds: nextDamageIn,
            ForbiddenZoneInSeconds: forbiddenIn,
            RegrabCooldownRemainingSeconds: regrabRemaining,
            SecondsSinceLastGrant: _lastQueuedUtc == DateTime.MinValue
                ? double.MaxValue
                : (now - _lastQueuedUtc).TotalSeconds,
            BmrNaviTarget: yieldActive ? _bossMod.BmrNaviTarget : null,
            LastGrantIntent: _lastGrantIntent);
    }

    public VNavMoveResult PathfindAndMoveTo(Vector3 destination, bool fly = false)
        => Gate(destination, MovementIntent.MaxMelee) is { } denied
            ? Deny(denied)
            : Grant(_inner.PathfindAndMoveTo(destination, fly), destination, MovementIntent.MaxMelee);

    public VNavMoveResult PathfindAndMoveCloseTo(Vector3 destination, float toleranceYalms, bool fly = false)
        => PathfindAndMoveCloseTo(destination, toleranceYalms, MovementIntent.MaxMelee, fly);

    public VNavMoveResult PathfindAndMoveCloseTo(Vector3 destination, float toleranceYalms, MovementIntent intent, bool fly = false)
        => Gate(destination, intent) is { } denied
            ? Deny(denied)
            : Grant(_inner.PathfindAndMoveCloseTo(destination, toleranceYalms, fly), destination, intent);

    public void Stop()
    {
        _inner.Stop();
        _weIssuedActivePath = false;
    }

    private MovementSuppression? Gate(Vector3 destination, MovementIntent intent)
    {
        var now = _utcNow();

        if (intent == MovementIntent.MaxMelee)
            return WalkInGate(now) ?? Churn(destination, now);

        if (_dangerThisFrame)
        {
            // Steering-only danger allows a positional hop, but only while no forbidden zones exist.
            if (intent != MovementIntent.PositionalArc || _zonesThisFrame > 0)
                return _steeringThisFrame
                    ? MovementSuppression.BmrNavigating
                    : MovementSuppression.BmrDanger;

            if (_realDangerThisFrame)
                return MovementSuppression.BmrDanger;
        }

        // Arcs use the real-danger clock: steering refreshes _lastDangerUtc every frame while BMR AI is on.
        if (_bossMod.IsAvailable && _yieldEnabled()
            && _lastRealDangerUtc > DateTime.MinValue
            && (now - _lastRealDangerUtc).TotalSeconds < _regrabCooldownSeconds)
            return MovementSuppression.RegrabCooldown;

        return Churn(destination, now);
    }

    /// <summary>
    /// Walk-ins wait until BMR's raw nav signal has been quiet for the settle time (or the escalated regrab
    /// cooldown), then the regrab cooldown on the real-danger clock.
    /// </summary>
    private MovementSuppression? WalkInGate(DateTime now)
    {
        if (_realDangerThisFrame)
            return MovementSuppression.BmrDanger;

        if (!_bossMod.IsAvailable || !_yieldEnabled())
            return null;

        var settle = Math.Max(_regrabCooldownSeconds, PositionalMovementConstants.BmrWalkInSettleSeconds);
        if (_lastNavigatingUtc > DateTime.MinValue && (now - _lastNavigatingUtc).TotalSeconds < settle)
            return _steeringThisFrame ? MovementSuppression.BmrNavigating : MovementSuppression.RegrabCooldown;

        if (_lastRealDangerUtc > DateTime.MinValue
            && (now - _lastRealDangerUtc).TotalSeconds < _regrabCooldownSeconds)
            return MovementSuppression.RegrabCooldown;

        return null;
    }

    private MovementSuppression? Churn(Vector3 destination, DateTime now)
    {
        if (_lastQueuedUtc > DateTime.MinValue
            && (now - _lastQueuedUtc).TotalSeconds < PositionalMovementConstants.MinRepathIntervalSeconds)
            return MovementSuppression.RepathInterval;

        var ownedPathActive = _weIssuedActivePath && (_inner.IsPathRunning || _inner.IsPathfindInProgress);
        if (ownedPathActive
            && (now - _lastQueuedUtc).TotalSeconds < PositionalMovementConstants.PathCommitmentSeconds)
            return MovementSuppression.PathCommitment;

        // The delta rule also holds for a short window after a path completes, since short hops finish inside
        // the repath interval. _lastDestination advances only on grants, so real corrections still accumulate.
        var deltaWindowActive = ownedPathActive
            || (_lastQueuedUtc > DateTime.MinValue
                && (now - _lastQueuedUtc).TotalSeconds < PositionalMovementConstants.DestinationMemorySeconds);
        if (deltaWindowActive
            && Vector3.Distance(destination, _lastDestination) < PositionalMovementConstants.MinDestinationDeltaYalms)
            return MovementSuppression.DestinationDelta;

        return null;
    }

    private VNavMoveResult Deny(MovementSuppression reason)
    {
        Snapshot = Snapshot with { Suppression = reason };
        return VNavMoveResult.Suppressed;
    }

    private VNavMoveResult Grant(VNavMoveResult result, Vector3 destination, MovementIntent intent)
    {
        if (result == VNavMoveResult.Queued)
        {
            _lastQueuedUtc = _utcNow();
            _lastDestination = destination;
            _weIssuedActivePath = true;
            _lastGrantIntent = intent;
            _escalatedSinceGrant = false;
            Snapshot = Snapshot with
            {
                Owner = MovementOwner.Daedalus,
                Suppression = MovementSuppression.None,
                LastGrantIntent = intent,
            };
            LogNav($"granted vNav path to ({destination.X:0.0}, {destination.Z:0.0})"
                + (intent == MovementIntent.PositionalArc ? " [positional arc]" : ""));
        }

        return result;
    }

    private void LogNav(string message)
        => _debugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Nav,
            Daedalus.Services.Debug.DebugLogSeverity.Info,
            $"[Arbiter] {message}");

    private static string FormatIn(float seconds)
        => seconds >= float.MaxValue * 0.5f ? "—"
            : seconds < -60f ? "active" // BMR reports huge negatives for zones already past activation
            : $"{seconds:0.0}s";
}

using System;
using System.Collections.Generic;

namespace Daedalus.Services.Consumables;

public enum PhoenixDownAttemptOutcome
{
    None,

    /// <summary>The cast bar appeared; claim it now.</summary>
    Started,

    Completed,

    /// <summary>The cast bar vanished early; nothing was spent.</summary>
    Cancelled,

    /// <summary>No cast bar appeared.</summary>
    Refused,
}

/// <summary>
/// Follows one Phoenix Down attempt by watching the cast bar, because <c>UseAction</c> returns false for an item even
/// when the cast goes through. Also tells a finished cast from a cancelled one, which spends nothing.
/// </summary>
public sealed class PhoenixDownCastTracker
{
    /// <summary>The cast bar normally appears within a few ms.</summary>
    public const double ConfirmWindowSeconds = 1.5;

    /// <summary>A cast bar this close to full when it vanished counts as finished.</summary>
    public const float CompletionToleranceSeconds = 0.3f;

    private readonly Func<DateTime> _utcNow;
    private DateTime? _attemptUtc;
    private bool _castSeen;
    private float _lastCurrent;
    private float _lastTotal;

    public PhoenixDownCastTracker(Func<DateTime>? utcNow = null)
        => _utcNow = utcNow ?? (() => DateTime.UtcNow);

    /// <summary>Do not start another attempt while true.</summary>
    public bool InFlight => _attemptUtc != null;

    public string? TargetName { get; private set; }

    /// <summary>Call immediately before using the item.</summary>
    public void BeginAttempt(string targetName)
    {
        _attemptUtc = _utcNow();
        _castSeen = false;
        _lastCurrent = 0f;
        _lastTotal = 0f;
        TargetName = targetName;
    }

    /// <summary>Call every frame.</summary>
    public PhoenixDownAttemptOutcome Observe(bool castingPhoenixDown, float currentCast, float totalCast)
    {
        if (_attemptUtc is not { } started)
            return PhoenixDownAttemptOutcome.None;

        if (castingPhoenixDown)
        {
            _lastCurrent = currentCast;
            _lastTotal = totalCast;
            if (_castSeen)
                return PhoenixDownAttemptOutcome.None;

            _castSeen = true;
            return PhoenixDownAttemptOutcome.Started;
        }

        if (_castSeen)
        {
            var completed = _lastTotal > 0f && _lastCurrent >= _lastTotal - CompletionToleranceSeconds;
            _attemptUtc = null;
            return completed ? PhoenixDownAttemptOutcome.Completed : PhoenixDownAttemptOutcome.Cancelled;
        }

        if ((_utcNow() - started).TotalSeconds > ConfirmWindowSeconds)
        {
            _attemptUtc = null;
            return PhoenixDownAttemptOutcome.Refused;
        }

        return PhoenixDownAttemptOutcome.None;
    }
}

/// <summary>
/// Orders toons that decide to Phoenix Down on the same tick: each computes the same order and waits its turn, so the
/// first one's claim reaches the rest before they fire.
/// </summary>
public static class PhoenixDownStagger
{
    /// <summary>A same-machine claim arrives in milliseconds.</summary>
    public const double StaggerSeconds = 1.5;

    /// <summary>
    /// Living non-tanks ordered by entity id. A tank that passed its policy (designated off-tank) goes last, since it
    /// is not in the others' lists.
    /// </summary>
    public static int RankOf(uint selfEntityId, bool selfIsTank, IReadOnlyCollection<uint> livingNonTankIds)
    {
        if (selfIsTank)
            return livingNonTankIds.Count;

        var rank = 0;
        foreach (var id in livingNonTankIds)
        {
            if (id < selfEntityId)
                rank++;
        }

        return rank;
    }

    public static bool MayFire(int rank, double secondsSinceAllHealersDown)
        => secondsSinceAllHealersDown >= rank * StaggerSeconds;

    /// <summary>Long enough for the nearest toon to walk in, cast and claim before the next sets off.</summary>
    public const double ApproachStaggerSeconds = 10.0;

    /// <summary>Nearest living non-tank first; a tank that passed its policy goes last.</summary>
    public static int ApproachRankOf(float selfDistance, bool selfIsTank, IReadOnlyCollection<float> otherNonTankDistances)
    {
        if (selfIsTank)
            return otherNonTankDistances.Count;

        var rank = 0;
        foreach (var distance in otherNonTankDistances)
        {
            if (distance < selfDistance)
                rank++;
        }

        return rank;
    }

    public static bool MayApproach(int rank, double secondsSinceAllHealersDown)
        => secondsSinceAllHealersDown >= rank * ApproachStaggerSeconds;
}

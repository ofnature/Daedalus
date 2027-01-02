using System;
using System.Collections.Generic;
using Daedalus.Timeline;
using Daedalus.Timeline.Models;

namespace Daedalus.Services.Prediction;

/// <summary>
/// Damage intake per entity over a rolling window, with forecasts from history, mechanics and DoTs.
/// <see cref="ForecastPartyDamage"/> adds the raidwide once at party level; callers that also sum
/// <see cref="ForecastDamagePercent"/> must pass <c>includeRaidwide: false</c> to avoid counting it twice.
/// </summary>
public sealed class DamageIntakeService : IDamageIntakeService, IDisposable
{
    private readonly ICombatEventService _combatEventService;

    private record DamageEntry(int Amount, DateTime Timestamp);

    private record ActiveDoT(int DamagePerTick, DateTime ExpiresAt);

    // Keyed by entity id.
    private readonly Dictionary<uint, List<DamageEntry>> _damageByEntity = new();
    private readonly object _damageLock = new();

    private readonly Dictionary<uint, List<ActiveDoT>> _activeDoTs = new();
    private readonly object _dotLock = new();

    private IBossMechanicDetector? _bossMechanicDetector;

    private ITimelineService? _timelineService;

    private const float DefaultWindowSeconds = 5f;

    // Rough timeline estimates: raidwide 25% of ~100,000 HP across 8 members; tank buster ~60% of ~150,000 HP.
    private const int TimelineRaidwideEstimate = 200_000;
    private const int TimelineTankBusterEstimate = 90_000;

    private const int MaxEntriesPerEntity = 100;

    // One buffer per lock scope.
    private readonly List<uint> _damageCleanupKeyBuffer = new();
    private readonly List<uint> _dotCleanupKeyBuffer = new();

    // Server DoT tick interval.
    private const float DoTTickInterval = 3.0f;

    public DamageIntakeService(ICombatEventService combatEventService)
    {
        _combatEventService = combatEventService;

        _combatEventService.OnDamageReceived += OnDamageReceived;
    }

    public void Dispose()
    {
        _combatEventService.OnDamageReceived -= OnDamageReceived;
    }

    private void OnDamageReceived(uint entityId, int amount)
    {
        RecordDamage(entityId, amount);
    }

    public void RecordDamage(uint entityId, int amount)
    {
        if (amount <= 0)
            return;

        var entry = new DamageEntry(amount, DateTime.UtcNow);

        lock (_damageLock)
        {
            if (!_damageByEntity.TryGetValue(entityId, out var list))
            {
                list = new List<DamageEntry>();
                _damageByEntity[entityId] = list;
            }

            list.Add(entry);

            if (list.Count > MaxEntriesPerEntity)
            {
                list.RemoveRange(0, list.Count - MaxEntriesPerEntity);
            }
        }
    }

    public int GetRecentDamageIntake(uint entityId, float windowSeconds = DefaultWindowSeconds)
    {
        lock (_damageLock)
        {
            if (!_damageByEntity.TryGetValue(entityId, out var list))
                return 0;

            var cutoff = DateTime.UtcNow.AddSeconds(-windowSeconds);
            var total = 0;
            foreach (var d in list)
            {
                if (d.Timestamp >= cutoff)
                    total += d.Amount;
            }
            return total;
        }
    }

    public float GetDamageRate(uint entityId, float windowSeconds = DefaultWindowSeconds)
    {
        if (windowSeconds <= 0)
            return 0f;

        var totalDamage = GetRecentDamageIntake(entityId, windowSeconds);
        return totalDamage / windowSeconds;
    }

    public int GetPartyDamageIntake(float windowSeconds = DefaultWindowSeconds)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-windowSeconds);

        lock (_damageLock)
        {
            var total = 0;
            foreach (var kvp in _damageByEntity)
            {
                foreach (var d in kvp.Value)
                {
                    if (d.Timestamp >= cutoff)
                        total += d.Amount;
                }
            }
            return total;
        }
    }

    public float GetPartyDamageRate(float windowSeconds = DefaultWindowSeconds)
    {
        if (windowSeconds <= 0)
            return 0f;

        var totalDamage = GetPartyDamageIntake(windowSeconds);
        return totalDamage / windowSeconds;
    }

    public int GetPartyMemberDamageIntake(IEnumerable<uint> partyEntityIds, float windowSeconds = DefaultWindowSeconds)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-windowSeconds);
        lock (_damageLock)
        {
            var total = 0;
            foreach (var entityId in partyEntityIds)
            {
                if (_damageByEntity.TryGetValue(entityId, out var list))
                {
                    foreach (var d in list)
                    {
                        if (d.Timestamp >= cutoff)
                            total += d.Amount;
                    }
                }
            }
            return total;
        }
    }

    public float GetPartyMemberDamageRate(IEnumerable<uint> partyEntityIds, float windowSeconds = DefaultWindowSeconds)
    {
        if (windowSeconds <= 0)
            return 0f;

        return GetPartyMemberDamageIntake(partyEntityIds, windowSeconds) / windowSeconds;
    }

    public void Clear()
    {
        lock (_damageLock)
        {
            _damageByEntity.Clear();
        }

        lock (_dotLock)
        {
            _activeDoTs.Clear();
        }
    }

    public void ClearEntity(uint entityId)
    {
        lock (_damageLock)
        {
            _damageByEntity.Remove(entityId);
        }
    }

    internal void CleanupExpiredEntries(float maxAgeSeconds = 30f)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-maxAgeSeconds);

        lock (_damageLock)
        {
            foreach (var kvp in _damageByEntity)
            {
                kvp.Value.RemoveAll(d => d.Timestamp < cutoff);
            }

            _damageCleanupKeyBuffer.Clear();
            foreach (var kvp in _damageByEntity)
            {
                if (kvp.Value.Count == 0)
                    _damageCleanupKeyBuffer.Add(kvp.Key);
            }
            foreach (var key in _damageCleanupKeyBuffer)
            {
                _damageByEntity.Remove(key);
            }
        }

        CleanupExpiredDoTs();
    }

    public void SetBossMechanicDetector(IBossMechanicDetector detector)
    {
        _bossMechanicDetector = detector;
    }

    public void SetTimelineService(ITimelineService timelineService)
    {
        _timelineService = timelineService;
    }

    public void RegisterActiveDoT(uint entityId, int damagePerTick, float remainingDuration)
    {
        if (damagePerTick <= 0 || remainingDuration <= 0)
            return;

        var dot = new ActiveDoT(damagePerTick, DateTime.UtcNow.AddSeconds(remainingDuration));

        lock (_dotLock)
        {
            if (!_activeDoTs.TryGetValue(entityId, out var list))
            {
                list = new List<ActiveDoT>();
                _activeDoTs[entityId] = list;
            }

            list.Add(dot);
        }
    }

    public void ClearActiveDoTs(uint entityId)
    {
        lock (_dotLock)
        {
            _activeDoTs.Remove(entityId);
        }
    }

    public int ForecastPartyDamage(float forecastSeconds = DefaultWindowSeconds)
    {
        var totalForecast = 0;

        // Snapshot the ids under the lock; ForecastEntityDamage takes the same lock itself.
        List<uint> entityIds;
        lock (_damageLock)
        {
            entityIds = new List<uint>(_damageByEntity.Keys);
        }

        foreach (var entityId in entityIds)
        {
            totalForecast += ForecastEntityDamage(entityId, forecastSeconds);
        }

        if (_bossMechanicDetector?.PredictedRaidwide is { } raidwide &&
            raidwide.SecondsUntil <= forecastSeconds)
        {
            // Assumes 8 members of ~100,000 HP.
            var raidwideDamage = (int)(raidwide.EstimatedDamagePercent * 100000 * 8);
            totalForecast += raidwideDamage;
        }

        if (_timelineService is { IsActive: true })
        {
            var nextRaidwide = _timelineService.NextRaidwide;
            if (nextRaidwide.HasValue &&
                nextRaidwide.Value.SecondsUntil > 0f &&
                nextRaidwide.Value.SecondsUntil <= forecastSeconds)
            {
                totalForecast += TimelineRaidwideEstimate;
            }

            // The tank buster counts once, at party level.
            var nextTankBuster = _timelineService.NextTankBuster;
            if (nextTankBuster.HasValue &&
                nextTankBuster.Value.SecondsUntil > 0f &&
                nextTankBuster.Value.SecondsUntil <= forecastSeconds)
            {
                totalForecast += TimelineTankBusterEstimate;
            }
        }

        return totalForecast;
    }

    public int ForecastEntityDamage(uint entityId, float forecastSeconds = DefaultWindowSeconds)
    {
        var forecast = 0;

        var historicalRate = GetDamageRate(entityId, DefaultWindowSeconds);
        forecast += (int)(historicalRate * forecastSeconds);

        forecast += ForecastDoTDamage(entityId, forecastSeconds);

        if (_bossMechanicDetector?.PredictedTankBuster is { } tankBuster &&
            tankBuster.TargetTankEntityId == entityId &&
            tankBuster.SecondsUntil <= forecastSeconds)
        {
            forecast += tankBuster.EstimatedDamage;
        }

        return forecast;
    }

    /// <summary>Forecast damage as a fraction of max HP.</summary>
    public float ForecastDamagePercent(uint entityId, int maxHp, float forecastSeconds = DefaultWindowSeconds, bool includeRaidwide = true)
    {
        if (maxHp <= 0)
            return 0f;

        var forecastedDamage = ForecastEntityDamage(entityId, forecastSeconds);

        if (includeRaidwide)
        {
            if (_bossMechanicDetector?.PredictedRaidwide is { } raidwide &&
                raidwide.SecondsUntil <= forecastSeconds)
            {
                forecastedDamage += (int)(raidwide.EstimatedDamagePercent * maxHp);
            }

            if (_timelineService is { IsActive: true })
            {
                var nextRaidwide = _timelineService.NextRaidwide;
                if (nextRaidwide.HasValue &&
                    nextRaidwide.Value.SecondsUntil > 0f &&
                    nextRaidwide.Value.SecondsUntil <= forecastSeconds)
                {
                    forecastedDamage += (int)(0.25f * maxHp);
                }
            }
        }

        return (float)forecastedDamage / maxHp;
    }

    private int ForecastDoTDamage(uint entityId, float forecastSeconds)
    {
        var now = DateTime.UtcNow;
        var forecastEnd = now.AddSeconds(forecastSeconds);
        var totalDotDamage = 0;

        lock (_dotLock)
        {
            if (!_activeDoTs.TryGetValue(entityId, out var dots))
                return 0;

            foreach (var dot in dots)
            {
                if (dot.ExpiresAt <= now)
                    continue;

                var effectiveEnd = dot.ExpiresAt < forecastEnd ? dot.ExpiresAt : forecastEnd;
                var effectiveDuration = (float)(effectiveEnd - now).TotalSeconds;
                var ticksInWindow = (int)(effectiveDuration / DoTTickInterval);

                totalDotDamage += dot.DamagePerTick * ticksInWindow;
            }
        }

        return totalDotDamage;
    }

    private void CleanupExpiredDoTs()
    {
        var now = DateTime.UtcNow;

        lock (_dotLock)
        {
            foreach (var kvp in _activeDoTs)
            {
                kvp.Value.RemoveAll(d => d.ExpiresAt <= now);
            }

            _dotCleanupKeyBuffer.Clear();
            foreach (var kvp in _activeDoTs)
            {
                if (kvp.Value.Count == 0)
                    _dotCleanupKeyBuffer.Add(kvp.Key);
            }
            foreach (var key in _dotCleanupKeyBuffer)
            {
                _activeDoTs.Remove(key);
            }
        }
    }
}

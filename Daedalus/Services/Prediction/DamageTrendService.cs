using System;
using System.Collections.Generic;

namespace Daedalus.Services.Prediction;

internal readonly struct SpikeEvent
{
    public readonly float Timestamp;
    public readonly int DamageAmount;

    public SpikeEvent(float timestamp, int damageAmount)
    {
        Timestamp = timestamp;
        DamageAmount = damageAmount;
    }
}

/// <summary>Damage and HP trends from the intake services, plus spike pattern prediction.</summary>
public sealed class DamageTrendService : IDamageTrendService
{
    private readonly IDamageIntakeService _damageIntakeService;
    private readonly IHealingIntakeService? _healingIntakeService;

    // Rate change ratios: within ±15% is stable, +50% is spiking.
    private const float StableThresholdPercent = 0.15f;
    private const float SpikingThresholdPercent = 0.50f;
    private const float MinDamageRateForTrend = 50f;

    private const int MaxSpikeHistoryPerEntity = 10;
    private const float SpikeHistoryWindowSeconds = 60f;
    private const float MinPatternIntervalSeconds = 3f;
    private const float MaxPatternIntervalSeconds = 30f;
    private const float IntervalTolerancePercent = 0.25f;

    private readonly Dictionary<uint, List<SpikeEvent>> _spikeHistory = new();
    private readonly object _spikeLock = new();

    // Sum of the deltas passed to Update, in seconds.
    private float _currentTime = 0f;

    public DamageTrendService(IDamageIntakeService damageIntakeService, IHealingIntakeService? healingIntakeService = null)
    {
        _damageIntakeService = damageIntakeService;
        _healingIntakeService = healingIntakeService;
    }

    private readonly Dictionary<uint, float> _lastSpikeTimes = new();
    private const float MinSpikeCooldown = 2.0f;
    private const float SpikeDamageRateThreshold = 1000f;

    // -1 when not in a high-damage phase.
    private float _highDamagePhaseStartTime = -1f;
    private const float DefaultHighDamageThreshold = 800f;

    // Refreshed each Update so the party-rate methods count party members only.
    private readonly List<uint> _cachedPartyEntityIds = new();

    /// <summary>Call once per frame.</summary>
    public void Update(float deltaSeconds, IEnumerable<uint> partyEntityIds)
    {
        _currentTime += deltaSeconds;

        lock (_spikeLock)
        {
            _cachedPartyEntityIds.Clear();
            foreach (var entityId in partyEntityIds)
            {
                _cachedPartyEntityIds.Add(entityId);
                DetectAndRecordSpike(entityId);
            }
        }

        UpdateHighDamagePhaseTracking();

        lock (_spikeLock)
        {
            CleanupOldSpikes();
        }
    }

    private void UpdateHighDamagePhaseTracking()
    {
        List<uint> partyIds;
        lock (_spikeLock) { partyIds = new List<uint>(_cachedPartyEntityIds); }
        var currentPartyDps = _damageIntakeService.GetPartyMemberDamageRate(partyIds, 1.5f);

        if (currentPartyDps >= DefaultHighDamageThreshold)
        {
            if (_highDamagePhaseStartTime < 0)
            {
                _highDamagePhaseStartTime = _currentTime;
            }
        }
        else
        {
            _highDamagePhaseStartTime = -1f;
        }
    }

    /// <summary>Calling this and Update in the same frame advances the clock twice.</summary>
    [Obsolete("Use Update(float, IEnumerable<uint>) instead. Do not call both in the same frame.")]
    public void UpdateTime(float deltaSeconds)
    {
        _currentTime += deltaSeconds;
        CleanupOldSpikes();
    }

    private void DetectAndRecordSpike(uint entityId)
    {
        if (_lastSpikeTimes.TryGetValue(entityId, out var lastSpikeTime))
        {
            if (_currentTime - lastSpikeTime < MinSpikeCooldown)
                return;
        }

        // The last second against the last three.
        var currentRate = _damageIntakeService.GetDamageRate(entityId, 1f);
        var previousRate = _damageIntakeService.GetDamageRate(entityId, 3f);

        var isSpike = currentRate > SpikeDamageRateThreshold &&
                      (previousRate < 100f || currentRate > previousRate * 2);

        if (isSpike)
        {
            RecordSpikeEventInternal(entityId, (int)currentRate);
            _lastSpikeTimes[entityId] = _currentTime;
        }
    }

    public DamageTrend GetPartyDamageTrend(float windowSeconds = 10f)
    {
        List<uint> partyIds;
        lock (_spikeLock) { partyIds = new List<uint>(_cachedPartyEntityIds); }

        var currentRate = _damageIntakeService.GetPartyMemberDamageRate(partyIds, windowSeconds / 2);
        var previousRate = GetPreviousPeriodPartyRate(partyIds, windowSeconds);

        return ClassifyTrend(currentRate, previousRate);
    }

    public DamageTrend GetEntityDamageTrend(uint entityId, float windowSeconds = 10f)
    {
        var halfWindow = windowSeconds / 2;
        var currentRate = _damageIntakeService.GetDamageRate(entityId, halfWindow);
        var previousRate = GetPreviousPeriodRate(entityId, windowSeconds);

        return ClassifyTrend(currentRate, previousRate);
    }

    public bool IsDamageSpikeImminent(float confidenceThreshold = 0.8f)
    {
        List<uint> partyIds;
        lock (_spikeLock) { partyIds = new List<uint>(_cachedPartyEntityIds); }

        var partyTrend = GetPartyDamageTrend(5f);

        if (partyTrend == DamageTrend.Spiking)
            return true;

        if (IsInHighDamagePhase(DefaultHighDamageThreshold, 2f))
            return true;

        if (partyTrend == DamageTrend.Increasing)
        {
            var currentRate = _damageIntakeService.GetPartyMemberDamageRate(partyIds, 2.5f);
            var previousRate = _damageIntakeService.GetPartyMemberDamageRate(partyIds, 5f);

            if (previousRate > MinDamageRateForTrend)
            {
                var increaseRatio = currentRate / previousRate;
                return increaseRatio >= (1.0f + confidenceThreshold);
            }
        }

        return false;
    }

    public float GetDamageAcceleration(uint entityId, float windowSeconds = 5f)
    {
        var halfWindow = windowSeconds / 2;

        var currentRate = _damageIntakeService.GetDamageRate(entityId, halfWindow);

        var previousRate = GetPreviousPeriodRate(entityId, windowSeconds);

        return (currentRate - previousRate) / halfWindow;
    }

    public float GetCurrentDamageRate(uint entityId, float windowSeconds = 3f)
    {
        return _damageIntakeService.GetDamageRate(entityId, windowSeconds);
    }

    public float GetSpikeSeverity(float avgPartyHpPercent)
    {
        if (!IsDamageSpikeImminent(0.8f))
            return 0f;

        var trend = GetPartyDamageTrend(5f);

        var baseSeverity = trend switch
        {
            DamageTrend.Spiking => 0.6f,
            DamageTrend.Increasing => 0.4f,
            _ => 0.2f
        };

        // 0.5 at full HP, 1.0 at half, 1.5 at zero.
        var hpMultiplier = 1.5f - avgPartyHpPercent;

        var severity = baseSeverity * hpMultiplier;

        List<uint> partyIds;
        lock (_spikeLock) { partyIds = new List<uint>(_cachedPartyEntityIds); }
        var currentRate = _damageIntakeService.GetPartyMemberDamageRate(partyIds, 3f);
        if (currentRate > 5000f)
        {
            severity += 0.2f;
        }
        else if (currentRate > 3000f)
        {
            severity += 0.1f;
        }

        return severity;
    }

    /// <summary>Damage rate in the older half of the window.</summary>
    private float GetPreviousPeriodRate(uint entityId, float totalWindowSeconds)
    {
        var fullWindowDamage = _damageIntakeService.GetRecentDamageIntake(entityId, totalWindowSeconds);

        var halfWindow = totalWindowSeconds / 2;
        var recentDamage = _damageIntakeService.GetRecentDamageIntake(entityId, halfWindow);

        var previousDamage = fullWindowDamage - recentDamage;

        return previousDamage / halfWindow;
    }

    private float GetPreviousPeriodPartyRate(List<uint> partyIds, float totalWindowSeconds)
    {
        var fullRate = _damageIntakeService.GetPartyMemberDamageRate(partyIds, totalWindowSeconds);

        var halfWindow = totalWindowSeconds / 2;
        var recentRate = _damageIntakeService.GetPartyMemberDamageRate(partyIds, halfWindow);

        var fullDamage = fullRate * totalWindowSeconds;
        var recentDamage = recentRate * halfWindow;
        var previousDamage = fullDamage - recentDamage;

        return previousDamage / halfWindow;
    }

    private static DamageTrend ClassifyTrend(float currentRate, float previousRate)
    {
        if (currentRate < MinDamageRateForTrend && previousRate < MinDamageRateForTrend)
            return DamageTrend.Stable;

        if (previousRate < 1f)
        {
            return currentRate >= MinDamageRateForTrend ? DamageTrend.Spiking : DamageTrend.Stable;
        }

        var changeRatio = currentRate / previousRate;

        if (changeRatio >= 1.0f + SpikingThresholdPercent)
            return DamageTrend.Spiking;

        if (changeRatio >= 1.0f + StableThresholdPercent)
            return DamageTrend.Increasing;

        if (changeRatio <= 1.0f - StableThresholdPercent)
            return DamageTrend.Decreasing;

        return DamageTrend.Stable;
    }

    public void RecordSpikeEvent(uint entityId, int damageAmount)
    {
        lock (_spikeLock)
        {
            RecordSpikeEventInternal(entityId, damageAmount);
        }
    }

    private void RecordSpikeEventInternal(uint entityId, int damageAmount)
    {
        if (!_spikeHistory.TryGetValue(entityId, out var history))
        {
            history = new List<SpikeEvent>(MaxSpikeHistoryPerEntity);
            _spikeHistory[entityId] = history;
        }

        history.Add(new SpikeEvent(_currentTime, damageAmount));

        while (history.Count > MaxSpikeHistoryPerEntity)
        {
            history.RemoveAt(0);
        }
    }

    public (float secondsUntilSpike, float confidence) PredictNextSpike(uint entityId)
    {
        List<SpikeEvent> historySnapshot;
        lock (_spikeLock)
        {
            if (!_spikeHistory.TryGetValue(entityId, out var history) || history.Count < 3)
                return (float.MaxValue, 0f);
            historySnapshot = new List<SpikeEvent>(history);
        }

        var intervals = new List<float>();
        for (int i = 1; i < historySnapshot.Count; i++)
        {
            var interval = historySnapshot[i].Timestamp - historySnapshot[i - 1].Timestamp;
            if (interval >= MinPatternIntervalSeconds && interval <= MaxPatternIntervalSeconds)
            {
                intervals.Add(interval);
            }
        }

        if (intervals.Count < 2)
        {
            return (float.MaxValue, 0f);
        }

        var (patternInterval, matchCount) = FindDominantInterval(intervals);

        if (patternInterval < MinPatternIntervalSeconds)
        {
            return (float.MaxValue, 0f);
        }

        var confidence = (float)matchCount / intervals.Count;

        if (confidence < 0.5f)
        {
            return (float.MaxValue, 0f);
        }

        var lastSpikeTime = historySnapshot[^1].Timestamp;
        var predictedNextSpike = lastSpikeTime + patternInterval;
        var secondsUntilSpike = predictedNextSpike - _currentTime;

        // Overdue within tolerance reads as imminent; further overdue means the pattern broke.
        if (secondsUntilSpike < 0)
        {
            if (secondsUntilSpike > -patternInterval * IntervalTolerancePercent)
            {
                secondsUntilSpike = 0.5f;
                confidence *= 0.8f;
            }
            else
            {
                return (float.MaxValue, 0f);
            }
        }

        if (matchCount >= 3 && confidence >= 0.8f)
        {
            confidence = Math.Min(1f, confidence + 0.1f);
        }

        return (secondsUntilSpike, confidence);
    }

    // Mode within tolerance, then the mean of the intervals that match it.
    private static (float interval, int count) FindDominantInterval(List<float> intervals)
    {
        var bestInterval = 0f;
        var bestCount = 0;

        for (int i = 0; i < intervals.Count; i++)
        {
            var candidate = intervals[i];
            var count = 1;

            for (int j = 0; j < intervals.Count; j++)
            {
                if (i == j) continue;

                var diff = Math.Abs(intervals[j] - candidate);
                var tolerance = candidate * IntervalTolerancePercent;

                if (diff <= tolerance)
                {
                    count++;
                }
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestInterval = candidate;
            }
        }

        if (bestCount >= 2)
        {
            var sum = 0f;
            var matchedCount = 0;

            for (int i = 0; i < intervals.Count; i++)
            {
                var diff = Math.Abs(intervals[i] - bestInterval);
                var tolerance = bestInterval * IntervalTolerancePercent;

                if (diff <= tolerance)
                {
                    sum += intervals[i];
                    matchedCount++;
                }
            }

            bestInterval = sum / matchedCount;
        }

        return (bestInterval, bestCount);
    }

    private void CleanupOldSpikes()
    {
        var cutoffTime = _currentTime - SpikeHistoryWindowSeconds;

        foreach (var kvp in _spikeHistory)
        {
            var history = kvp.Value;
            history.RemoveAll(spike => spike.Timestamp < cutoffTime);
        }
    }

    public bool IsInHighDamagePhase(float thresholdDps = 800f, float durationSeconds = 3f)
    {
        List<uint> partyIds;
        lock (_spikeLock) { partyIds = new List<uint>(_cachedPartyEntityIds); }

        var currentPartyDps = _damageIntakeService.GetPartyMemberDamageRate(partyIds, 1.5f);
        if (currentPartyDps < thresholdDps)
            return false;

        // Only the default threshold has a tracked phase start; others average over the duration.
        if (Math.Abs(thresholdDps - DefaultHighDamageThreshold) < 0.01f)
        {
            if (_highDamagePhaseStartTime < 0)
                return false;

            var duration = _currentTime - _highDamagePhaseStartTime;
            return duration >= durationSeconds;
        }

        var avgDpsOverDuration = _damageIntakeService.GetPartyMemberDamageRate(partyIds, durationSeconds);
        return avgDpsOverDuration >= thresholdDps;
    }

    public float GetHighDamagePhaseDuration(float thresholdDps = 800f)
    {
        List<uint> partyIds;
        lock (_spikeLock) { partyIds = new List<uint>(_cachedPartyEntityIds); }

        var currentPartyDps = _damageIntakeService.GetPartyMemberDamageRate(partyIds, 1.5f);
        if (currentPartyDps < thresholdDps)
            return 0f;

        if (Math.Abs(thresholdDps - DefaultHighDamageThreshold) < 0.01f && _highDamagePhaseStartTime >= 0)
        {
            return _currentTime - _highDamagePhaseStartTime;
        }

        // Longest window whose average stays above the threshold.
        var windows = new[] { 1f, 2f, 3f, 5f, 8f, 10f, 15f };
        var lastValidDuration = 0f;

        foreach (var window in windows)
        {
            var avgDps = _damageIntakeService.GetPartyMemberDamageRate(partyIds, window);
            if (avgDps >= thresholdDps)
            {
                lastValidDuration = window;
            }
            else
            {
                break;
            }
        }

        return lastValidDuration;
    }

    // Net HP change as a fraction of max HP over the window.
    private const float HpChangeStableThreshold = 0.02f;
    private const float HpChangeCriticalThreshold = 0.10f;

    public HpTrend GetHpTrend(uint entityId, uint currentHp, uint maxHp, float windowSeconds = 3f)
    {
        if (maxHp == 0)
            return HpTrend.Stable;

        var damageInWindow = _damageIntakeService.GetRecentDamageIntake(entityId, windowSeconds);

        var healingInWindow = _healingIntakeService?.GetRecentHealingIntake(entityId, windowSeconds) ?? 0;

        // Positive is HP lost.
        var netDamage = damageInWindow - healingInWindow;

        var hpChangePercent = (float)netDamage / maxHp;

        if (hpChangePercent >= HpChangeCriticalThreshold)
            return HpTrend.Critical;

        if (hpChangePercent >= HpChangeStableThreshold)
            return HpTrend.Falling;

        if (hpChangePercent <= -HpChangeStableThreshold)
            return HpTrend.Rising;

        return HpTrend.Stable;
    }

    public float EstimateTimeToDeath(uint entityId, uint currentHp, float windowSeconds = 3f)
    {
        if (currentHp == 0)
            return 0f;

        var damageRate = _damageIntakeService.GetDamageRate(entityId, windowSeconds);

        var healingRate = _healingIntakeService?.GetHealingRate(entityId, windowSeconds) ?? 0f;

        var netDamageRate = damageRate - healingRate;

        if (netDamageRate < MinDamageRateForTrend)
            return float.MaxValue;

        var ttd = currentHp / netDamageRate;

        return ttd;
    }
}


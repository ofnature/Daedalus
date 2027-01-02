using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;

namespace Daedalus.Services.Prediction;

/// <summary>Learns raidwide and tank buster intervals from damage events to predict the next one.</summary>
public sealed class BossMechanicDetector : IBossMechanicDetector, IDisposable
{
    private readonly HealingConfig _config;
    private readonly ICombatEventService _combatEventService;
    private readonly IDamageIntakeService _damageIntakeService;
    private readonly IPartyList _partyList;
    private readonly IObjectTable _objectTable;

    private const int MaxEventHistory = 20;
    private const float EventHistoryWindowSeconds = 180f;
    private const float MinPatternIntervalSeconds = 10f;
    private const float MaxPatternIntervalSeconds = 90f;
    private const float IntervalTolerancePercent = 0.25f;

    // Hits within this window count as one simultaneous raidwide.
    private const float DamageAggregationWindowMs = 150f;
    // Fraction of max HP in one hit on a tank.
    private const float TankBusterDamageThreshold = 0.15f;
    private readonly ConcurrentQueue<(DateTime time, uint entityId, int damage, uint maxHp)> _pendingDamageEvents = new();
    private DateTime _lastAggregationCheck = DateTime.MinValue;

    // Guards the history and pattern collections, which the damage hook and the framework thread both touch.
    private readonly object _historyLock = new();

    private readonly List<RaidwideEvent> _raidwideHistory = new();
    private float _lastRaidwideTime = float.MinValue;
    private float _detectedRaidwideInterval = 0f;
    private float _raidwideIntervalConfidence = 0f;
    private float _lastRaidwideDamagePercent = 0f;

    // Keyed by tank entity id.
    private readonly Dictionary<uint, List<TankBusterEvent>> _tankBusterHistory = new();
    private readonly Dictionary<uint, float> _detectedTankBusterIntervals = new();
    private readonly Dictionary<uint, float> _tankBusterConfidences = new();
    private uint _lastTankBusterTarget = 0;
    private float _lastTankBusterTime = float.MinValue;
    private int _lastTankBusterDamage = 0;

    // Seconds since the last Clear().
    private float _currentTime = 0f;

    private DateTime _lastUpdateTime = DateTime.MinValue;

    private record RaidwideEvent(float Timestamp, float DamagePercent, int AffectedCount);
    private record TankBusterEvent(float Timestamp, int DamageAmount, float DamagePercent);

    public BossMechanicDetector(
        HealingConfig config,
        ICombatEventService combatEventService,
        IDamageIntakeService damageIntakeService,
        IPartyList partyList,
        IObjectTable objectTable)
    {
        _config = config;
        _combatEventService = combatEventService;
        _damageIntakeService = damageIntakeService;
        _partyList = partyList;
        _objectTable = objectTable;

        combatEventService.OnDamageReceived += OnDamageReceived;
    }

    public void Dispose()
    {
        _combatEventService.OnDamageReceived -= OnDamageReceived;
    }

    private void OnDamageReceived(uint entityId, int damageAmount)
    {
        if (!_config.EnableMechanicAwareness) return;

        var entity = _objectTable.SearchById(entityId);
        if (entity is not Dalamud.Game.ClientState.Objects.Types.ICharacter character)
            return;

        var maxHp = character.MaxHp;
        if (maxHp == 0) return;

        var isPartyMember = false;
        var isTank = false;
        foreach (var member in _partyList)
        {
            if (member.EntityId == entityId)
            {
                isPartyMember = true;
                isTank = JobRegistry.IsTank(member.ClassJob.RowId);
                break;
            }
        }

        // Solo: the party list is empty.
        if (!isPartyMember)
        {
            var localPlayer = _objectTable.LocalPlayer;
            if (localPlayer != null && entityId == localPlayer.EntityId)
            {
                isPartyMember = true;
                isTank = JobRegistry.IsTank(localPlayer.ClassJob.RowId);
            }
        }

        if (!isPartyMember) return;

        _pendingDamageEvents.Enqueue((DateTime.UtcNow, entityId, damageAmount, maxHp));

        var damagePercent = (float)damageAmount / maxHp;
        if (isTank && damagePercent >= TankBusterDamageThreshold)
        {
            RecordTankBusterDamage(entityId, damagePercent, damageAmount);
        }
    }

    // Drains the queue once per aggregation window; events older than the window are dropped.
    private void ProcessPendingDamageEvents()
    {
        if (_pendingDamageEvents.IsEmpty) return;

        var now = DateTime.UtcNow;
        if ((now - _lastAggregationCheck).TotalMilliseconds < DamageAggregationWindowMs)
            return;

        _lastAggregationCheck = now;

        var cutoffTime = now.AddMilliseconds(-DamageAggregationWindowMs);

        var hitEntities = new HashSet<uint>();
        var totalDamagePercent = 0f;

        while (_pendingDamageEvents.TryDequeue(out var evt))
        {
            if (evt.time < cutoffTime)
                continue;

            if (!hitEntities.Contains(evt.entityId))
            {
                hitEntities.Add(evt.entityId);
                totalDamagePercent += (float)evt.damage / evt.maxHp;
            }
        }

        if (hitEntities.Count >= _config.RaidwideMinTargets)
        {
            var avgDamagePercent = totalDamagePercent / hitEntities.Count;
            if (avgDamagePercent >= _config.RaidwideMinDamagePercent)
            {
                RecordRaidwideDamage(hitEntities.Count, avgDamagePercent);
            }
        }
    }

    public bool IsRaidwideImminent
    {
        get
        {
            if (!_config.EnableMechanicAwareness) return false;
            var prediction = PredictedRaidwide;
            return prediction != null && prediction.SecondsUntil <= _config.MechanicPreparationWindow;
        }
    }

    public bool IsTankBusterImminent
    {
        get
        {
            if (!_config.EnableMechanicAwareness) return false;
            var prediction = PredictedTankBuster;
            return prediction != null && prediction.SecondsUntil <= _config.MechanicPreparationWindow;
        }
    }

    public float SecondsUntilNextRaidwide
    {
        get
        {
            var prediction = PredictedRaidwide;
            return prediction?.SecondsUntil ?? float.MaxValue;
        }
    }

    public float SecondsUntilNextTankBuster
    {
        get
        {
            var prediction = PredictedTankBuster;
            return prediction?.SecondsUntil ?? float.MaxValue;
        }
    }

    public RaidwidePrediction? PredictedRaidwide
    {
        get
        {
            if (!_config.EnableMechanicAwareness) return null;

            lock (_historyLock)
            {
                if (_raidwideIntervalConfidence < _config.MechanicPatternConfidence) return null;
                if (_detectedRaidwideInterval <= 0) return null;

                var timeSinceLast = _currentTime - _lastRaidwideTime;
                var timeUntilNext = _detectedRaidwideInterval - timeSinceLast;

                if (timeUntilNext <= 0) return null;

                return new RaidwidePrediction(
                    timeUntilNext,
                    _raidwideIntervalConfidence,
                    _lastRaidwideDamagePercent,
                    _detectedRaidwideInterval);
            }
        }
    }

    public TankBusterPrediction? PredictedTankBuster
    {
        get
        {
            if (!_config.EnableMechanicAwareness) return null;

            lock (_historyLock)
            {
                if (_lastTankBusterTarget == 0) return null;

                uint bestTank = 0;
                float bestConfidence = 0f;
                float bestInterval = 0f;

                foreach (var kvp in _tankBusterConfidences)
                {
                    if (kvp.Value > bestConfidence && kvp.Value >= _config.MechanicPatternConfidence)
                    {
                        bestConfidence = kvp.Value;
                        bestTank = kvp.Key;
                        bestInterval = _detectedTankBusterIntervals.GetValueOrDefault(kvp.Key);
                    }
                }

                if (bestTank == 0 || bestInterval <= 0) return null;

                if (!_tankBusterHistory.TryGetValue(bestTank, out var history) || history.Count == 0)
                    return null;

                var lastEvent = history[^1];
                var timeSinceLast = _currentTime - lastEvent.Timestamp;
                var timeUntilNext = bestInterval - timeSinceLast;

                if (timeUntilNext <= 0) return null;

                return new TankBusterPrediction(
                    timeUntilNext,
                    bestConfidence,
                    lastEvent.DamageAmount,
                    bestTank);
            }
        }
    }

    public float SecondsSinceLastRaidwide
    {
        get
        {
            lock (_historyLock)
            {
                return _lastRaidwideTime > float.MinValue
                    ? _currentTime - _lastRaidwideTime
                    : float.MaxValue;
            }
        }
    }

    public float SecondsSinceLastTankBuster
    {
        get
        {
            lock (_historyLock)
            {
                return _lastTankBusterTime > float.MinValue
                    ? _currentTime - _lastTankBusterTime
                    : float.MaxValue;
            }
        }
    }

    public void Update()
    {
        // Wall-clock frame delta, capped at 0.1s so a stall does not jump the clock.
        var now = DateTime.UtcNow;
        var deltaSeconds = _lastUpdateTime == DateTime.MinValue
            ? 0.016f
            : (float)(now - _lastUpdateTime).TotalSeconds;
        _lastUpdateTime = now;

        deltaSeconds = Math.Min(deltaSeconds, 0.1f);

        _currentTime += deltaSeconds;

        ProcessPendingDamageEvents();

        CleanupOldEvents();
    }

    public void RecordRaidwideDamage(int affectedCount, float averageDamagePercent)
    {
        if (!_config.EnableMechanicAwareness) return;
        if (affectedCount < _config.RaidwideMinTargets) return;
        if (averageDamagePercent < _config.RaidwideMinDamagePercent) return;

        lock (_historyLock)
        {
            var timestamp = _currentTime;
            _raidwideHistory.Add(new RaidwideEvent(timestamp, averageDamagePercent, affectedCount));

            while (_raidwideHistory.Count > MaxEventHistory)
                _raidwideHistory.RemoveAt(0);

            _lastRaidwideTime = timestamp;
            _lastRaidwideDamagePercent = averageDamagePercent;

            DetectRaidwidePattern();
        }
    }

    public void RecordTankBusterDamage(uint tankEntityId, float damagePercent, int damageAmount)
    {
        if (!_config.EnableMechanicAwareness) return;
        if (damagePercent < _config.TankBusterMinDamagePercent) return;

        lock (_historyLock)
        {
            var timestamp = _currentTime;

            if (!_tankBusterHistory.TryGetValue(tankEntityId, out var history))
            {
                history = new List<TankBusterEvent>();
                _tankBusterHistory[tankEntityId] = history;
            }

            history.Add(new TankBusterEvent(timestamp, damageAmount, damagePercent));

            while (history.Count > MaxEventHistory)
                history.RemoveAt(0);

            _lastTankBusterTarget = tankEntityId;
            _lastTankBusterTime = timestamp;
            _lastTankBusterDamage = damageAmount;

            DetectTankBusterPattern(tankEntityId);
        }
    }

    public void Clear()
    {
        lock (_historyLock)
        {
            _raidwideHistory.Clear();
            _tankBusterHistory.Clear();
            _detectedTankBusterIntervals.Clear();
            _tankBusterConfidences.Clear();

            _lastRaidwideTime = float.MinValue;
            _detectedRaidwideInterval = 0f;
            _raidwideIntervalConfidence = 0f;

            _lastTankBusterTarget = 0;
            _lastTankBusterTime = float.MinValue;
        }

        _currentTime = 0f;
        _lastUpdateTime = DateTime.MinValue;
    }

    private void DetectRaidwidePattern()
    {
        if (_raidwideHistory.Count < 2)
        {
            _detectedRaidwideInterval = 0f;
            _raidwideIntervalConfidence = 0f;
            return;
        }

        var intervals = new List<float>();
        for (int i = 1; i < _raidwideHistory.Count; i++)
        {
            var interval = _raidwideHistory[i].Timestamp - _raidwideHistory[i - 1].Timestamp;
            if (interval >= MinPatternIntervalSeconds && interval <= MaxPatternIntervalSeconds)
                intervals.Add(interval);
        }

        if (intervals.Count < 1)
        {
            _detectedRaidwideInterval = 0f;
            _raidwideIntervalConfidence = 0f;
            return;
        }

        var (bestInterval, matchCount) = FindBestInterval(intervals);

        _detectedRaidwideInterval = bestInterval;
        _raidwideIntervalConfidence = (float)matchCount / intervals.Count;
    }

    private void DetectTankBusterPattern(uint tankEntityId)
    {
        if (!_tankBusterHistory.TryGetValue(tankEntityId, out var history) || history.Count < 2)
        {
            _detectedTankBusterIntervals[tankEntityId] = 0f;
            _tankBusterConfidences[tankEntityId] = 0f;
            return;
        }

        var intervals = new List<float>();
        for (int i = 1; i < history.Count; i++)
        {
            var interval = history[i].Timestamp - history[i - 1].Timestamp;
            if (interval >= MinPatternIntervalSeconds && interval <= MaxPatternIntervalSeconds)
                intervals.Add(interval);
        }

        if (intervals.Count < 1)
        {
            _detectedTankBusterIntervals[tankEntityId] = 0f;
            _tankBusterConfidences[tankEntityId] = 0f;
            return;
        }

        var (bestInterval, matchCount) = FindBestInterval(intervals);

        _detectedTankBusterIntervals[tankEntityId] = bestInterval;
        _tankBusterConfidences[tankEntityId] = (float)matchCount / intervals.Count;
    }

    // Mode within tolerance, then the mean of the intervals that match it.
    private (float BestInterval, int MatchCount) FindBestInterval(List<float> intervals)
    {
        if (intervals.Count == 0)
            return (0f, 0);

        if (intervals.Count == 1)
            return (intervals[0], 1);

        float bestInterval = 0f;
        int bestMatchCount = 0;

        foreach (var referenceInterval in intervals)
        {
            var matchCount = 0;
            foreach (var interval in intervals)
            {
                var tolerance = referenceInterval * IntervalTolerancePercent;
                if (Math.Abs(interval - referenceInterval) <= tolerance)
                    matchCount++;
            }

            if (matchCount > bestMatchCount)
            {
                bestMatchCount = matchCount;
                bestInterval = referenceInterval;
            }
        }

        if (bestMatchCount > 0)
        {
            var sum = 0f;
            var count = 0;
            foreach (var interval in intervals)
            {
                var tolerance = bestInterval * IntervalTolerancePercent;
                if (Math.Abs(interval - bestInterval) <= tolerance)
                {
                    sum += interval;
                    count++;
                }
            }
            if (count > 0)
                bestInterval = sum / count;
        }

        return (bestInterval, bestMatchCount);
    }

    private void CleanupOldEvents()
    {
        var cutoff = _currentTime - EventHistoryWindowSeconds;

        lock (_historyLock)
        {
            _raidwideHistory.RemoveAll(e => e.Timestamp < cutoff);

            foreach (var history in _tankBusterHistory.Values)
            {
                history.RemoveAll(e => e.Timestamp < cutoff);
            }
        }
    }
}

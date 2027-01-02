using System;
using System.Collections.Generic;

namespace Daedalus.Services.Resource;

public sealed class MpForecastService : IMpForecastService
{
    // Fractions of max MP per 3s server tick: 2% base, 5.5% more under Lucid Dreaming (550 of 10,000).
    private const float BaseMpRegenPercent = 0.02f;
    private const float LucidDreamingBonusPercent = 0.055f;
    private const float TickInterval = 3.0f;

    private const float TrackingWindowSeconds = 30f;
    private const int MaxTrackedExpenditures = 20;

    // Enter below 30% MP, leave at 50%.
    private const float ConservationMpThreshold = 0.30f;
    private const float ConservationExitThreshold = 0.50f;

    private readonly Queue<(DateTime Time, int Amount)> _recentExpenditures = new();
    private DateTime _lastUpdateTime = DateTime.UtcNow;

    private int _currentMp;
    private int _maxMp = 10000;
    private bool _hasLucidDreaming;
    private bool _isInConservationMode;

    public int CurrentMp => _currentMp;

    public float MpPercent => _maxMp > 0 ? (float)_currentMp / _maxMp : 1f;

    public int MaxMp => _maxMp;

    public bool IsLucidDreamingActive => _hasLucidDreaming;

    public bool IsInConservationMode => _isInConservationMode;

    public void Update(int currentMp, int maxMp, bool hasLucidDreaming)
    {
        _currentMp = currentMp;
        _maxMp = maxMp > 0 ? maxMp : 10000;
        _hasLucidDreaming = hasLucidDreaming;
        _lastUpdateTime = DateTime.UtcNow;

        PruneOldExpenditures();

        UpdateConservationMode();
    }

    public void RecordMpExpenditure(int mpCost)
    {
        if (mpCost <= 0)
            return;

        _recentExpenditures.Enqueue((DateTime.UtcNow, mpCost));

        while (_recentExpenditures.Count > MaxTrackedExpenditures)
            _recentExpenditures.Dequeue();
    }

    public float GetMpRegenRate()
    {
        var baseRegenPerSecond = (_maxMp * BaseMpRegenPercent) / TickInterval;

        var lucidBonus = _hasLucidDreaming
            ? (_maxMp * LucidDreamingBonusPercent) / TickInterval
            : 0f;

        return baseRegenPerSecond + lucidBonus;
    }

    public float GetMpConsumptionRate()
    {
        if (_recentExpenditures.Count == 0)
            return 0f;

        var now = DateTime.UtcNow;
        var totalMp = 0;
        var oldestTime = now;

        foreach (var (time, amount) in _recentExpenditures)
        {
            var age = (now - time).TotalSeconds;
            if (age <= TrackingWindowSeconds)
            {
                totalMp += amount;
                if (time < oldestTime)
                    oldestTime = time;
            }
        }

        if (totalMp == 0)
            return 0f;

        var windowDuration = Math.Max((float)(now - oldestTime).TotalSeconds, 1f);
        return totalMp / windowDuration;
    }

    public float GetNetMpRate()
    {
        return GetMpRegenRate() - GetMpConsumptionRate();
    }

    public float SecondsUntilOom(int reserveMp = 2400)
    {
        var netRate = GetNetMpRate();

        if (netRate >= 0)
            return float.MaxValue;

        var spendableMp = _currentMp - reserveMp;
        if (spendableMp <= 0)
            return 0f;

        return spendableMp / -netRate;
    }

    public float GetTimeUntilMpBelowThreshold(int thresholdMp)
    {
        var netRate = GetNetMpRate();

        if (netRate >= 0)
            return float.MaxValue;

        var mpToLose = _currentMp - thresholdMp;
        if (mpToLose <= 0)
            return 0f;

        return mpToLose / -netRate;
    }

    public int PredictMpAtTime(float secondsFromNow)
    {
        if (secondsFromNow <= 0)
            return _currentMp;

        // Regen arrives in whole server ticks, so 5s counts one tick.
        var ticksInWindow = (int)(secondsFromNow / TickInterval);

        var baseRegenPerTick = _maxMp * BaseMpRegenPercent;
        var lucidBonusPerTick = _hasLucidDreaming ? _maxMp * LucidDreamingBonusPercent : 0;
        var regenPerTick = baseRegenPerTick + lucidBonusPerTick;
        var totalRegen = regenPerTick * ticksInWindow;

        var consumptionRate = GetMpConsumptionRate();
        var totalConsumption = consumptionRate * secondsFromNow;

        var predictedMp = _currentMp + (int)totalRegen - (int)totalConsumption;

        return Math.Clamp(predictedMp, 0, _maxMp);
    }

    public bool CanAffordSpellIn(int mpCost, float castTime)
    {
        if (castTime <= 0)
            return _currentMp >= mpCost;

        var predictedMp = PredictMpAtTime(castTime);

        return predictedMp >= mpCost;
    }

    private void PruneOldExpenditures()
    {
        var now = DateTime.UtcNow;
        while (_recentExpenditures.Count > 0)
        {
            var (time, _) = _recentExpenditures.Peek();
            if ((now - time).TotalSeconds > TrackingWindowSeconds)
                _recentExpenditures.Dequeue();
            else
                break;
        }
    }

    private void UpdateConservationMode()
    {
        var mpPercent = MpPercent;
        var netRate = GetNetMpRate();

        if (_isInConservationMode)
        {
            if (mpPercent >= ConservationExitThreshold && netRate >= 0)
                _isInConservationMode = false;
        }
        else
        {
            if (mpPercent < ConservationMpThreshold && netRate < 0)
                _isInConservationMode = true;
        }
    }
}

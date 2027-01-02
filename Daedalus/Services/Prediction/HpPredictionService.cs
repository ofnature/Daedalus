using System;
using System.Collections.Generic;
using Daedalus.Data;
using Daedalus.Services;
using Daedalus.Services.Party;

namespace Daedalus.Services.Prediction;

/// <summary>
/// Predicted HP with pending heals counted from the moment they are sent, so a target is not healed twice.
/// All of a target's pending heals clear when any local-player heal lands on it.
/// </summary>
public sealed class HpPredictionService : IHpPredictionService, IDisposable
{
    private readonly ICombatEventService _combatEventService;
    private readonly Configuration _configuration;
    private readonly IShieldTrackingService? _shieldTrackingService;
    private readonly IDamageTrendService? _damageTrendService;
    private readonly Func<DateTime> _clock;

    private record PendingHealEntry(int Amount, DateTime RegisteredTime);

    // Keyed by target id; several heals can be pending at once (a GCD plus a weave).
    private readonly Dictionary<uint, List<PendingHealEntry>> _pendingHealsByTarget = new();
    private readonly object _healsLock = new();

    public HpPredictionService(ICombatEventService combatEventService, Configuration configuration)
        : this(combatEventService, configuration, null, null, null)
    {
    }

    public HpPredictionService(
        ICombatEventService combatEventService,
        Configuration configuration,
        IShieldTrackingService? shieldTrackingService,
        IDamageTrendService? damageTrendService,
        Func<DateTime>? clock = null)
    {
        _combatEventService = combatEventService;
        _configuration = configuration;
        _shieldTrackingService = shieldTrackingService;
        _damageTrendService = damageTrendService;
        _clock = clock ?? (() => DateTime.UtcNow);

        _combatEventService.OnLocalPlayerHealLanded += OnHealLanded;
    }

    public void Dispose()
    {
        _combatEventService.OnLocalPlayerHealLanded -= OnHealLanded;
    }

    private void OnHealLanded(uint targetId)
    {
        ClearPendingHeals(targetId);
    }

    /// <summary>Shadow HP plus unexpired pending heals, reduced by the crit variance setting when enabled.</summary>
    public uint GetPredictedHp(uint entityId, uint currentHp, uint maxHp)
    {
        var baseHp = (int)_combatEventService.GetShadowHp(entityId, currentHp);
        var totalPendingHeal = 0;

        List<PendingHealEntry>? localHeals = null;
        lock (_healsLock)
        {
            if (_pendingHealsByTarget.TryGetValue(entityId, out var heals) && heals.Count > 0)
            {
                localHeals = new List<PendingHealEntry>(heals);
            }
        }

        if (localHeals != null)
        {
            var now = _clock();
            foreach (var heal in localHeals)
            {
                if ((now - heal.RegisteredTime).TotalSeconds <= FFXIVTimings.HpPredictionTimeoutSeconds)
                {
                    totalPendingHeal += heal.Amount;
                }
            }
        }

        if (_configuration.Healing.EnableCritVarianceReduction && totalPendingHeal > 0)
        {
            var varianceReduction = _configuration.Healing.CritVarianceReduction;
            totalPendingHeal = (int)(totalPendingHeal * (1f - varianceReduction));
        }

        return (uint)Math.Clamp(baseHp + totalPendingHeal, 0L, (long)maxHp);
    }

    public float GetPredictedHpPercent(uint entityId, uint currentHp, uint maxHp)
    {
        if (maxHp == 0) return 0f;
        return (float)GetPredictedHp(entityId, currentHp, maxHp) / maxHp;
    }

    /// <summary>Call just before executing the heal; repeated heals on one target add up.</summary>
    public void RegisterPendingHeal(uint targetId, int amount)
    {
        var entry = new PendingHealEntry(amount, _clock());

        lock (_healsLock)
        {
            if (!_pendingHealsByTarget.TryGetValue(targetId, out var list))
            {
                list = new List<PendingHealEntry>();
                _pendingHealsByTarget[targetId] = list;
            }
            list.Add(entry);
        }
    }

    /// <summary>Call just before executing the heal; repeated heals on one target add up.</summary>
    public void RegisterPendingAoEHeal(IEnumerable<uint> targetIds, int amountPerTarget)
    {
        var now = _clock();

        lock (_healsLock)
        {
            foreach (var targetId in targetIds)
            {
                var entry = new PendingHealEntry(amountPerTarget, now);

                if (!_pendingHealsByTarget.TryGetValue(targetId, out var list))
                {
                    list = new List<PendingHealEntry>();
                    _pendingHealsByTarget[targetId] = list;
                }
                list.Add(entry);
            }
        }
    }

    public void ClearPendingHeals()
    {
        lock (_healsLock)
        {
            _pendingHealsByTarget.Clear();
        }
    }

    public void ClearPendingHeals(uint targetId)
    {
        lock (_healsLock)
        {
            _pendingHealsByTarget.Remove(targetId);
        }
    }

    /// <summary>Counts expired entries too.</summary>
    public bool HasPendingHeals
    {
        get
        {
            lock (_healsLock)
            {
                foreach (var kvp in _pendingHealsByTarget)
                {
                    if (kvp.Value.Count > 0)
                        return true;
                }
                return false;
            }
        }
    }

    /// <summary>Sum of unexpired pending heals, before the crit variance reduction.</summary>
    public int GetPendingHealAmount(uint targetId)
    {
        lock (_healsLock)
        {
            if (!_pendingHealsByTarget.TryGetValue(targetId, out var heals))
                return 0;

            var now = _clock();
            var total = 0;
            foreach (var h in heals)
            {
                if ((now - h.RegisteredTime).TotalSeconds <= FFXIVTimings.HpPredictionTimeoutSeconds)
                    total += h.Amount;
            }
            return total;
        }
    }

    /// <summary>Target id to unexpired pending total.</summary>
    public IReadOnlyDictionary<uint, int> GetAllPendingHeals()
    {
        lock (_healsLock)
        {
            var now = _clock();
            var result = new Dictionary<uint, int>();

            foreach (var kvp in _pendingHealsByTarget)
            {
                var total = 0;
                foreach (var h in kvp.Value)
                {
                    if ((now - h.RegisteredTime).TotalSeconds <= FFXIVTimings.HpPredictionTimeoutSeconds)
                        total += h.Amount;
                }

                if (total > 0)
                {
                    result[kvp.Key] = total;
                }
            }

            return result;
        }
    }

    public uint GetEffectiveHp(uint entityId, uint currentHp)
    {
        if (_shieldTrackingService == null)
            return currentHp;

        var shieldValue = _shieldTrackingService.GetTotalShieldValue(entityId);
        return (uint)(currentHp + shieldValue);
    }

    public int GetPredictedHpAfterDamage(uint entityId, uint currentHp, uint maxHp, float forecastSeconds = 3f)
    {
        // Shadow HP already includes recent damage the game HP has not shown yet.
        var baseHp = (int)_combatEventService.GetShadowHp(entityId, currentHp);

        var pendingHeals = GetPendingHealAmount(entityId);
        if (_configuration.Healing.EnableCritVarianceReduction && pendingHeals > 0)
        {
            var varianceReduction = _configuration.Healing.CritVarianceReduction;
            pendingHeals = (int)(pendingHeals * (1f - varianceReduction));
        }

        var shieldValue = _shieldTrackingService?.GetTotalShieldValue(entityId) ?? 0;

        var predictedDamage = 0;
        if (_damageTrendService != null)
        {
            var damageRate = _damageTrendService.GetCurrentDamageRate(entityId, forecastSeconds);

            var mitigationPercent = _shieldTrackingService?.GetCombinedMitigation(entityId) ?? 0f;
            var effectiveDamageRate = damageRate * (1f - mitigationPercent);

            predictedDamage = (int)(effectiveDamageRate * forecastSeconds);
        }

        var predictedHp = baseHp + pendingHeals + shieldValue - predictedDamage;

        return (int)Math.Clamp((long)predictedHp, 0L, (long)maxHp);
    }

    public SurvivabilityInfo GetSurvivabilityInfo(uint entityId, uint currentHp, uint maxHp, float forecastSeconds = 3f)
    {
        var pendingHeals = GetPendingHealAmount(entityId);
        if (_configuration.Healing.EnableCritVarianceReduction && pendingHeals > 0)
        {
            var varianceReduction = _configuration.Healing.CritVarianceReduction;
            pendingHeals = (int)(pendingHeals * (1f - varianceReduction));
        }

        var shieldValue = _shieldTrackingService?.GetTotalShieldValue(entityId) ?? 0;
        var mitigationPercent = _shieldTrackingService?.GetCombinedMitigation(entityId) ?? 0f;
        var isInvulnerable = _shieldTrackingService?.IsInvulnerable(entityId) ?? false;

        var damageRate = _damageTrendService?.GetCurrentDamageRate(entityId, forecastSeconds) ?? 0f;
        var effectiveDamageRate = damageRate * (1f - mitigationPercent);
        var predictedDamage = (int)(effectiveDamageRate * forecastSeconds);

        var timeUntilDeath = float.MaxValue;
        if (_damageTrendService != null && !isInvulnerable)
        {
            var effectiveHp = currentHp + (uint)shieldValue;
            timeUntilDeath = _damageTrendService.EstimateTimeToDeath(entityId, effectiveHp, forecastSeconds);

            if (mitigationPercent > 0 && timeUntilDeath < float.MaxValue)
            {
                timeUntilDeath /= (1f - mitigationPercent);
            }
        }

        return new SurvivabilityInfo
        {
            EntityId = entityId,
            CurrentHp = currentHp,
            MaxHp = maxHp,
            PendingHeals = pendingHeals,
            ShieldValue = shieldValue,
            MitigationPercent = mitigationPercent,
            DamageRate = damageRate,
            PredictedDamage = predictedDamage,
            TimeUntilDeath = timeUntilDeath,
            IsInvulnerable = isInvulnerable
        };
    }
}

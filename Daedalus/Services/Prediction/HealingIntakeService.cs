using System;
using System.Collections.Generic;

namespace Daedalus.Services.Prediction;

/// <summary>Healing received per entity over a rolling window, for net HP trends.</summary>
public sealed class HealingIntakeService : IHealingIntakeService, IDisposable
{
    private readonly ICombatEventService _combatEventService;

    private record HealingEntry(int Amount, DateTime Timestamp);

    // Keyed by entity id.
    private readonly Dictionary<uint, List<HealingEntry>> _healingByEntity = new();
    private readonly object _healingLock = new();

    private const float DefaultWindowSeconds = 5f;

    private const int MaxEntriesPerEntity = 100;

    private readonly List<uint> _cleanupKeyBuffer = new();

    public HealingIntakeService(ICombatEventService combatEventService)
    {
        _combatEventService = combatEventService;

        _combatEventService.OnAnyHealReceived += OnHealingReceived;
    }

    public void Dispose()
    {
        _combatEventService.OnAnyHealReceived -= OnHealingReceived;
    }

    private void OnHealingReceived(uint healerEntityId, uint targetEntityId, int amount)
    {
        RecordHealing(targetEntityId, amount);
    }

    public void RecordHealing(uint entityId, int amount)
    {
        if (amount <= 0)
            return;

        var entry = new HealingEntry(amount, DateTime.UtcNow);

        lock (_healingLock)
        {
            if (!_healingByEntity.TryGetValue(entityId, out var list))
            {
                list = new List<HealingEntry>();
                _healingByEntity[entityId] = list;
            }

            list.Add(entry);

            if (list.Count > MaxEntriesPerEntity)
            {
                list.RemoveRange(0, list.Count - MaxEntriesPerEntity);
            }
        }
    }

    public int GetRecentHealingIntake(uint entityId, float windowSeconds = DefaultWindowSeconds)
    {
        lock (_healingLock)
        {
            if (!_healingByEntity.TryGetValue(entityId, out var list))
                return 0;

            var cutoff = DateTime.UtcNow.AddSeconds(-windowSeconds);
            var total = 0;
            foreach (var h in list)
            {
                if (h.Timestamp >= cutoff)
                    total += h.Amount;
            }
            return total;
        }
    }

    public float GetHealingRate(uint entityId, float windowSeconds = DefaultWindowSeconds)
    {
        if (windowSeconds <= 0)
            return 0f;

        var totalHealing = GetRecentHealingIntake(entityId, windowSeconds);
        return totalHealing / windowSeconds;
    }

    /// <summary>Sums every tracked entity, not only party members.</summary>
    public int GetPartyHealingIntake(float windowSeconds = DefaultWindowSeconds)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-windowSeconds);

        lock (_healingLock)
        {
            var total = 0;
            foreach (var kvp in _healingByEntity)
            {
                foreach (var h in kvp.Value)
                {
                    if (h.Timestamp >= cutoff)
                        total += h.Amount;
                }
            }
            return total;
        }
    }

    public float GetPartyHealingRate(float windowSeconds = DefaultWindowSeconds)
    {
        if (windowSeconds <= 0)
            return 0f;

        var totalHealing = GetPartyHealingIntake(windowSeconds);
        return totalHealing / windowSeconds;
    }

    public void Clear()
    {
        lock (_healingLock)
        {
            _healingByEntity.Clear();
        }
    }

    public void ClearEntity(uint entityId)
    {
        lock (_healingLock)
        {
            _healingByEntity.Remove(entityId);
        }
    }

    internal void CleanupExpiredEntries(float maxAgeSeconds = 30f)
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-maxAgeSeconds);

        lock (_healingLock)
        {
            foreach (var kvp in _healingByEntity)
            {
                kvp.Value.RemoveAll(h => h.Timestamp < cutoff);
            }

            _cleanupKeyBuffer.Clear();
            foreach (var kvp in _healingByEntity)
            {
                if (kvp.Value.Count == 0)
                    _cleanupKeyBuffer.Add(kvp.Key);
            }
            foreach (var key in _cleanupKeyBuffer)
            {
                _healingByEntity.Remove(key);
            }
        }
    }
}

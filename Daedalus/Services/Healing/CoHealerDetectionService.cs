using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Services.Party;

namespace Daedalus.Services.Healing;

public sealed class CoHealerDetectionService : ICoHealerDetectionService, IDisposable
{
    private readonly ICombatEventService _combatEventService;
    private readonly IPartyList _partyList;
    private readonly IObjectTable _objectTable;
    private readonly HealingConfig _config;
    private readonly IPartyCoordinationService? _partyCoordination;

    private uint? _coHealerEntityId;
    private uint _coHealerJobId;

    private readonly List<HealRecord> _coHealerHeals = new();
    private readonly Dictionary<uint, int> _pendingHeals = new();
    private const int MaxHealHistory = 50;
    private const float PendingHealDuration = 2.5f; // seconds

    private DateTime _lastHealTime = DateTime.MinValue;

    // OnHealReceived runs on the hook thread; Update and the getters on the framework thread.
    private readonly object _healLock = new();

    private record HealRecord(DateTime Timestamp, uint TargetId, int Amount);

    public CoHealerDetectionService(
        ICombatEventService combatEventService,
        IPartyList partyList,
        IObjectTable objectTable,
        HealingConfig config,
        IPartyCoordinationService? partyCoordination = null)
    {
        _combatEventService = combatEventService;
        _partyList = partyList;
        _objectTable = objectTable;
        _config = config;
        _partyCoordination = partyCoordination;

        _combatEventService.OnAnyHealReceived += OnHealReceived;
    }

    /// <summary>From the party scan or IPC.</summary>
    public bool HasCoHealer
    {
        get
        {
            lock (_healLock)
                return _coHealerEntityId.HasValue || _partyCoordination?.HasRemoteHealers == true;
        }
    }
    public uint? CoHealerEntityId { get { lock (_healLock) return _coHealerEntityId; } }
    public uint CoHealerJobId { get { lock (_healLock) return _coHealerJobId; } }

    public bool IsCoHealerActive
    {
        get
        {
            if (!HasCoHealer) return false;
            lock (_healLock)
            {
                var secondsSinceHeal = (float)(DateTime.UtcNow - _lastHealTime).TotalSeconds;
                return secondsSinceHeal <= _config.CoHealerActiveWindow;
            }
        }
    }

    public float CoHealerHps
    {
        get
        {
            if (!HasCoHealer) return 0f;

            lock (_healLock)
            {
                if (_coHealerHeals.Count == 0) return 0f;

                var now = DateTime.UtcNow;
                var windowStart = now.AddSeconds(-_config.CoHealerActiveWindow);
                var totalHealing = 0;

                foreach (var heal in _coHealerHeals)
                {
                    if (heal.Timestamp >= windowStart)
                        totalHealing += heal.Amount;
                }

                return totalHealing / _config.CoHealerActiveWindow;
            }
        }
    }

    /// <summary>Includes IPC reservations.</summary>
    public IReadOnlyDictionary<uint, int> CoHealerPendingHeals
    {
        get
        {
            Dictionary<uint, int> localCopy;
            lock (_healLock)
            {
                localCopy = new Dictionary<uint, int>(_pendingHeals);
            }

            if (_partyCoordination == null || !_partyCoordination.IsPartyCoordinationEnabled)
                return localCopy;

            var remoteReservations = _partyCoordination.GetRemoteReservations();

            foreach (var kvp in remoteReservations)
            {
                if (localCopy.TryGetValue(kvp.Key, out var existing))
                    localCopy[kvp.Key] = existing + kvp.Value.EstimatedHealAmount;
                else
                    localCopy[kvp.Key] = kvp.Value.EstimatedHealAmount;
            }

            return localCopy;
        }
    }

    public float SecondsSinceLastHeal
    {
        get
        {
            lock (_healLock)
            {
                if (_lastHealTime == DateTime.MinValue)
                    return float.MaxValue;
                return (float)(DateTime.UtcNow - _lastHealTime).TotalSeconds;
            }
        }
    }

    public void Update(uint localPlayerEntityId)
    {
        if (!_config.EnableCoHealerAwareness)
        {
            lock (_healLock)
            {
                _coHealerEntityId = null;
                _coHealerJobId = 0;
            }
            return;
        }

        ScanPartyForCoHealer(localPlayerEntityId);

        lock (_healLock)
        {
            CleanupPendingHeals();
            CleanupHealHistory();
        }
    }

    public void Clear()
    {
        lock (_healLock)
        {
            _coHealerEntityId = null;
            _coHealerJobId = 0;
            _coHealerHeals.Clear();
            _pendingHeals.Clear();
            _lastHealTime = DateTime.MinValue;
        }
    }

    private void ScanPartyForCoHealer(uint localPlayerEntityId)
    {
        uint? foundEntityId = null;
        uint foundJobId = 0;

        // Only 8-player parties have a second healer.
        if (_partyList.Length > 4)
        {
            foreach (var member in _partyList)
            {
                if (member == null || member.EntityId == localPlayerEntityId)
                    continue;

                var character = _objectTable.SearchById(member.EntityId) as IPlayerCharacter;
                if (character == null)
                    continue;

                var jobId = character.ClassJob.RowId;
                if (JobRegistry.IsHealer(jobId))
                {
                    foundEntityId = member.EntityId;
                    foundJobId = jobId;
                    break;
                }
            }
        }

        lock (_healLock)
        {
            _coHealerEntityId = foundEntityId;
            _coHealerJobId = foundJobId;
        }
    }

    private void OnHealReceived(uint healerEntityId, uint targetEntityId, int amount)
    {
        uint? localCoHealerId;
        lock (_healLock) { localCoHealerId = _coHealerEntityId; }

        var hasCoHealer = localCoHealerId.HasValue || _partyCoordination?.HasRemoteHealers == true;
        if (!hasCoHealer || healerEntityId != localCoHealerId)
            return;

        var now = DateTime.UtcNow;

        lock (_healLock)
        {
            _lastHealTime = now;

            _coHealerHeals.Add(new HealRecord(now, targetEntityId, amount));
            if (_coHealerHeals.Count > MaxHealHistory)
                _coHealerHeals.RemoveAt(0);

            // The landed heal resolves any pending one; guess a follow-up at 30% of it.
            if (_pendingHeals.ContainsKey(targetEntityId))
            {
                _pendingHeals.Remove(targetEntityId);
            }

            var estimatedFollowUp = (int)(amount * 0.3f);
            if (estimatedFollowUp > 0)
            {
                _pendingHeals[targetEntityId] = estimatedFollowUp;
            }
        }
    }

    private void CleanupPendingHeals()
    {
        // No cast tracking, so a pending heal lasts PendingHealDuration after the last heal on that target.
        var keysToRemove = new List<uint>();
        var now = DateTime.UtcNow;

        foreach (var kvp in _pendingHeals)
        {
            var hasRecentHeal = false;
            foreach (var heal in _coHealerHeals)
            {
                if (heal.TargetId == kvp.Key &&
                    (now - heal.Timestamp).TotalSeconds < PendingHealDuration)
                {
                    hasRecentHeal = true;
                    break;
                }
            }

            if (!hasRecentHeal)
                keysToRemove.Add(kvp.Key);
        }

        foreach (var key in keysToRemove)
            _pendingHeals.Remove(key);
    }

    private void CleanupHealHistory()
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-_config.CoHealerActiveWindow - 5);
        _coHealerHeals.RemoveAll(h => h.Timestamp < cutoff);
    }

    public void Dispose()
    {
        _combatEventService.OnAnyHealReceived -= OnHealReceived;
    }
}

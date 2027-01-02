using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Ipc;

namespace Daedalus.Services.Party;

public sealed class PartyCoordinationService : IPartyCoordinationService
{
    private readonly PartyCoordinationConfig _config;
    private readonly IPluginLog _log;

    private readonly Guid _instanceId = Guid.NewGuid();

    private readonly Dictionary<Guid, RemoteDaedalusInstance> _remoteInstances = new();

    private readonly Dictionary<uint, HealReservation> _localReservations = new();
    private readonly Dictionary<uint, HealReservation> _remoteReservations = new();

    // Keyed by action id.
    private readonly Dictionary<uint, List<RemoteCooldownInfo>> _remoteCooldowns = new();

    private AoEHealReservation? _remoteAoEReservation;

    // Keyed by action id.
    private readonly Dictionary<uint, List<RemoteRaidBuffState>> _remoteRaidBuffStates = new();

    private DateTime? _burstWindowStart;
    private float _burstWindowDuration;
    private uint _burstWindowTriggerAction;

    private readonly Dictionary<Guid, RemoteHealerGaugeState> _remoteHealerGauges = new();

    private readonly Dictionary<Guid, RemoteHealerRole> _remoteHealerRoles = new();
    private uint _localJobId;
    private HealerRole _localDeclaredRole = HealerRole.Auto;

    private readonly List<RemoteGroundEffect> _remoteGroundEffects = new();

    private readonly Dictionary<uint, RaiseReservation> _localRaiseReservations = new();
    private readonly Dictionary<uint, RaiseReservation> _remoteRaiseReservations = new();

    private readonly Dictionary<uint, CleanseReservation> _localCleanseReservations = new();
    private readonly Dictionary<uint, CleanseReservation> _remoteCleanseReservations = new();

    private readonly Dictionary<uint, InterruptReservation> _localInterruptReservations = new();
    private readonly Dictionary<uint, InterruptReservation> _remoteInterruptReservations = new();
    private readonly Dictionary<(uint EntityId, uint ActionId), PhantomActionReservation> _localPhantomActionReservations = new();
    private readonly Dictionary<(uint EntityId, uint ActionId), PhantomActionReservation> _remotePhantomActionReservations = new();

    private readonly Dictionary<uint, TankSwapReservation> _localTankSwapReservations = new();
    private readonly Dictionary<uint, TankSwapReservation> _remoteTankSwapReservations = new();
    // Kept apart from requests so the requester can see its request was confirmed.
    private readonly Dictionary<uint, TankSwapReservation> _remoteTankSwapConfirmations = new();
    // Target entity id to the time until which this toon, having given aggro away, must not Provoke it back.
    private readonly Dictionary<uint, DateTime> _recentSwapGiverUntil = new();
    private const double RecentSwapGiverSeconds = 10.0;
    private DateTime _manualSwapArmedUntil = DateTime.MinValue;
    private const double ManualSwapArmSeconds = 5.0;

    private DateTime _lastHeartbeatSent = DateTime.MinValue;
    private DateTime _lastGaugeBroadcast = DateTime.MinValue;

    private bool _cachedHasRemoteHealers;
    private bool _cachedHasRemoteDps;

    // Guards all remote state against concurrent IPC callbacks.
    private readonly object _stateLock = new();

    public event Action<HeartbeatMessage>? OnHeartbeatReady;
    public event Action<HealIntentMessage>? OnHealIntentReady;
    public event Action<HealLandedMessage>? OnHealLandedReady;
    public event Action<CooldownUsedMessage>? OnCooldownUsedReady;
    public event Action<AoEHealIntentMessage>? OnAoEHealIntentReady;
    public event Action<RaidBuffIntentMessage>? OnRaidBuffIntentReady;
    public event Action<BurstWindowStartMessage>? OnBurstWindowStartReady;
    public event Action<GaugeStateMessage>? OnGaugeStateReady;
    public event Action<RoleDeclarationMessage>? OnRoleDeclarationReady;
    public event Action<GroundEffectPlacedMessage>? OnGroundEffectPlacedReady;
    public event Action<RaiseIntentMessage>? OnRaiseIntentReady;
    public event Action<CleanseIntentMessage>? OnCleanseIntentReady;
    public event Action<InterruptIntentMessage>? OnInterruptIntentReady;

    public event Action<PhantomActionIntentMessage>? OnPhantomActionIntentReady;
    public event Action<TankSwapIntentMessage>? OnTankSwapIntentReady;

    private readonly Func<DateTime> _clock;

    public PartyCoordinationService(PartyCoordinationConfig config, IPluginLog log, Func<DateTime>? clock = null)
    {
        _config = config;
        _log = log;
        _clock = clock ?? (() => DateTime.UtcNow);
    }

    #region IPartyCoordinationService Implementation

    public bool IsPartyCoordinationEnabled => _config.EnablePartyCoordination;

    public int RemoteInstanceCount { get { lock (_stateLock) return _remoteInstances.Count; } }

    public bool HasRemoteHealers
    {
        get
        {
            lock (_stateLock)
                return _cachedHasRemoteHealers;
        }
    }

    public Guid InstanceId => _instanceId;

    public bool IsTargetReservedByOther(uint entityId)
    {
        if (!_config.EnablePartyCoordination)
            return false;

        lock (_stateLock)
        {
            if (_remoteReservations.TryGetValue(entityId, out var reservation))
            {
                var elapsed = (_clock() - reservation.ReservedAt).TotalMilliseconds;
                if (elapsed < _config.HealReservationExpiryMs)
                    return true;

                _remoteReservations.Remove(entityId);
            }

            return false;
        }
    }

    public bool ReserveTarget(uint entityId, int healAmount, uint actionId, int castTimeMs = 0)
    {
        if (!_config.EnablePartyCoordination)
            return true;

        var now = _clock();

        lock (_stateLock)
        {
            // Checked under the same lock as the local write.
            if (_remoteReservations.TryGetValue(entityId, out var existing))
            {
                var elapsed = (_clock() - existing.ReservedAt).TotalMilliseconds;
                if (elapsed < _config.HealReservationExpiryMs)
                    return false;

                _remoteReservations.Remove(entityId);
            }

            var reservation = new HealReservation
            {
                InstanceId = _instanceId,
                TargetEntityId = entityId,
                EstimatedHealAmount = healAmount,
                ActionId = actionId,
                ReservedAt = now,
                ExpectedLandingTime = now.AddMilliseconds(castTimeMs)
            };

            _localReservations[entityId] = reservation;
        }

        if (healAmount >= _config.MinHealAmountToBroadcast)
        {
            var message = new HealIntentMessage(_instanceId, entityId, healAmount, actionId, castTimeMs);
            OnHealIntentReady?.Invoke(message);

            if (_config.LogCoordinationEvents)
                _log.Debug("[PartyCoord] Reserved target {0} for heal ({1} HP, action {2})", entityId, healAmount, actionId);
        }

        return true;
    }

    public void OnHealLanded(uint entityId, int amount, uint actionId)
    {
        if (!_config.EnablePartyCoordination)
            return;

        lock (_stateLock)
            _localReservations.Remove(entityId);

        if (amount >= _config.MinHealAmountToBroadcast)
        {
            var message = new HealLandedMessage(_instanceId, entityId, amount, actionId);
            OnHealLandedReady?.Invoke(message);

            if (_config.LogCoordinationEvents)
                _log.Debug("[PartyCoord] Heal landed on {0} ({1} HP, action {2})", entityId, amount, actionId);
        }
    }

    public void OnCooldownUsed(uint actionId, int recastTimeMs)
    {
        if (!_config.EnablePartyCoordination || !_config.BroadcastMajorCooldowns)
            return;

        var message = new CooldownUsedMessage(_instanceId, actionId, recastTimeMs);
        OnCooldownUsedReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Cooldown used: action {0}, recast {1}ms", actionId, recastTimeMs);
    }

    public IReadOnlyDictionary<uint, HealReservation> GetRemoteReservations()
    {
        lock (_stateLock)
            return new Dictionary<uint, HealReservation>(_remoteReservations);
    }

    public IReadOnlyList<RemoteDaedalusInstance> GetRemoteInstances()
    {
        lock (_stateLock)
            return _remoteInstances.Values.ToList();
    }

    public int GetRemotePendingHealAmount(uint entityId)
    {
        if (!_config.EnablePartyCoordination)
            return 0;

        lock (_stateLock)
        {
            if (_remoteReservations.TryGetValue(entityId, out var reservation))
            {
                var elapsed = (_clock() - reservation.ReservedAt).TotalMilliseconds;
                if (elapsed < _config.HealReservationExpiryMs)
                    return reservation.EstimatedHealAmount;
            }

            return 0;
        }
    }

    #region AoE Heal Coordination

    public bool IsAoEHealReservedByOther()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableAoEHealCoordination)
            return false;

        lock (_stateLock)
        {
            if (_remoteAoEReservation != null && !_remoteAoEReservation.IsExpired)
                return true;

            _remoteAoEReservation = null;
            return false;
        }
    }

    public void ReserveAoEHeal(uint actionId, int healPotency, int castTimeMs)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableAoEHealCoordination)
            return;

        var message = new AoEHealIntentMessage(_instanceId, actionId, healPotency, castTimeMs);
        OnAoEHealIntentReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Reserved AoE heal (action {0}, potency {1})", actionId, healPotency);
    }

    #endregion

    #region Cooldown Coordination

    public bool IsCooldownActiveRemotely(uint actionId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return false;

        lock (_stateLock)
        {
            if (!_remoteCooldowns.TryGetValue(actionId, out var list))
                return false;

            return list.Exists(c => c.IsOnCooldown);
        }
    }

    public int GetRemoteCooldownCount(uint actionId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return 0;

        lock (_stateLock)
        {
            if (!_remoteCooldowns.TryGetValue(actionId, out var list))
                return 0;

            var count = 0;
            foreach (var cd in list)
            {
                if (cd.IsOnCooldown)
                    count++;
            }
            return count;
        }
    }

    public float GetShortestRemoteCooldownRemaining(uint actionId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return 0;

        lock (_stateLock)
        {
            if (!_remoteCooldowns.TryGetValue(actionId, out var list))
                return 0;

            var shortest = float.MaxValue;
            var found = false;

            foreach (var cd in list)
            {
                if (cd.IsOnCooldown && cd.RemainingSeconds < shortest)
                {
                    shortest = cd.RemainingSeconds;
                    found = true;
                }
            }

            return found ? shortest : 0;
        }
    }

    public bool WasPartyMitigationUsedRecently(float withinSeconds = 3f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return false;

        lock (_stateLock)
        {
            foreach (var kvp in _remoteCooldowns)
            {
                if (!CoordinatedCooldowns.IsCoordinatedCooldown(kvp.Key))
                    continue;

                foreach (var cd in kvp.Value)
                {
                    if (cd.SecondsSinceUsed <= withinSeconds)
                        return true;
                }
            }

            return false;
        }
    }

    public bool WasPersonalDefensiveUsedRecently(float withinSeconds = 3f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return false;

        lock (_stateLock)
        {
            foreach (var kvp in _remoteCooldowns)
            {
                if (!CoordinatedCooldowns.IsPersonalDefensive(kvp.Key))
                    continue;

                foreach (var cd in kvp.Value)
                {
                    if (cd.SecondsSinceUsed <= withinSeconds)
                        return true;
                }
            }

            return false;
        }
    }

    public bool WasInvulnerabilityUsedRecently(float withinSeconds = 5f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return false;

        lock (_stateLock)
        {
            foreach (var kvp in _remoteCooldowns)
            {
                if (!CoordinatedCooldowns.IsInvulnerability(kvp.Key))
                    continue;

                foreach (var cd in kvp.Value)
                {
                    if (cd.SecondsSinceUsed <= withinSeconds)
                        return true;
                }
            }

            return false;
        }
    }

    public IReadOnlyList<RemoteCooldownInfo> GetRemoteCooldowns(uint actionId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return Array.Empty<RemoteCooldownInfo>();

        lock (_stateLock)
        {
            if (!_remoteCooldowns.TryGetValue(actionId, out var list))
                return Array.Empty<RemoteCooldownInfo>();

            // A snapshot, so the caller iterates outside the lock.
            var active = new List<RemoteCooldownInfo>();
            foreach (var cd in list)
            {
                if (cd.IsOnCooldown)
                    active.Add(cd);
            }
            return active;
        }
    }

    public bool WasActionUsedByOther(uint actionId, float withinSeconds)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCooldownCoordination)
            return false;

        lock (_stateLock)
        {
            if (!_remoteCooldowns.TryGetValue(actionId, out var list))
                return false;

            foreach (var cd in list)
            {
                if (cd.SecondsSinceUsed <= withinSeconds)
                    return true;
            }
        }
        return false;
    }

    #endregion

    #region Raid Buff Coordination

    public bool HasRemoteDps
    {
        get
        {
            lock (_stateLock)
                return _cachedHasRemoteDps;
        }
    }

    public bool HasPendingRaidBuffIntent(float withinSeconds = 5f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return false;

        var now = DateTime.UtcNow;

        lock (_stateLock)
        {
            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.IsIntentOnly && !state.IsIntentExpired)
                    {
                        var expectedActivation = state.IntentAnnouncedAt.AddSeconds(state.PlannedDelaySeconds);
                        var timeUntilActivation = (expectedActivation - now).TotalSeconds;
                        if (timeUntilActivation <= withinSeconds && timeUntilActivation >= -1)
                            return true;
                    }
                }
            }

            return false;
        }
    }

    public IReadOnlyList<RemoteRaidBuffState> GetPendingRaidBuffIntents()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return Array.Empty<RemoteRaidBuffState>();

        lock (_stateLock)
        {
            var result = new List<RemoteRaidBuffState>();

            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.IsIntentOnly && !state.IsIntentExpired)
                        result.Add(state);
                }
            }

            return result;
        }
    }

    public bool IsInBurstWindow()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return false;

        lock (_stateLock)
        {
            if (_burstWindowStart.HasValue)
            {
                var elapsed = (DateTime.UtcNow - _burstWindowStart.Value).TotalSeconds;
                if (elapsed < _burstWindowDuration)
                    return true;
            }

            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.IsBuffActive)
                        return true;
                }
            }

            return false;
        }
    }

    public float GetBurstWindowRemaining()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return 0;

        lock (_stateLock)
        {
            float maxRemaining = 0;

            if (_burstWindowStart.HasValue)
            {
                var elapsed = (float)(DateTime.UtcNow - _burstWindowStart.Value).TotalSeconds;
                var remaining = _burstWindowDuration - elapsed;
                if (remaining > maxRemaining)
                    maxRemaining = remaining;
            }

            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.BuffRemainingSeconds > maxRemaining)
                        maxRemaining = state.BuffRemainingSeconds;
                }
            }

            return Math.Max(0, maxRemaining);
        }
    }

    public void AnnounceRaidBuffIntent(uint actionId, float secondsUntilActivation = 0f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return;

        if (!CoordinatedRaidBuffs.IsCoordinatedRaidBuff(actionId))
            return;

        var duration = CoordinatedRaidBuffs.GetBuffDuration(actionId);
        var message = new RaidBuffIntentMessage(_instanceId, actionId, secondsUntilActivation, duration);
        OnRaidBuffIntentReady?.Invoke(message);

        if (_config.LogRaidBuffCoordination)
            _log.Debug("[PartyCoord] Announced raid buff intent: action {0}, activating in {1:F1}s", actionId, secondsUntilActivation);
    }

    public void OnRaidBuffUsed(uint actionId, int recastTimeMs)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return;

        if (!CoordinatedRaidBuffs.IsCoordinatedRaidBuff(actionId))
            return;

        var duration = CoordinatedRaidBuffs.GetBuffDuration(actionId);
        var isMajorBurst = recastTimeMs >= 100_000;

        lock (_stateLock)
        {
            _burstWindowStart = DateTime.UtcNow;
            _burstWindowDuration = duration;
            _burstWindowTriggerAction = actionId;
        }

        var message = new BurstWindowStartMessage(_instanceId, actionId, duration, isMajorBurst);
        OnBurstWindowStartReady?.Invoke(message);

        if (_config.LogRaidBuffCoordination)
            _log.Debug("[PartyCoord] Raid buff activated: action {0}, duration {1:F1}s, major={2}", actionId, duration, isMajorBurst);
    }

    public bool IsRaidBuffAligned(uint actionId, float toleranceSeconds = 0f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return true;

        if (toleranceSeconds <= 0)
            toleranceSeconds = _config.MaxBuffDesyncSeconds;

        lock (_stateLock)
        {
            if (!_remoteRaidBuffStates.TryGetValue(actionId, out var states) || states.Count == 0)
                return true;

            foreach (var state in states)
            {
                var remoteCdRemaining = state.CooldownRemainingSeconds;

                // A remote that used it more than the tolerance ago is out of step with a use now.
                if (remoteCdRemaining > toleranceSeconds)
                {
                    if (_config.LogRaidBuffCoordination)
                        _log.Debug("[PartyCoord] Raid buff desynced: action {0}, remote CD remaining {1:F1}s > tolerance {2:F1}s",
                            actionId, remoteCdRemaining, toleranceSeconds);
                    return false;
                }
            }

            return true;
        }
    }

    public BurstWindowState GetBurstWindowState()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return BurstWindowState.NoInfo;

        bool hasRemoteDps;
        bool isActive;
        float remainingSeconds;
        List<RemoteRaidBuffState> pendingIntents;

        lock (_stateLock)
        {
            hasRemoteDps = _cachedHasRemoteDps;
            if (!hasRemoteDps)
                return BurstWindowState.NoInfo;

            var now = DateTime.UtcNow;
            isActive = false;
            if (_burstWindowStart.HasValue)
            {
                var elapsed = (now - _burstWindowStart.Value).TotalSeconds;
                if (elapsed < _burstWindowDuration)
                    isActive = true;
            }
            if (!isActive)
            {
                foreach (var kvp in _remoteRaidBuffStates)
                {
                    foreach (var state in kvp.Value)
                    {
                        if (state.IsBuffActive)
                        {
                            isActive = true;
                            break;
                        }
                    }
                    if (isActive) break;
                }
            }

            float maxRemaining = 0;
            if (_burstWindowStart.HasValue)
            {
                var elapsed = (float)(now - _burstWindowStart.Value).TotalSeconds;
                var remaining = _burstWindowDuration - elapsed;
                if (remaining > maxRemaining)
                    maxRemaining = remaining;
            }
            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.BuffRemainingSeconds > maxRemaining)
                        maxRemaining = state.BuffRemainingSeconds;
                }
            }
            remainingSeconds = Math.Max(0, maxRemaining);

            pendingIntents = new List<RemoteRaidBuffState>();
            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.IsIntentOnly && !state.IsIntentExpired)
                        pendingIntents.Add(state);
                }
            }
        }

        var pendingCount = pendingIntents.Count;

        float secondsUntilBurst = -1f;
        if (isActive)
        {
            secondsUntilBurst = 0f;
        }
        else if (pendingCount > 0)
        {
            var now = DateTime.UtcNow;
            foreach (var intent in pendingIntents)
            {
                var expectedActivation = intent.IntentAnnouncedAt.AddSeconds(intent.PlannedDelaySeconds);
                var timeUntil = (float)(expectedActivation - now).TotalSeconds;
                if (timeUntil > 0 && (secondsUntilBurst < 0 || timeUntil < secondsUntilBurst))
                    secondsUntilBurst = timeUntil;
            }
        }

        return new BurstWindowState
        {
            IsActive = isActive,
            IsImminent = pendingCount > 0 && !isActive,
            SecondsUntilBurst = secondsUntilBurst,
            SecondsRemaining = remainingSeconds,
            PendingBurstCount = pendingCount,
            HasBurstInfo = true
        };
    }

    public bool IsBurstImminentOrActive(float imminentSeconds = 5f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return false;

        if (IsInBurstWindow())
            return true;

        return HasPendingRaidBuffIntent(imminentSeconds);
    }

    public float GetSecondsUntilBurst()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaidBuffCoordination)
            return -1f;

        if (IsInBurstWindow())
            return 0f;

        var now = DateTime.UtcNow;
        float soonest = float.MaxValue;

        lock (_stateLock)
        {
            foreach (var kvp in _remoteRaidBuffStates)
            {
                foreach (var state in kvp.Value)
                {
                    if (state.IsIntentOnly && !state.IsIntentExpired)
                    {
                        var expectedActivation = state.IntentAnnouncedAt.AddSeconds(state.PlannedDelaySeconds);
                        var timeUntil = (float)(expectedActivation - now).TotalSeconds;
                        if (timeUntil > 0 && timeUntil < soonest)
                            soonest = timeUntil;
                    }
                }
            }
        }

        return soonest < float.MaxValue ? soonest : -1f;
    }

    #endregion

    #region Healer Gauge Coordination

    public void BroadcastGaugeState(uint jobId, int primary, int secondary, int tertiary)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerGaugeSharing)
            return;

        var message = new GaugeStateMessage(_instanceId, jobId, primary, secondary, tertiary);
        OnGaugeStateReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Broadcasting gauge state: {0}/{1}/{2}", primary, secondary, tertiary);
    }

    public RemoteHealerGaugeState? GetRemoteHealerGaugeState(Guid instanceId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerGaugeSharing)
            return null;

        lock (_stateLock)
            return _remoteHealerGauges.TryGetValue(instanceId, out var state) ? state : null;
    }

    public IReadOnlyList<RemoteHealerGaugeState> GetAllRemoteHealerGaugeStates()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerGaugeSharing)
            return Array.Empty<RemoteHealerGaugeState>();

        lock (_stateLock)
            return _remoteHealerGauges.Values.ToList();
    }

    public bool IsAnyRemoteHealerResourceRich(int minimumPrimaryResource = 2)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerGaugeSharing)
            return false;

        lock (_stateLock)
        {
            foreach (var state in _remoteHealerGauges.Values)
            {
                if (state.PrimaryResource >= minimumPrimaryResource)
                    return true;
            }

            return false;
        }
    }

    #endregion

    #region Healer Role Coordination

    public void DeclareHealerRole(uint jobId, HealerRole role)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerRoleCoordination)
            return;

        _localJobId = jobId;
        _localDeclaredRole = role;

        var priority = GetHealerJobPriority(jobId);
        var message = new RoleDeclarationMessage(_instanceId, jobId, role, priority);
        OnRoleDeclarationReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Declared healer role: {0} (priority {1})", role, priority);
    }

    public bool IsPrimaryHealer
    {
        get
        {
            if (!_config.EnablePartyCoordination || !_config.EnableHealerRoleCoordination)
                return true;

            if (_localDeclaredRole == HealerRole.Primary)
                return true;
            if (_localDeclaredRole == HealerRole.Secondary)
                return false;

            var localPriority = GetHealerJobPriority(_localJobId);

            lock (_stateLock)
            {
                foreach (var remoteRole in _remoteHealerRoles.Values)
                {
                    if (remoteRole.JobPriority < localPriority)
                        return false;

                    // Same priority: the lower instance id is primary.
                    if (remoteRole.JobPriority == localPriority &&
                        remoteRole.InstanceId.CompareTo(_instanceId) < 0)
                        return false;
                }

                return true;
            }
        }
    }

    public RemoteHealerRole? GetRemoteHealerRole(Guid instanceId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerRoleCoordination)
            return null;

        lock (_stateLock)
            return _remoteHealerRoles.TryGetValue(instanceId, out var role) ? role : null;
    }

    public IReadOnlyList<RemoteHealerRole> GetAllRemoteHealerRoles()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableHealerRoleCoordination)
            return Array.Empty<RemoteHealerRole>();

        lock (_stateLock)
            return _remoteHealerRoles.Values.ToList();
    }

    public int GetHealerJobPriority(uint jobId)
    {
        return jobId switch
        {
            JobRegistry.WhiteMage or JobRegistry.Conjurer => 1,
            JobRegistry.Astrologian => 2,
            JobRegistry.Scholar or JobRegistry.Arcanist => 3,
            JobRegistry.Sage => 4,
            _ => 99,
        };
    }

    #endregion

    #region Ground Effect Coordination

    public bool WouldOverlapWithRemoteGroundEffect(Vector3 position, uint actionId, float overlapThreshold = 0.5f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableGroundEffectCoordination)
            return false;

        var info = CoordinatedGroundEffects.GetEffectInfo(actionId);
        if (info == null)
            return false;

        var localRadius = info.Value.Radius;

        lock (_stateLock)
        {
            foreach (var remote in _remoteGroundEffects)
            {
                if (remote.IsExpired)
                    continue;

                var distance = Vector3.Distance(position, remote.Position);

                var sumOfRadii = localRadius + remote.Radius;
                if (distance < sumOfRadii)
                {
                    // 0 is just touching, 1 is the same center.
                    var overlap = 1f - (distance / sumOfRadii);
                    if (overlap >= overlapThreshold)
                    {
                        if (_config.LogCoordinationEvents)
                            _log.Debug("[PartyCoord] Ground effect would overlap: {0} at ({1:F1},{2:F1},{3:F1}) overlaps {4:P0} with remote {5}",
                                actionId, position.X, position.Y, position.Z, overlap, remote.ActionId);
                        return true;
                    }
                }
            }

            return false;
        }
    }

    public void OnGroundEffectPlaced(uint actionId, Vector3 position)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableGroundEffectCoordination)
            return;

        var info = CoordinatedGroundEffects.GetEffectInfo(actionId);
        if (info == null)
            return;

        var message = new GroundEffectPlacedMessage(
            _instanceId,
            actionId,
            position.X,
            position.Y,
            position.Z,
            info.Value.Radius,
            info.Value.Duration);

        OnGroundEffectPlacedReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Ground effect placed: {0} at ({1:F1},{2:F1},{3:F1})",
                actionId, position.X, position.Y, position.Z);
    }

    public IReadOnlyList<RemoteGroundEffect> GetActiveRemoteGroundEffects()
    {
        if (!_config.EnablePartyCoordination || !_config.EnableGroundEffectCoordination)
            return Array.Empty<RemoteGroundEffect>();

        lock (_stateLock)
            return _remoteGroundEffects.Where(e => !e.IsExpired).ToList();
    }

    public bool IsRemoteGroundEffectActiveNear(Vector3 position, float radius = 8f)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableGroundEffectCoordination)
            return false;

        lock (_stateLock)
        {
            foreach (var effect in _remoteGroundEffects)
            {
                if (effect.IsExpired)
                    continue;

                var distance = Vector3.Distance(position, effect.Position);
                if (distance < radius + effect.Radius)
                    return true;
            }

            return false;
        }
    }

    #endregion

    #region Resurrection Coordination

    public bool IsRaiseTargetReservedByOther(uint entityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaiseCoordination)
            return false;

        lock (_stateLock)
        {
            if (_remoteRaiseReservations.TryGetValue(entityId, out var reservation))
            {
                if (!reservation.IsExpired)
                    return true;

                _remoteRaiseReservations.Remove(entityId);
            }

            return false;
        }
    }

    public bool ReserveRaiseTarget(uint entityId, uint actionId, int castTimeMs, bool usingSwiftcast)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaiseCoordination)
            return true;

        bool shouldSkip;
        lock (_stateLock)
        {
            shouldSkip = false;
            if (_remoteRaiseReservations.TryGetValue(entityId, out var remoteReservation))
            {
                if (!remoteReservation.IsExpired)
                {
                    // A Swiftcast raise beats a hardcast; between equals the first reservation wins.
                    if (remoteReservation.UsingSwiftcast && !usingSwiftcast)
                    {
                        shouldSkip = true;
                    }
                    else if (remoteReservation.UsingSwiftcast == usingSwiftcast)
                    {
                        shouldSkip = true;
                    }
                }
            }
        }

        if (shouldSkip)
        {
            if (_config.LogCoordinationEvents)
                _log.Debug("[PartyCoord] Raise target {0} already reserved by remote, skipping", entityId);
            return false;
        }

        var now = DateTime.UtcNow;

        var reservation = new RaiseReservation
        {
            InstanceId = _instanceId,
            TargetEntityId = entityId,
            ActionId = actionId,
            ReservedAt = now,
            ExpectedCompletionTime = now.AddMilliseconds(castTimeMs),
            UsingSwiftcast = usingSwiftcast
        };

        lock (_stateLock)
            _localRaiseReservations[entityId] = reservation;

        var message = new RaiseIntentMessage(_instanceId, entityId, actionId, castTimeMs, usingSwiftcast);
        OnRaiseIntentReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Reserved raise target {0} (Swiftcast: {1}, cast time: {2}ms)",
                entityId, usingSwiftcast, castTimeMs);

        return true;
    }

    public void ClearRaiseReservation(uint entityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableRaiseCoordination)
            return;

        lock (_stateLock)
            _localRaiseReservations.Remove(entityId);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Cleared raise reservation for {0}", entityId);
    }

    public IReadOnlyDictionary<uint, RaiseReservation> GetRemoteRaiseReservations()
    {
        lock (_stateLock)
            return new Dictionary<uint, RaiseReservation>(_remoteRaiseReservations);
    }

    #endregion

    #region Cleanse Coordination

    public bool IsCleanseTargetReservedByOther(uint entityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCleanseCoordination)
            return false;

        lock (_stateLock)
        {
            if (_remoteCleanseReservations.TryGetValue(entityId, out var reservation))
            {
                if (!reservation.IsExpired)
                    return true;

                _remoteCleanseReservations.Remove(entityId);
            }

            return false;
        }
    }

    public bool ReserveCleanseTarget(uint entityId, uint statusId, uint actionId, int debuffPriority)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCleanseCoordination)
            return true;

        if (IsCleanseTargetReservedByOther(entityId))
            return false;

        var now = DateTime.UtcNow;

        var reservation = new CleanseReservation
        {
            InstanceId = _instanceId,
            TargetEntityId = entityId,
            StatusId = statusId,
            ReservedAt = now,
            ExpiresAt = now.AddMilliseconds(_config.CleanseReservationExpiryMs)
        };

        _localCleanseReservations[entityId] = reservation;

        var message = new CleanseIntentMessage(_instanceId, entityId, statusId, actionId, debuffPriority);
        OnCleanseIntentReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Reserved cleanse target {0} (status {1}, priority {2})",
                entityId, statusId, debuffPriority);

        return true;
    }

    public void ClearCleanseReservation(uint entityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableCleanseCoordination)
            return;

        _localCleanseReservations.Remove(entityId);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Cleared cleanse reservation for {0}", entityId);
    }

    public IReadOnlyDictionary<uint, CleanseReservation> GetRemoteCleanseReservations()
    {
        lock (_stateLock)
            return new Dictionary<uint, CleanseReservation>(_remoteCleanseReservations);
    }

    #endregion

    #region Interrupt Coordination

    public bool IsInterruptTargetReservedByOther(uint entityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableInterruptCoordination)
            return false;

        lock (_stateLock)
        {
            if (_remoteInterruptReservations.TryGetValue(entityId, out var reservation))
            {
                if (!reservation.IsExpired)
                    return true;

                _remoteInterruptReservations.Remove(entityId);
            }

            return false;
        }
    }

    public bool ReserveInterruptTarget(uint entityId, uint actionId, int castTimeMs)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableInterruptCoordination)
            return true;

        if (IsInterruptTargetReservedByOther(entityId))
            return false;

        var now = DateTime.UtcNow;

        var reservation = new InterruptReservation
        {
            InstanceId = _instanceId,
            TargetEntityId = entityId,
            ActionId = actionId,
            ReservedAt = now,
            ExpiresAt = now.AddMilliseconds(_config.InterruptReservationExpiryMs)
        };

        _localInterruptReservations[entityId] = reservation;

        var message = new InterruptIntentMessage(_instanceId, entityId, actionId, castTimeMs);
        OnInterruptIntentReady?.Invoke(message);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Reserved interrupt target {0} (action {1}, cast time: {2}ms)",
                entityId, actionId, castTimeMs);

        return true;
    }

    public void ClearInterruptReservation(uint entityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableInterruptCoordination)
            return;

        _localInterruptReservations.Remove(entityId);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Cleared interrupt reservation for {0}", entityId);
    }

    public IReadOnlyDictionary<uint, InterruptReservation> GetRemoteInterruptReservations()
    {
        lock (_stateLock)
            return new Dictionary<uint, InterruptReservation>(_remoteInterruptReservations);
    }

    #endregion

    #region Phantom Action Coordination

    public bool IsPhantomActionReservedByOther(uint entityId, uint actionId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnablePhantomActionCoordination)
            return false;

        var key = (entityId, actionId);
        lock (_stateLock)
        {
            if (_remotePhantomActionReservations.TryGetValue(key, out var reservation))
            {
                if (!reservation.IsExpired)
                    return true;

                _remotePhantomActionReservations.Remove(key);
            }

            return false;
        }
    }

    public bool ReservePhantomAction(uint entityId, uint actionId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnablePhantomActionCoordination)
            return true;

        if (IsPhantomActionReservedByOther(entityId, actionId))
            return false;

        var now = DateTime.UtcNow;
        var reservation = new PhantomActionReservation
        {
            InstanceId = _instanceId,
            TargetEntityId = entityId,
            ActionId = actionId,
            ReservedAt = now,
            ExpiresAt = now.AddMilliseconds(_config.PhantomActionReservationExpiryMs)
        };

        _localPhantomActionReservations[(entityId, actionId)] = reservation;

        OnPhantomActionIntentReady?.Invoke(new PhantomActionIntentMessage(_instanceId, entityId, actionId));

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Reserved phantom action {0} on target {1}", actionId, entityId);

        return true;
    }

    public IReadOnlyDictionary<(uint EntityId, uint ActionId), PhantomActionReservation> GetRemotePhantomActionReservations()
    {
        lock (_stateLock)
            return new Dictionary<(uint, uint), PhantomActionReservation>(_remotePhantomActionReservations);
    }

    #endregion

    #region Tank Swap Coordination

    public bool HasRemoteTank
    {
        get
        {
            lock (_stateLock)
                return _remoteInstances.Values.Any(i => i.IsEnabled && JobRegistry.IsTank(i.JobId));
        }
    }

    public TankSwapReservation? GetPendingTankSwapRequest(uint targetEntityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableTankSwapCoordination)
            return null;

        lock (_stateLock)
        {
            if (_remoteTankSwapReservations.TryGetValue(targetEntityId, out var reservation))
            {
                if (!reservation.IsExpired && !reservation.IsConfirmation)
                    return reservation;

                if (reservation.IsExpired)
                    _remoteTankSwapReservations.Remove(targetEntityId);
            }

            return null;
        }
    }

    public bool IsTankSwapInProgress(uint targetEntityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableTankSwapCoordination)
            return false;

        if (_localTankSwapReservations.TryGetValue(targetEntityId, out var localRes))
        {
            if (!localRes.IsExpired)
                return true;
        }

        lock (_stateLock)
        {
            if (_remoteTankSwapReservations.TryGetValue(targetEntityId, out var remoteRes))
            {
                if (!remoteRes.IsExpired)
                    return true;
            }
        }

        return false;
    }

    public bool RequestTankSwap(uint targetEntityId, bool wantToTakeAggro, int priority = 0)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableTankSwapCoordination)
            return false;

        if (!HasRemoteTank)
            return false;

        var pendingRemote = GetPendingTankSwapRequest(targetEntityId);
        if (pendingRemote != null)
        {
            // The co-tank already asked for the opposite: confirm theirs instead.
            if (pendingRemote.IntendToTakeAggro != wantToTakeAggro)
            {
                return ConfirmTankSwap(targetEntityId);
            }

            // Both want the same thing: the higher priority wins.
            if (pendingRemote.SwapPriority >= priority)
            {
                if (_config.LogCooldownCoordination)
                    _log.Debug("[PartyCoord] Tank swap request denied - remote has equal or higher priority");
                return false;
            }
        }

        var now = DateTime.UtcNow;

        var reservation = new TankSwapReservation
        {
            InstanceId = _instanceId,
            TargetEntityId = targetEntityId,
            IntendToTakeAggro = wantToTakeAggro,
            IsConfirmation = false,
            SwapPriority = priority,
            ReservedAt = now,
            ExpiresAt = now.AddMilliseconds(_config.TankSwapReservationExpiryMs)
        };

        lock (_stateLock)
            _localTankSwapReservations[targetEntityId] = reservation;

        var message = new TankSwapIntentMessage(_instanceId, targetEntityId, wantToTakeAggro, false, priority);
        OnTankSwapIntentReady?.Invoke(message);

        if (_config.LogCooldownCoordination)
            _log.Debug("[PartyCoord] Requested tank swap on {0} (take aggro: {1}, priority: {2})",
                targetEntityId, wantToTakeAggro, priority);

        return true;
    }

    public bool ConfirmTankSwap(uint targetEntityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableTankSwapCoordination)
            return false;

        var pendingRemote = GetPendingTankSwapRequest(targetEntityId);
        if (pendingRemote == null)
        {
            if (_config.LogCooldownCoordination)
                _log.Debug("[PartyCoord] No pending tank swap to confirm for {0}", targetEntityId);
            return false;
        }

        var ourIntent = !pendingRemote.IntendToTakeAggro;

        var message = new TankSwapIntentMessage(_instanceId, targetEntityId, ourIntent, true, pendingRemote.SwapPriority);
        OnTankSwapIntentReady?.Invoke(message);

        if (_config.LogCooldownCoordination)
            _log.Debug("[PartyCoord] Confirmed tank swap on {0} (take aggro: {1})",
                targetEntityId, ourIntent);

        return true;
    }

    public void ClearTankSwapReservation(uint targetEntityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableTankSwapCoordination)
            return;

        lock (_stateLock)
        {
            _localTankSwapReservations.Remove(targetEntityId);
            _remoteTankSwapReservations.Remove(targetEntityId);
            _remoteTankSwapConfirmations.Remove(targetEntityId);
        }

        if (_config.LogCooldownCoordination)
            _log.Debug("[PartyCoord] Cleared tank swap reservation for {0}", targetEntityId);
    }

    /// <summary>
    /// Without a confirmation the off-tank holds until the request times out, so both tanks never Provoke at once.
    /// </summary>
    public bool HasSwapConfirmation(uint targetEntityId)
    {
        if (!_config.EnablePartyCoordination || !_config.EnableTankSwapCoordination)
            return false;

        lock (_stateLock)
        {
            if (_remoteTankSwapConfirmations.TryGetValue(targetEntityId, out var conf))
            {
                if (!conf.IsExpired)
                    return true;
                _remoteTankSwapConfirmations.Remove(targetEntityId);
            }
        }

        return false;
    }

    /// <inheritdoc />
    public void RecordSwapCompleted(uint targetEntityId, bool tookAggro)
    {
        lock (_stateLock)
        {
            if (!tookAggro)
                _recentSwapGiverUntil[targetEntityId] = _clock().AddSeconds(RecentSwapGiverSeconds);
            _remoteTankSwapConfirmations.Remove(targetEntityId);
        }

        // Consume the manual arm, or the still-armed window would bounce the boss straight back.
        _manualSwapArmedUntil = DateTime.MinValue;
    }

    public bool WasRecentSwapGiver(uint targetEntityId)
    {
        lock (_stateLock)
        {
            if (_recentSwapGiverUntil.TryGetValue(targetEntityId, out var until))
            {
                if (_clock() < until)
                    return true;
                _recentSwapGiverUntil.Remove(targetEntityId);
            }
        }

        return false;
    }

    /// <inheritdoc />
    public TankSwapRole LocalTankSwapRole { get; set; } = TankSwapRole.Undesignated;

    /// <inheritdoc />
    public void ArmManualSwap() => _manualSwapArmedUntil = _clock().AddSeconds(ManualSwapArmSeconds);

    /// <inheritdoc />
    public bool IsManualSwapArmed() => _clock() < _manualSwapArmedUntil;

    public IReadOnlyDictionary<uint, TankSwapReservation> GetRemoteTankSwapReservations()
    {
        lock (_stateLock)
            return new Dictionary<uint, TankSwapReservation>(_remoteTankSwapReservations);
    }

    #endregion

    public void Update(uint playerEntityId, uint jobId, bool isEnabled)
    {
        if (!_config.EnablePartyCoordination)
            return;

        _localJobId = jobId;
        var now = DateTime.UtcNow;

        var heartbeatElapsed = (now - _lastHeartbeatSent).TotalMilliseconds;
        if (heartbeatElapsed >= _config.HeartbeatIntervalMs)
        {
            var heartbeat = new HeartbeatMessage(_instanceId, jobId, playerEntityId, isEnabled);
            OnHeartbeatReady?.Invoke(heartbeat);
            _lastHeartbeatSent = now;
        }

        CleanupExpiredInstances(now);

        CleanupExpiredReservations(now);

        CleanupExpiredGroundEffects();

        CleanupExpiredRaiseReservations();

        CleanupExpiredCleanseReservations();

        CleanupExpiredInterruptReservations();

        CleanupExpiredPhantomActionReservations();

        CleanupExpiredTankSwapReservations();
    }

    public void Clear()
    {
        lock (_stateLock)
        {
            _remoteInstances.Clear();
            _cachedHasRemoteHealers = false;
            _cachedHasRemoteDps = false;
            _remoteReservations.Clear();
            _remoteCooldowns.Clear();
            _remoteAoEReservation = null;
            _remoteRaidBuffStates.Clear();
            _burstWindowStart = null;
            _burstWindowDuration = 0;
            _burstWindowTriggerAction = 0;
            _remoteHealerGauges.Clear();
            _remoteHealerRoles.Clear();
            _remoteGroundEffects.Clear();
            _remoteRaiseReservations.Clear();
            _remoteCleanseReservations.Clear();
            _remoteInterruptReservations.Clear();
            _remotePhantomActionReservations.Clear();
            _remoteTankSwapReservations.Clear();
        }

        // HandleRemoteRaiseIntent reads _localRaiseReservations on the IPC thread under the lock.
        _localReservations.Clear();
        lock (_stateLock)
        {
            _localRaiseReservations.Clear();
            _localCleanseReservations.Clear();
            _localInterruptReservations.Clear();
            _localPhantomActionReservations.Clear();
        }
        lock (_stateLock)
            _localTankSwapReservations.Clear();

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Cleared all coordination state");
    }

    #endregion

    #region Message Handlers (called by IPC layer)

    public void HandleRemoteHeartbeat(HeartbeatMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        bool isNew;
        lock (_stateLock)
        {
            if (_remoteInstances.TryGetValue(message.InstanceId, out var existing))
            {
                existing.JobId = message.JobId;
                existing.PlayerEntityId = message.PlayerEntityId;
                existing.IsEnabled = message.IsEnabled;
                existing.LastHeartbeat = DateTime.UtcNow;
                isNew = false;
            }
            else
            {
                _remoteInstances[message.InstanceId] = new RemoteDaedalusInstance
                {
                    InstanceId = message.InstanceId,
                    JobId = message.JobId,
                    PlayerEntityId = message.PlayerEntityId,
                    IsEnabled = message.IsEnabled,
                    LastHeartbeat = DateTime.UtcNow
                };
                isNew = true;
            }

            RefreshRemoteInstanceCacheLocked();
        }

        if (isNew && _config.LogCoordinationEvents)
            _log.Info("[PartyCoord] Discovered remote Daedalus instance: {0} (Job {1})", message.InstanceId, message.JobId);
    }

    public void HandleRemoteHealIntent(HealIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        var now = _clock();
        var reservation = new HealReservation
        {
            InstanceId = message.InstanceId,
            TargetEntityId = message.TargetEntityId,
            EstimatedHealAmount = message.EstimatedHealAmount,
            ActionId = message.ActionId,
            ReservedAt = now,
            ExpectedLandingTime = now.AddMilliseconds(message.CastTimeMs)
        };

        lock (_stateLock)
            _remoteReservations[message.TargetEntityId] = reservation;

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote reservation: target {0}, {1} HP from instance {2}",
                message.TargetEntityId, message.EstimatedHealAmount, message.InstanceId);
    }

    public void HandleRemoteHealLanded(HealLandedMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        lock (_stateLock)
            _remoteReservations.Remove(message.TargetEntityId);

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote heal landed: target {0}, {1} HP from instance {2}",
                message.TargetEntityId, message.ActualHealAmount, message.InstanceId);
    }

    public void HandleRemoteCooldownUsed(CooldownUsedMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        var isPartyMitigation = CoordinatedCooldowns.IsCoordinatedCooldown(message.ActionId);
        var isPersonalDefensive = CoordinatedCooldowns.IsPersonalDefensive(message.ActionId);
        var isInvulnerability = CoordinatedCooldowns.IsInvulnerability(message.ActionId);

        if (!isPartyMitigation && !isPersonalDefensive && !isInvulnerability)
        {
            if (_config.LogCoordinationEvents)
                _log.Debug("[PartyCoord] Ignoring non-coordinated cooldown: action {0}", message.ActionId);
            return;
        }

        var info = new RemoteCooldownInfo
        {
            InstanceId = message.InstanceId,
            ActionId = message.ActionId,
            UsedAt = DateTime.UtcNow,
            RecastTimeMs = message.RecastTimeMs > 0 ? message.RecastTimeMs : CoordinatedCooldowns.GetDefaultRecastTime(message.ActionId)
        };

        lock (_stateLock)
        {
            if (!_remoteCooldowns.TryGetValue(message.ActionId, out var list))
            {
                list = new List<RemoteCooldownInfo>();
                _remoteCooldowns[message.ActionId] = list;
            }

            list.RemoveAll(c => c.InstanceId == message.InstanceId);
            list.Add(info);
        }

        var cdType = isInvulnerability ? "invulnerability" : (isPersonalDefensive ? "personal defensive" : "party mitigation");
        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Tracked remote {0}: action {1}, recast {2}ms from instance {3}",
                cdType, message.ActionId, info.RecastTimeMs, message.InstanceId);
    }

    public void HandleRemoteAoEHealIntent(AoEHealIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableAoEHealCoordination)
            return;

        var reservation = new AoEHealReservation
        {
            InstanceId = message.InstanceId,
            ActionId = message.ActionId,
            HealPotency = message.HealPotency,
            ReservedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMilliseconds(_config.AoEHealReservationExpiryMs)
        };

        lock (_stateLock)
            _remoteAoEReservation = reservation;

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote AoE heal reservation: action {0}, potency {1} from instance {2}",
                message.ActionId, message.HealPotency, message.InstanceId);
    }

    public void HandleRemoteRaidBuffIntent(RaidBuffIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableRaidBuffCoordination)
            return;

        if (!CoordinatedRaidBuffs.IsCoordinatedRaidBuff(message.ActionId))
            return;

        var state = new RemoteRaidBuffState
        {
            InstanceId = message.InstanceId,
            ActionId = message.ActionId,
            IntentAnnouncedAt = DateTime.UtcNow,
            PlannedDelaySeconds = message.SecondsUntilActivation,
            ActivatedAt = null,
            BuffDuration = message.BuffDuration,
            RecastTimeMs = CoordinatedRaidBuffs.GetDefaultRecastTime(message.ActionId)
        };

        lock (_stateLock)
        {
            if (!_remoteRaidBuffStates.TryGetValue(message.ActionId, out var list))
            {
                list = new List<RemoteRaidBuffState>();
                _remoteRaidBuffStates[message.ActionId] = list;
            }

            list.RemoveAll(s => s.InstanceId == message.InstanceId);
            list.Add(state);
        }

        if (_config.LogRaidBuffCoordination)
            _log.Debug("[PartyCoord] Remote raid buff intent: action {0}, delay {1:F1}s from instance {2}",
                message.ActionId, message.SecondsUntilActivation, message.InstanceId);
    }

    public void HandleRemoteBurstWindowStart(BurstWindowStartMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableRaidBuffCoordination)
            return;

        if (!CoordinatedRaidBuffs.IsCoordinatedRaidBuff(message.TriggerActionId))
            return;

        lock (_stateLock)
        {
            if (_remoteRaidBuffStates.TryGetValue(message.TriggerActionId, out var list))
            {
                var existingState = list.Find(s => s.InstanceId == message.InstanceId);
                if (existingState != null)
                {
                    existingState.ActivatedAt = DateTime.UtcNow;
                }
                else
                {
                    var state = new RemoteRaidBuffState
                    {
                        InstanceId = message.InstanceId,
                        ActionId = message.TriggerActionId,
                        IntentAnnouncedAt = DateTime.UtcNow,
                        PlannedDelaySeconds = 0,
                        ActivatedAt = DateTime.UtcNow,
                        BuffDuration = message.WindowDuration,
                        RecastTimeMs = CoordinatedRaidBuffs.GetDefaultRecastTime(message.TriggerActionId)
                    };
                    list.Add(state);
                }
            }
            else
            {
                var state = new RemoteRaidBuffState
                {
                    InstanceId = message.InstanceId,
                    ActionId = message.TriggerActionId,
                    IntentAnnouncedAt = DateTime.UtcNow,
                    PlannedDelaySeconds = 0,
                    ActivatedAt = DateTime.UtcNow,
                    BuffDuration = message.WindowDuration,
                    RecastTimeMs = CoordinatedRaidBuffs.GetDefaultRecastTime(message.TriggerActionId)
                };
                _remoteRaidBuffStates[message.TriggerActionId] = new List<RemoteRaidBuffState> { state };
            }

            if (!_burstWindowStart.HasValue || message.WindowDuration > _burstWindowDuration)
            {
                _burstWindowStart = DateTime.UtcNow;
                _burstWindowDuration = message.WindowDuration;
                _burstWindowTriggerAction = message.TriggerActionId;
            }
        }

        if (_config.LogRaidBuffCoordination)
            _log.Debug("[PartyCoord] Remote burst window started: action {0}, duration {1:F1}s, major={2} from instance {3}",
                message.TriggerActionId, message.WindowDuration, message.IsMajorBurst, message.InstanceId);
    }

    public void HandleRemoteGaugeState(GaugeStateMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableHealerGaugeSharing)
            return;

        lock (_stateLock)
        {
            if (_remoteHealerGauges.TryGetValue(message.InstanceId, out var existing))
            {
                existing.PrimaryResource = message.PrimaryResource;
                existing.SecondaryResource = message.SecondaryResource;
                existing.TertiaryResource = message.TertiaryResource;
                existing.LastUpdate = DateTime.UtcNow;
            }
            else
            {
                _remoteHealerGauges[message.InstanceId] = new RemoteHealerGaugeState
                {
                    InstanceId = message.InstanceId,
                    JobId = message.JobId,
                    PrimaryResource = message.PrimaryResource,
                    SecondaryResource = message.SecondaryResource,
                    TertiaryResource = message.TertiaryResource,
                    LastUpdate = DateTime.UtcNow
                };
            }
        }

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote gauge state: {0}/{1}/{2} from instance {3}",
                message.PrimaryResource, message.SecondaryResource, message.TertiaryResource, message.InstanceId);
    }

    public void HandleRemoteRoleDeclaration(RoleDeclarationMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableHealerRoleCoordination)
            return;

        lock (_stateLock)
        {
            if (_remoteHealerRoles.TryGetValue(message.InstanceId, out var existing))
            {
                existing.Role = message.Role;
                existing.JobPriority = message.JobPriority;
                existing.LastUpdate = DateTime.UtcNow;
            }
            else
            {
                _remoteHealerRoles[message.InstanceId] = new RemoteHealerRole
                {
                    InstanceId = message.InstanceId,
                    JobId = message.JobId,
                    Role = message.Role,
                    JobPriority = message.JobPriority,
                    LastUpdate = DateTime.UtcNow
                };
            }
        }

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote role declaration: {0} (priority {1}) from instance {2}",
                message.Role, message.JobPriority, message.InstanceId);
    }

    public void HandleRemoteGroundEffectPlaced(GroundEffectPlacedMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableGroundEffectCoordination)
            return;

        var effect = new RemoteGroundEffect
        {
            InstanceId = message.InstanceId,
            ActionId = message.ActionId,
            Position = new Vector3(message.PositionX, message.PositionY, message.PositionZ),
            Radius = message.Radius,
            PlacedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddSeconds(message.Duration)
        };

        lock (_stateLock)
        {
            _remoteGroundEffects.RemoveAll(e =>
                e.InstanceId == message.InstanceId && e.ActionId == message.ActionId);

            _remoteGroundEffects.Add(effect);
        }

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote ground effect: {0} at ({1:F1},{2:F1},{3:F1}) from instance {4}",
                message.ActionId, message.PositionX, message.PositionY, message.PositionZ, message.InstanceId);
    }

    public void HandleRemoteRaiseIntent(RaiseIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableRaiseCoordination)
            return;

        var reservation = new RaiseReservation
        {
            InstanceId = message.InstanceId,
            TargetEntityId = message.TargetEntityId,
            ActionId = message.ActionId,
            ReservedAt = DateTime.UtcNow,
            ExpectedCompletionTime = DateTime.UtcNow.AddMilliseconds(message.CastTimeMs),
            UsingSwiftcast = message.UsingSwiftcast
        };

        lock (_stateLock)
        {
            if (_localRaiseReservations.TryGetValue(message.TargetEntityId, out var localReservation))
            {
                // Our Swiftcast raise beats their hardcast.
                if (localReservation.UsingSwiftcast && !message.UsingSwiftcast)
                {
                    if (_config.LogCoordinationEvents)
                        _log.Debug("[PartyCoord] Ignoring remote raise intent for {0} - we have Swiftcast priority",
                            message.TargetEntityId);
                    return;
                }
            }

            _remoteRaiseReservations[message.TargetEntityId] = reservation;
        }

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote raise reservation: target {0}, Swiftcast: {1}, cast time: {2}ms from instance {3}",
                message.TargetEntityId, message.UsingSwiftcast, message.CastTimeMs, message.InstanceId);
    }

    public void HandleRemoteCleanseIntent(CleanseIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableCleanseCoordination)
            return;

        var reservation = new CleanseReservation
        {
            InstanceId = message.InstanceId,
            TargetEntityId = message.TargetEntityId,
            StatusId = message.StatusId,
            ReservedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMilliseconds(_config.CleanseReservationExpiryMs)
        };

        lock (_stateLock)
            _remoteCleanseReservations[message.TargetEntityId] = reservation;

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote cleanse reservation: target {0}, status {1}, priority {2} from instance {3}",
                message.TargetEntityId, message.StatusId, message.DebuffPriority, message.InstanceId);
    }

    public void HandleRemoteInterruptIntent(InterruptIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableInterruptCoordination)
            return;

        var reservation = new InterruptReservation
        {
            InstanceId = message.InstanceId,
            TargetEntityId = message.TargetEntityId,
            ActionId = message.ActionId,
            ReservedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMilliseconds(_config.InterruptReservationExpiryMs)
        };

        lock (_stateLock)
            _remoteInterruptReservations[message.TargetEntityId] = reservation;

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote interrupt reservation: target {0}, action {1}, cast time: {2}ms from instance {3}",
                message.TargetEntityId, message.ActionId, message.CastTimeMs, message.InstanceId);
    }

    public void HandleRemotePhantomActionIntent(PhantomActionIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnablePhantomActionCoordination)
            return;

        var now = DateTime.UtcNow;
        var reservation = new PhantomActionReservation
        {
            InstanceId = message.InstanceId,
            TargetEntityId = message.TargetEntityId,
            ActionId = message.ActionId,
            ReservedAt = now,
            ExpiresAt = now.AddMilliseconds(_config.PhantomActionReservationExpiryMs)
        };

        lock (_stateLock)
            _remotePhantomActionReservations[(message.TargetEntityId, message.ActionId)] = reservation;

        if (_config.LogCoordinationEvents)
            _log.Debug("[PartyCoord] Remote phantom action reservation: action {0} on target {1} from instance {2}",
                message.ActionId, message.TargetEntityId, message.InstanceId);
    }

    public void HandleRemoteTankSwapIntent(TankSwapIntentMessage message)
    {
        if (message.InstanceId == _instanceId)
            return;

        if (!_config.EnableTankSwapCoordination)
            return;

        var reservation = new TankSwapReservation
        {
            InstanceId = message.InstanceId,
            TargetEntityId = message.TargetEntityId,
            IntendToTakeAggro = message.IntendToTakeAggro,
            IsConfirmation = message.IsConfirmation,
            SwapPriority = message.SwapPriority,
            ReservedAt = DateTime.UtcNow,
            ExpiresAt = DateTime.UtcNow.AddMilliseconds(_config.TankSwapReservationExpiryMs)
        };

        lock (_stateLock)
        {
            // Confirmations answer our own request, so they never overwrite an incoming request.
            if (message.IsConfirmation)
                _remoteTankSwapConfirmations[message.TargetEntityId] = reservation;
            else
                _remoteTankSwapReservations[message.TargetEntityId] = reservation;
        }

        if (_config.LogCooldownCoordination)
            _log.Debug("[PartyCoord] Remote tank swap intent: target {0}, take aggro: {1}, confirmation: {2}, priority: {3} from instance {4}",
                message.TargetEntityId, message.IntendToTakeAggro, message.IsConfirmation, message.SwapPriority, message.InstanceId);
    }

    #endregion

    #region Cleanup

    private void CleanupExpiredInstances(DateTime now)
    {
        var expiredInstances = new List<Guid>();
        List<Guid> timedOutForLogging;

        lock (_stateLock)
        {
            foreach (var kvp in _remoteInstances)
            {
                var elapsed = (now - kvp.Value.LastHeartbeat).TotalMilliseconds;
                if (elapsed > _config.InstanceTimeoutMs)
                    expiredInstances.Add(kvp.Key);
            }

            foreach (var id in expiredInstances)
            {
                _remoteInstances.Remove(id);

                var reservationsToRemove = _remoteReservations
                    .Where(r => r.Value.InstanceId == id)
                    .Select(r => r.Key)
                    .ToList();

                foreach (var targetId in reservationsToRemove)
                    _remoteReservations.Remove(targetId);

                foreach (var kvp in _remoteCooldowns)
                    kvp.Value.RemoveAll(c => c.InstanceId == id);

                foreach (var kvp in _remoteRaidBuffStates)
                    kvp.Value.RemoveAll(s => s.InstanceId == id);

                _remoteHealerGauges.Remove(id);

                _remoteHealerRoles.Remove(id);

                _remoteGroundEffects.RemoveAll(e => e.InstanceId == id);

                var raiseReservationsToRemove = _remoteRaiseReservations
                    .Where(r => r.Value.InstanceId == id)
                    .Select(r => r.Key)
                    .ToList();

                foreach (var targetId in raiseReservationsToRemove)
                    _remoteRaiseReservations.Remove(targetId);

                var cleanseReservationsToRemove = _remoteCleanseReservations
                    .Where(r => r.Value.InstanceId == id)
                    .Select(r => r.Key)
                    .ToList();

                foreach (var targetId in cleanseReservationsToRemove)
                    _remoteCleanseReservations.Remove(targetId);

                var interruptReservationsToRemove = _remoteInterruptReservations
                    .Where(r => r.Value.InstanceId == id)
                    .Select(r => r.Key)
                    .ToList();

                foreach (var targetId in interruptReservationsToRemove)
                    _remoteInterruptReservations.Remove(targetId);

                var tankSwapReservationsToRemove = _remoteTankSwapReservations
                    .Where(r => r.Value.InstanceId == id)
                    .Select(r => r.Key)
                    .ToList();

                foreach (var targetId in tankSwapReservationsToRemove)
                    _remoteTankSwapReservations.Remove(targetId);
            }

            if (expiredInstances.Count > 0)
                RefreshRemoteInstanceCacheLocked();

            CleanupExpiredCooldownsLocked();

            CleanupExpiredRaidBuffStatesLocked();

            if (_burstWindowStart.HasValue)
            {
                var elapsed = (DateTime.UtcNow - _burstWindowStart.Value).TotalSeconds;
                if (elapsed > _burstWindowDuration)
                {
                    _burstWindowStart = null;
                    _burstWindowDuration = 0;
                    _burstWindowTriggerAction = 0;
                }
            }

            timedOutForLogging = new List<Guid>(expiredInstances);
        }

        if (_config.LogCoordinationEvents)
        {
            foreach (var id in timedOutForLogging)
                _log.Info("[PartyCoord] Remote instance timed out: {0}", id);
        }
    }

    // Caller must hold _stateLock.
    private void CleanupExpiredCooldownsLocked()
    {
        foreach (var kvp in _remoteCooldowns)
            kvp.Value.RemoveAll(c => !c.IsOnCooldown);

        var emptyKeys = _remoteCooldowns
            .Where(kvp => kvp.Value.Count == 0)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in emptyKeys)
            _remoteCooldowns.Remove(key);
    }

    // Caller must hold _stateLock.
    private void CleanupExpiredRaidBuffStatesLocked()
    {
        foreach (var kvp in _remoteRaidBuffStates)
        {
            kvp.Value.RemoveAll(s =>
            {
                if (s.IsIntentOnly && s.IsIntentExpired)
                    return true;

                // Activated states stay while the cooldown runs, for alignment checks.
                return !s.IsIntentOnly && !s.IsBuffActive && s.CooldownRemainingSeconds <= 0;
            });
        }

        var emptyKeys = _remoteRaidBuffStates
            .Where(kvp => kvp.Value.Count == 0)
            .Select(kvp => kvp.Key)
            .ToList();

        foreach (var key in emptyKeys)
            _remoteRaidBuffStates.Remove(key);
    }

    /// <summary>
    /// Caller must hold _stateLock.
    /// </summary>
    private void RefreshRemoteInstanceCacheLocked()
    {
        var hasHealers = false;
        var hasDps = false;
        foreach (var instance in _remoteInstances.Values)
        {
            if (!instance.IsEnabled) continue;
            if (!hasHealers && JobRegistry.IsHealer(instance.JobId)) hasHealers = true;
            if (!hasDps && JobRegistry.IsDps(instance.JobId)) hasDps = true;
            if (hasHealers && hasDps) break;
        }
        _cachedHasRemoteHealers = hasHealers;
        _cachedHasRemoteDps = hasDps;
    }

    private void CleanupExpiredReservations(DateTime now)
    {
        // Local reservations are framework-thread only.
        var expiredLocal = _localReservations
            .Where(r => (now - r.Value.ReservedAt).TotalMilliseconds > _config.HealReservationExpiryMs)
            .Select(r => r.Key)
            .ToList();

        foreach (var key in expiredLocal)
            _localReservations.Remove(key);

        lock (_stateLock)
        {
            var expiredRemote = _remoteReservations
                .Where(r => (now - r.Value.ReservedAt).TotalMilliseconds > _config.HealReservationExpiryMs)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredRemote)
                _remoteReservations.Remove(key);
        }
    }

    private void CleanupExpiredPhantomActionReservations()
    {
        var expiredLocal = _localPhantomActionReservations
            .Where(r => r.Value.IsExpired)
            .Select(r => r.Key)
            .ToList();

        foreach (var key in expiredLocal)
            _localPhantomActionReservations.Remove(key);

        lock (_stateLock)
        {
            var expiredRemote = _remotePhantomActionReservations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredRemote)
                _remotePhantomActionReservations.Remove(key);
        }
    }

    private void CleanupExpiredGroundEffects()
    {
        lock (_stateLock)
            _remoteGroundEffects.RemoveAll(e => e.IsExpired);
    }

    private void CleanupExpiredRaiseReservations()
    {
        // HandleRemoteRaiseIntent reads _localRaiseReservations on the IPC thread.
        lock (_stateLock)
        {
            var expiredLocal = _localRaiseReservations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredLocal)
                _localRaiseReservations.Remove(key);
        }

        lock (_stateLock)
        {
            var expiredRemote = _remoteRaiseReservations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredRemote)
                _remoteRaiseReservations.Remove(key);
        }
    }

    private void CleanupExpiredCleanseReservations()
    {
        var expiredLocal = _localCleanseReservations
            .Where(r => r.Value.IsExpired)
            .Select(r => r.Key)
            .ToList();

        foreach (var key in expiredLocal)
            _localCleanseReservations.Remove(key);

        lock (_stateLock)
        {
            var expiredRemote = _remoteCleanseReservations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredRemote)
                _remoteCleanseReservations.Remove(key);
        }
    }

    private void CleanupExpiredInterruptReservations()
    {
        var expiredLocal = _localInterruptReservations
            .Where(r => r.Value.IsExpired)
            .Select(r => r.Key)
            .ToList();

        foreach (var key in expiredLocal)
            _localInterruptReservations.Remove(key);

        lock (_stateLock)
        {
            var expiredRemote = _remoteInterruptReservations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredRemote)
                _remoteInterruptReservations.Remove(key);
        }
    }

    private void CleanupExpiredTankSwapReservations()
    {
        var expiredLocal = _localTankSwapReservations
            .Where(r => r.Value.IsExpired)
            .Select(r => r.Key)
            .ToList();

        foreach (var key in expiredLocal)
            _localTankSwapReservations.Remove(key);

        lock (_stateLock)
        {
            var expiredRemote = _remoteTankSwapReservations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredRemote)
                _remoteTankSwapReservations.Remove(key);

            var expiredConf = _remoteTankSwapConfirmations
                .Where(r => r.Value.IsExpired)
                .Select(r => r.Key)
                .ToList();

            foreach (var key in expiredConf)
                _remoteTankSwapConfirmations.Remove(key);
        }
    }

    #endregion
}

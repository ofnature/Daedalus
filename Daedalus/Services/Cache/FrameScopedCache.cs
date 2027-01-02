using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Cache;

public sealed class FrameScopedCache : IFrameScopedCache
{
    private readonly Dictionary<string, object> _cache = new(32);
    private DateTime _currentTime;
    private ulong _frameNumber;
    private string? _playerStatsCacheKey;
    private int _playerStatsCachedLevel = -1;

    private readonly List<IBattleChara> _partyMembersCache = new(8);

    /// <inheritdoc />
    public DateTime CurrentTime => _currentTime;

    /// <inheritdoc />
    public ulong FrameNumber => _frameNumber;

    public FrameScopedCache()
    {
        _currentTime = DateTime.UtcNow;
        _frameNumber = 0;
    }

    /// <inheritdoc />
    public void InvalidateAll()
    {
        _cache.Clear();
        _partyMembersCache.Clear();
        _currentTime = DateTime.UtcNow;
        _frameNumber++;
    }

    /// <inheritdoc />
    public T GetOrCompute<T>(string key, Func<T> compute)
    {
        if (_cache.TryGetValue(key, out var cached) && cached is T typedValue)
        {
            return typedValue;
        }

        var computed = compute();
        if (computed is not null)
        {
            _cache[key] = computed;
        }
        return computed;
    }

    /// <inheritdoc />
    public bool TryGetCached<T>(string key, out T? value)
    {
        if (_cache.TryGetValue(key, out var cached) && cached is T typedValue)
        {
            value = typedValue;
            return true;
        }

        value = default;
        return false;
    }

    /// <inheritdoc />
    public void SetCached<T>(string key, T value)
    {
        if (value is not null)
        {
            _cache[key] = value;
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<IBattleChara> GetPartyMembers(
        IPlayerCharacter player,
        Func<IPlayerCharacter, IEnumerable<IBattleChara>> computeMembers)
    {
        const string cacheKey = "PartyMembers";

        if (_cache.ContainsKey(cacheKey))
        {
            return _partyMembersCache;
        }

        _partyMembersCache.Clear();
        foreach (var member in computeMembers(player))
        {
            _partyMembersCache.Add(member);
        }

        _cache[cacheKey] = true;
        return _partyMembersCache;
    }

    /// <inheritdoc />
    public (int Mind, int Determination, int WeaponDamage) GetPlayerStats(
        int level,
        Func<int, (int, int, int)> computeStats)
    {
        if (_playerStatsCachedLevel != level)
        {
            _playerStatsCacheKey = $"PlayerStats_{level}";
            _playerStatsCachedLevel = level;
        }
        var cacheKey = _playerStatsCacheKey!;

        if (_cache.TryGetValue(cacheKey, out var cached) && cached is ValueTuple<int, int, int> stats)
        {
            return stats;
        }

        var computed = computeStats(level);
        _cache[cacheKey] = computed;
        return computed;
    }
}

public static class CacheKeys
{
    public const string PartyMembers = "PartyMembers";

    public const string PartyDamageRate = "PartyDamageRate";

    public const string PartyHealthMetrics = "PartyHealthMetrics";

    public const string PartyDamageTrend = "PartyDamageTrend";

    public const string DamageSpikeImminent = "DamageSpikeImminent";

    public static string PlayerStats(int level) => $"PlayerStats_{level}";

    public static string DamageRate(uint entityId) => $"DamageRate_{entityId}";

    public static string DamageRate(uint entityId, float windowSeconds)
        => $"DamageRate_{entityId}_{windowSeconds:F1}";

    public static string Status(uint entityId, uint statusId) => $"Status_{entityId}_{statusId}";

    public static string PredictedHp(uint entityId) => $"PredictedHp_{entityId}";

    public static string HpPercent(uint entityId) => $"HpPercent_{entityId}";

    public static string DamageAcceleration(uint entityId) => $"DamageAccel_{entityId}";

    public const string PlayerStatsPrefix = "PlayerStats_";

    public const string DamageRatePrefix = "DamageRate_";

    public const string StatusPrefix = "Status_";
}

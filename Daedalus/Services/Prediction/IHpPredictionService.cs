using System;
using System.Collections.Generic;
using Daedalus.Services.Party;

namespace Daedalus.Services.Prediction;

public record SurvivabilityInfo
{
    public uint EntityId { get; init; }

    public uint CurrentHp { get; init; }

    public uint MaxHp { get; init; }

    public int PendingHeals { get; init; }

    public int ShieldValue { get; init; }

    /// <summary>0 to 1.</summary>
    public float MitigationPercent { get; init; }

    /// <summary>Damage taken per second.</summary>
    public float DamageRate { get; init; }

    /// <summary>Over the forecast window.</summary>
    public int PredictedDamage { get; init; }

    public uint EffectiveHp => (uint)(CurrentHp + ShieldValue);

    public int PredictedHpAfterDamage => (int)(CurrentHp + PendingHeals + ShieldValue - PredictedDamage);

    public float PredictedHpPercent => MaxHp > 0 ? (float)Math.Max(0, PredictedHpAfterDamage) / MaxHp : 0f;

    /// <summary>Seconds; float.MaxValue when not in danger.</summary>
    public float TimeUntilDeath { get; init; } = float.MaxValue;

    public bool IsInvulnerable { get; init; }

    /// <summary>0 is dead, 1 is full HP; lower needs healing sooner.</summary>
    public float SurvivabilityScore
    {
        get
        {
            if (IsInvulnerable) return 1.0f;
            if (MaxHp == 0) return 0f;

            var baseScore = PredictedHpPercent;

            baseScore += MitigationPercent * 0.1f;

            if (TimeUntilDeath < 3f)
                baseScore *= 0.5f;
            else if (TimeUntilDeath < 5f)
                baseScore *= 0.7f;
            else if (TimeUntilDeath < 10f)
                baseScore *= 0.85f;

            return Math.Clamp(baseScore, 0f, 1f);
        }
    }
}

public interface IHpPredictionService
{
    /// <summary>Shadow HP plus pending heals.</summary>
    uint GetPredictedHp(uint entityId, uint currentHp, uint maxHp);

    float GetPredictedHpPercent(uint entityId, uint currentHp, uint maxHp);

    /// <summary>Current HP plus shields.</summary>
    uint GetEffectiveHp(uint entityId, uint currentHp);

    /// <summary>Pending heals and shields, minus mitigated damage over the next forecastSeconds.</summary>
    int GetPredictedHpAfterDamage(uint entityId, uint currentHp, uint maxHp, float forecastSeconds = 3f);

    SurvivabilityInfo GetSurvivabilityInfo(uint entityId, uint currentHp, uint maxHp, float forecastSeconds = 3f);

    void RegisterPendingHeal(uint targetId, int amount);

    void RegisterPendingAoEHeal(IEnumerable<uint> targetIds, int amountPerTarget);

    void ClearPendingHeals();

    void ClearPendingHeals(uint targetId);

    bool HasPendingHeals { get; }

    int GetPendingHealAmount(uint targetId);

    IReadOnlyDictionary<uint, int> GetAllPendingHeals();
}

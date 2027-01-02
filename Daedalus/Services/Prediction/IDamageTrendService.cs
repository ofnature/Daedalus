using System.Collections.Generic;

namespace Daedalus.Services.Prediction;

public enum DamageTrend
{
    Decreasing = 0,

    Stable = 1,

    Increasing = 2,

    Spiking = 3
}

public enum HpTrend
{
    Rising = 0,

    Stable = 1,

    Falling = 2,

    /// <summary>Net loss of 10% of max HP or more in the window.</summary>
    Critical = 3
}

/// <summary>Damage intake trends for proactive cooldowns. Windows are seconds.</summary>
public interface IDamageTrendService
{
    /// <summary>Call once per frame; detects and records spikes.</summary>
    void Update(float deltaSeconds, IEnumerable<uint> partyEntityIds);

    DamageTrend GetPartyDamageTrend(float windowSeconds = 10f);

    DamageTrend GetEntityDamageTrend(uint entityId, float windowSeconds = 10f);

    bool IsDamageSpikeImminent(float confidenceThreshold = 0.8f);

    /// <summary>Change in damage per second per second; positive when rising.</summary>
    float GetDamageAcceleration(uint entityId, float windowSeconds = 5f);

    float GetCurrentDamageRate(uint entityId, float windowSeconds = 3f);

    /// <summary>0 with no spike, rising above 0.8 for a spike on a low-HP party.</summary>
    /// <param name="avgPartyHpPercent">0 to 1.</param>
    float GetSpikeSeverity(float avgPartyHpPercent);

    /// <summary>Next spike from periodic patterns; (float.MaxValue, 0) when none. Confidence is 0 to 1.</summary>
    (float secondsUntilSpike, float confidence) PredictNextSpike(uint entityId);

    void RecordSpikeEvent(uint entityId, int damageAmount);

    /// <summary>Consistently high party damage, which spike detection misses because the rate does not change.</summary>
    bool IsInHighDamagePhase(float thresholdDps = 800f, float durationSeconds = 3f);

    /// <summary>0 when not in a high-damage phase.</summary>
    float GetHighDamagePhaseDuration(float thresholdDps = 800f);

    HpTrend GetHpTrend(uint entityId, uint currentHp, uint maxHp, float windowSeconds = 3f);

    /// <summary>float.MaxValue when not losing HP.</summary>
    float EstimateTimeToDeath(uint entityId, uint currentHp, float windowSeconds = 3f);
}

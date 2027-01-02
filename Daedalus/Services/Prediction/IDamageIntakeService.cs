using System.Collections.Generic;

namespace Daedalus.Services.Prediction;

/// <summary>Damage intake per entity over a rolling window. Windows are seconds.</summary>
public interface IDamageIntakeService
{
    void RecordDamage(uint entityId, int amount);

    int GetRecentDamageIntake(uint entityId, float windowSeconds = 5f);

    /// <summary>Damage per second.</summary>
    float GetDamageRate(uint entityId, float windowSeconds = 5f);

    /// <summary>Sums every tracked entity, enemies included; use <see cref="GetPartyMemberDamageIntake"/> for the party.</summary>
    int GetPartyDamageIntake(float windowSeconds = 5f);

    /// <summary>Same scope as <see cref="GetPartyDamageIntake"/>, enemies included.</summary>
    float GetPartyDamageRate(float windowSeconds = 5f);

    /// <summary>Counts only the supplied entities, so outgoing damage to enemies is excluded.</summary>
    int GetPartyMemberDamageIntake(IEnumerable<uint> partyEntityIds, float windowSeconds = 5f);

    float GetPartyMemberDamageRate(IEnumerable<uint> partyEntityIds, float windowSeconds = 5f);

    void Clear();

    void ClearEntity(uint entityId);

    int ForecastPartyDamage(float forecastSeconds = 5f);

    int ForecastEntityDamage(uint entityId, float forecastSeconds = 5f);

    /// <param name="damagePerTick">Damage per 3-second tick.</param>
    void RegisterActiveDoT(uint entityId, int damagePerTick, float remainingDuration);

    void ClearActiveDoTs(uint entityId);

    void SetBossMechanicDetector(IBossMechanicDetector detector);

    /// <summary>Forecast as a fraction of max HP (can exceed 1).</summary>
    /// <param name="includeRaidwide">
    /// Pass false when also summing <see cref="ForecastPartyDamage"/>, or the raidwide counts twice.
    /// </param>
    float ForecastDamagePercent(uint entityId, int maxHp, float forecastSeconds = 5f, bool includeRaidwide = true);
}

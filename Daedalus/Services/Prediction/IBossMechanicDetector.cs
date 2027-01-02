namespace Daedalus.Services.Prediction;

/// <param name="Confidence">0 to 1.</param>
/// <param name="EstimatedDamagePercent">Fraction of max HP.</param>
public record RaidwidePrediction(
    float SecondsUntil,
    float Confidence,
    float EstimatedDamagePercent,
    float DetectedInterval);

/// <param name="Confidence">0 to 1.</param>
public record TankBusterPrediction(
    float SecondsUntil,
    float Confidence,
    int EstimatedDamage,
    uint TargetTankEntityId);

public interface IBossMechanicDetector
{
    bool IsRaidwideImminent { get; }

    bool IsTankBusterImminent { get; }

    /// <summary>float.MaxValue when none is predicted.</summary>
    float SecondsUntilNextRaidwide { get; }

    /// <summary>float.MaxValue when none is predicted.</summary>
    float SecondsUntilNextTankBuster { get; }

    RaidwidePrediction? PredictedRaidwide { get; }

    TankBusterPrediction? PredictedTankBuster { get; }

    float SecondsSinceLastRaidwide { get; }

    float SecondsSinceLastTankBuster { get; }

    /// <summary>Call once per frame.</summary>
    void Update();

    /// <param name="averageDamagePercent">Fraction of max HP.</param>
    void RecordRaidwideDamage(int affectedCount, float averageDamagePercent);

    /// <param name="damagePercent">Fraction of max HP.</param>
    void RecordTankBusterDamage(uint tankEntityId, float damagePercent, int damageAmount);

    /// <summary>Call on zone transitions.</summary>
    void Clear();
}

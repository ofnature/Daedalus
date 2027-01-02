namespace Daedalus.Services.Prediction;

/// <summary>Healing received per entity over a rolling window. Windows are seconds.</summary>
public interface IHealingIntakeService
{
    void RecordHealing(uint entityId, int amount);

    int GetRecentHealingIntake(uint entityId, float windowSeconds = 5f);

    /// <summary>Healing per second.</summary>
    float GetHealingRate(uint entityId, float windowSeconds = 5f);

    /// <summary>Sums every tracked entity, not only party members.</summary>
    int GetPartyHealingIntake(float windowSeconds = 5f);

    float GetPartyHealingRate(float windowSeconds = 5f);

    void Clear();

    void ClearEntity(uint entityId);
}

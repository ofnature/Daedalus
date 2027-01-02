using Daedalus.Config;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>Raises a HoT's apply threshold while the party takes heavy damage.</summary>
public static class DynamicRegenThresholdHelper
{
    public static float GetEffectiveThreshold(
        HealingConfig healing,
        IDamageIntakeService damageIntakeService,
        float baseThreshold)
        => GetEffectiveThreshold(healing, damageIntakeService, baseThreshold, partyMaxHpTotal: 0f);

    /// <summary>Share of the party's combined max HP lost per second that counts as heavy damage.</summary>
    // The flat DPS floor alone is crossed by boss auto-attacks on the tank at almost any level.
    public const float HeavyDamageShareOfPartyHpPerSecond = 0.05f;

    /// <summary>partyMaxHpTotal 0 uses the flat floor alone.</summary>
    public static float GetEffectiveThreshold(
        HealingConfig healing,
        IDamageIntakeService damageIntakeService,
        float baseThreshold,
        float partyMaxHpTotal)
    {
        if (!healing.EnableDynamicRegenThreshold)
            return baseThreshold;

        var partyDamageRate = damageIntakeService.GetPartyDamageRate(3f);
        if (!IsHeavyDamage(partyDamageRate, healing.RegenHighDamageDpsThreshold, partyMaxHpTotal))
            return baseThreshold;

        return baseThreshold > healing.RegenHighDamageThreshold
            ? baseThreshold
            : healing.RegenHighDamageThreshold;
    }

    /// <summary>Over the flat floor and over the share of party HP.</summary>
    internal static bool IsHeavyDamage(float partyDamageRate, float flatFloor, float partyMaxHpTotal)
        => partyDamageRate >= System.Math.Max(flatFloor, partyMaxHpTotal * HeavyDamageShareOfPartyHpPerSecond);
}

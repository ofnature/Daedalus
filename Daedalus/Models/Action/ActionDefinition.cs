using Daedalus.Services.Calculation;

namespace Daedalus.Models.Action;

public sealed class ActionDefinition
{
    /// <summary>
    /// For actions aimed at a dead target (raises): passes the scheduler's dead-target gate and opts the
    /// submit into the hard-target swap, since client auto-face follows the hard target.
    /// </summary>
    public bool CanTargetDead { get; init; }

    public required uint ActionId { get; init; }

    public required string Name { get; init; }

    public required byte MinLevel { get; init; }

    public required ActionCategory Category { get; init; }

    public required ActionTargetType TargetType { get; init; }

    public ActionEffectType EffectTypes { get; init; } = ActionEffectType.None;

    /// <summary>Cast time in seconds (0 for instant).</summary>
    public float CastTime { get; init; }

    /// <summary>Recast time in seconds (GCD actions typically 2.5s, oGCDs vary).</summary>
    public float RecastTime { get; init; } = 2.5f;

    /// <summary>Range in yalms (0 for self-targeted).</summary>
    public float Range { get; init; }

    /// <summary>Radius for AoE effects in yalms.</summary>
    public float Radius { get; init; }

    public int MpCost { get; init; }

    /// <summary>Job-gauge cost (Lumina's Action.PrimaryCostValue), set only where a rotation needs it; 0 otherwise.</summary>
    public int GaugeCost { get; init; }

    public int HealPotency { get; init; }

    public int DamagePotency { get; init; }

    public int ShieldPotency { get; init; }

    public uint? AppliedStatusId { get; init; }

    /// <summary>Duration of applied status in seconds.</summary>
    public float AppliedStatusDuration { get; init; }

    public float RangeSquared => Range * Range;

    public float RadiusSquared => Radius * Radius;

    public bool IsInstantCast => CastTime <= 0;

    public bool IsGCD => Category == ActionCategory.GCD;

    public bool IsOGCD => Category == ActionCategory.oGCD;

    public bool IsHeal => EffectTypes.HasFlag(ActionEffectType.Heal);

    public bool IsDamage => EffectTypes.HasFlag(ActionEffectType.Damage);

    public bool IsAoE => TargetType is ActionTargetType.PartyAoE or ActionTargetType.GroundAoE;

    public int EstimateHealAmount(int mind, int determination, int weaponDamage, int level)
    {
        return HealingCalculator.CalculateHeal(HealPotency, mind, determination, weaponDamage, level);
    }

    /// <summary>Without the correction factor, for calibration.</summary>
    public int EstimateHealAmountRaw(int mind, int determination, int weaponDamage, int level)
    {
        return HealingCalculator.CalculateHealRaw(HealPotency, mind, determination, weaponDamage, level);
    }

    public override string ToString() => $"{Name} ({ActionId})";
}

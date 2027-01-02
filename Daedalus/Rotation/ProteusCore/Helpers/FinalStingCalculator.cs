using System;

namespace Daedalus.Rotation.ProteusCore.Helpers;

/// <summary>
/// Non-crit Final Sting damage estimate, scaled from one unbuffed non-crit hit of a known-potency spell.
/// Final Sting is physical: Whistle's Harmonized applies, Bristle's Boost (magic only) does not.
/// </summary>
public static class FinalStingCalculator
{
    public const float FinalStingPotency = 2000f;

    // Multipliers from mage.blue and the game descriptions, all multiplicative.
    public const float WaxingNocturneMult = 1.5f;   // Moon Flute: +50% damage dealt
    public const float HarmonizedMult = 1.8f;       // Whistle: next physical spell +80%
    public const float OffGuardMult = 1.05f;        // target takes +5% (all damage)
    public const float BasicInstinctMult = 2.0f;    // solo duty: +100% damage dealt
    public const float MightyGuardMult = 0.6f;      // stance: -40% damage dealt, still applies under Basic Instinct

    /// <param name="baselineDamage">Non-crit damage of the unbuffed calibration hit.</param>
    /// <param name="baselinePotency">The calibration spell's potency (Sonic Boom 210, Final Sting 2000).</param>
    public static float Estimate(
        float baselineDamage,
        float baselinePotency,
        bool waxingNocturne = false,
        bool harmonized = false,
        bool offGuard = false,
        bool basicInstinct = false,
        bool mightyGuard = false)
    {
        if (baselineDamage <= 0f || baselinePotency <= 0f)
            return 0f;

        var damage = baselineDamage * (FinalStingPotency / baselinePotency);
        if (waxingNocturne) damage *= WaxingNocturneMult;
        if (harmonized) damage *= HarmonizedMult;
        if (offGuard) damage *= OffGuardMult;
        if (basicInstinct) damage *= BasicInstinctMult;
        if (mightyGuard) damage *= MightyGuardMult;
        return damage;
    }

    /// <summary>Simultaneous stingers needed: ceil(hp / (perSting × safety)), safety clamped to 0.1-1.</summary>
    public static int StingersNeeded(long targetHp, float perStingDamage, float safetyFactor)
    {
        if (targetHp <= 0)
            return 0;
        var effective = perStingDamage * Math.Clamp(safetyFactor, 0.1f, 1f);
        if (effective <= 0f)
            return int.MaxValue;
        return (int)Math.Ceiling(targetHp / effective);
    }
}

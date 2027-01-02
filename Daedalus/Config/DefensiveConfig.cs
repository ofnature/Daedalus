using System;

namespace Daedalus.Config;

/// <summary>WHM defensive cooldowns.</summary>
public sealed class DefensiveConfig
{
    public bool EnableDivineBenison { get; set; } = true;
    public bool EnablePlenaryIndulgence { get; set; } = true;
    public bool EnableTemperance { get; set; } = true;
    public bool EnableAquaveil { get; set; } = true;
    public bool EnableLiturgyOfTheBell { get; set; } = true;
    public bool EnableDivineCaress { get; set; } = true;

    /// <summary>Party average HP fraction below which defensive cooldowns are used proactively.</summary>
    private float _defensiveCooldownThreshold = 0.80f;
    public float DefensiveCooldownThreshold
    {
        get => _defensiveCooldownThreshold;
        set => _defensiveCooldownThreshold = Math.Clamp(value, 0.1f, 1.0f);
    }

    /// <summary>Pair defensives with AoE heals, for example Plenary Indulgence before Medica or Cure III.</summary>
    public bool UseDefensivesWithAoEHeals { get; set; } = true;

    /// <summary>Lower the proactive defensive threshold while the party takes heavy damage.</summary>
    public bool UseDynamicDefensiveThresholds { get; set; } = true;

    /// <summary>Party-wide damage per second at or above which defensives are used early.</summary>
    private float _damageSpikeTriggerRate = 2000f;
    public float DamageSpikeTriggerRate
    {
        get => _damageSpikeTriggerRate;
        set => _damageSpikeTriggerRate = Math.Clamp(value, 0f, 10000f);
    }

    /// <summary>Apply cooldowns such as Divine Benison before HP drops, from sustained damage intake.</summary>
    public bool EnableProactiveCooldowns { get; set; } = true;

    /// <summary>Tank damage per second at or above which Divine Benison goes on while HP is still high.</summary>
    private float _proactiveBenisonDamageRate = 500f;
    public float ProactiveBenisonDamageRate
    {
        get => _proactiveBenisonDamageRate;
        set => _proactiveBenisonDamageRate = Math.Clamp(value, 0f, 5000f);
    }

    /// <summary>Tank damage per second at or above which Aquaveil goes on while HP is still high.</summary>
    private float _proactiveAquaveilDamageRate = 300f;
    public float ProactiveAquaveilDamageRate
    {
        get => _proactiveAquaveilDamageRate;
        set => _proactiveAquaveilDamageRate = Math.Clamp(value, 0f, 5000f);
    }

    /// <summary>Fire Temperance earlier when the damage trend is spiking.</summary>
    public bool UseTemperanceTrendAnalysis { get; set; } = true;
}

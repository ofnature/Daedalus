using System;

namespace Daedalus.Config;

/// <summary>How WHM weighs damage against healing.</summary>
public enum DpsPriorityMode
{
    /// <summary>Only deal damage while the party is above the healthy threshold.</summary>
    HealFirst,

    /// <summary>More damage while still keeping up healing.</summary>
    Balanced,

    /// <summary>Most damage, little proactive healing.</summary>
    DpsFirst
}

/// <summary>WHM damage spells (Stone/Glare and Holy).</summary>
public sealed class DamageConfig
{
    public DpsPriorityMode DpsPriority { get; set; } = DpsPriorityMode.HealFirst;

    public bool EnableStone { get; set; } = true;
    public bool EnableStoneII { get; set; } = true;
    public bool EnableStoneIII { get; set; } = true;
    public bool EnableStoneIV { get; set; } = true;
    public bool EnableGlare { get; set; } = true;
    public bool EnableGlareIII { get; set; } = true;
    public bool EnableGlareIV { get; set; } = true;

    public bool EnableHoly { get; set; } = true;
    public bool EnableHolyIII { get; set; } = true;

    public bool EnableAfflatusMisery { get; set; } = true;

    /// <summary>Enemies within Holy's 8y radius needed to use it.</summary>
    private int _aoEDamageMinTargets = 3;
    public int AoEDamageMinTargets
    {
        get => _aoEDamageMinTargets;
        set => _aoEDamageMinTargets = Math.Clamp(value, 1, 8);
    }
}

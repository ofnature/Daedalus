using System;

namespace Daedalus.Models;

public sealed record ShieldInfo
{
    public uint TargetId { get; init; }

    public uint StatusId { get; init; }

    /// <summary>Estimated HP, from the shield potency and the source's stats.</summary>
    public int ShieldValue { get; init; }

    /// <summary>Seconds.</summary>
    public float RemainingDuration { get; init; }

    public DateTime AppliedTime { get; init; } = DateTime.UtcNow;

    public uint SourceId { get; init; }

    public string Name { get; init; } = "";

    /// <summary>A percentage shield (Divine Benison) rather than a flat one (Galvanize).</summary>
    public bool IsPercentageBased { get; init; }
}

public static class ShieldStatusIds
{
    // White Mage shields
    public const uint DivineBenison = 1218;  // 15% max HP shield
    public const uint Aquaveil = 2708;       // Damage reduction (not technically a shield, but reduces damage)

    // Scholar shields
    public const uint Galvanize = 297;       // From Adloquium/Succor
    public const uint Catalyze = 1918;       // Crit Adlo shield
    public const uint SeraphicVeil = 1917;   // From Seraph
    public const uint SacredSoil = 299;      // Ground effect + regen (Lv78+)

    // Sage shields
    public const uint EukrasianDiagnosis = 2607;  // Single target barrier
    public const uint EukrasianPrognosis = 2609;  // AoE barrier
    public const uint Kerachole = 2618;           // Party mitigation + regen

    // Astrologian shields (technically not shields but damage reduction)
    public const uint CollectiveUnconscious = 849;  // Damage reduction
    public const uint CelestialOpposition = 1879;   // Heal + barrier (with AST trait)
    public const uint Exaltation = 2717;            // Single target damage reduction + heal

    // Tank self-shields
    public const uint Sheltron = 1856;       // PLD - blocks incoming damage
    public const uint HolySheltron = 2674;   // PLD - enhanced version
    public const uint Bloodwhetting = 2678;  // WAR - HP shield on damage
    public const uint StemTheTide = 2680;    // WAR - barrier from Bloodwhetting
    public const uint TheBlackestNight = 1178; // DRK - 25% HP shield
    public const uint HeartOfCorundum = 2683;  // GNB - damage reduction + heal
    public const uint Camouflage = 1832;       // GNB - parry rate up
}

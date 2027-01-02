namespace Daedalus.Rotation.ApolloCore.Modules.Healing;

/// <summary>Healing handler priorities; lower runs first.</summary>
public enum HealingPriority
{
    DoomTopOff = 5,

    Benediction = 10,

    AssizeHealing = 15,

    Esuna = 20,

    Tetragrammaton = 25,

    PreemptiveHeal = 30,

    AoEHeal = 34,

    /// <summary>After AoEHeal, so Regen only goes out when too few are hurt for an AoE heal.</summary>
    Regen = 35,

    SingleHeal = 50,

    /// <summary>Prefers Lily heals at 2 Blood Lilies.</summary>
    BloodLilyBuilding = 60,

    LilyCapPrevention = 80
}

using System;

namespace Daedalus.Models.Action;

public enum ActionCategory
{
    GCD,

    oGCD,

    /// <summary>No GCD and no animation lock (Sprint, Mount); not used in rotations.</summary>
    Utility
}

[Flags]
public enum ActionEffectType
{
    None = 0,
    Damage = 1 << 0,
    Heal = 1 << 1,
    Shield = 1 << 2,
    Buff = 1 << 3,
    Debuff = 1 << 4,
    DoT = 1 << 5,
    HoT = 1 << 6,
    Cleanse = 1 << 7,
    Raise = 1 << 8,
    MpRestore = 1 << 9,
    Movement = 1 << 10
}

public enum ActionTargetType
{
    Self,

    SingleAlly,

    SingleEnemy,

    PartyAoE,

    GroundAoE,

    Cone,

    Line
}


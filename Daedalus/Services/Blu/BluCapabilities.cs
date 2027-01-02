using System;
using Daedalus.Config.DPS;
using Daedalus.Data;

namespace Daedalus.Services.Blu;

/// <summary>
/// Capability bitfield a BLU toon advertises in its LAN heartbeat (payload field <c>cap</c>): coordination spells
/// learned and slotted, plus role hints. Old clients read 0, and missing bits mean "cannot be assigned".
/// Bit positions are wire format: append new bits, never reorder.
/// </summary>
[Flags]
public enum BluCapabilities : uint
{
    None = 0,

    /// <summary>Bleed-family DoT, shared status 1714.</summary>
    SongOfTorment = 1u << 0,

    /// <summary>The infinite DoT; one owner casts it once per target.</summary>
    MortalFlame = 1u << 1,

    BreathOfMagic = 1u << 2,

    MoonFlute = 1u << 3,

    Gobskin = 1u << 4,

    /// <summary>Never set on the tank-role toon, which is the Cactguard target.</summary>
    Cactguard = 1u << 5,

    /// <summary>Set only when opted in to fleet sting, never on the tank role.</summary>
    FinalSting = 1u << 6,

    Level5Death = 1u << 7,

    StickyTongue = 1u << 8,

    Avail = 1u << 9,

    RamsVoice = 1u << 10,

    Ultravibration = 1u << 11,

    /// <summary>Every BLU heartbeat reads "DPS" job-wise, so the configured role rides here.</summary>
    HealerRole = 1u << 12,

    TankRole = 1u << 13,

    /// <summary>
    /// Operator-picked freeze/shatter toon. Runtime-only and carried in the heartbeat, so every box elects the same
    /// owner with no extra sync state.
    /// </summary>
    PreferredFreezeShatter = 1u << 14,
}

/// <summary>Session-only fleet preferences set via LAN commands.</summary>
public static class BluFleetPreference
{
    public static bool PreferFreezeShatter { get; set; }
}

public static class BluCapabilityMap
{
    /// <summary>
    /// <paramref name="isSpellUsable"/> is the rotation's own learned-and-slotted check, so a toon never advertises
    /// what it cannot cast. <paramref name="fleetStingOptIn"/> gates FinalSting, since the cast kills the character.
    /// </summary>
    public static BluCapabilities Compute(Func<uint, bool> isSpellUsable, BluRole role, bool fleetStingOptIn = false)
    {
        var caps = BluCapabilities.None;

        void Add(uint actionId, BluCapabilities flag)
        {
            if (isSpellUsable(actionId)) caps |= flag;
        }

        Add(BLUActions.SongOfTorment.ActionId, BluCapabilities.SongOfTorment);
        Add(BLUActions.MortalFlame.ActionId, BluCapabilities.MortalFlame);
        Add(BLUActions.BreathOfMagic.ActionId, BluCapabilities.BreathOfMagic);
        Add(BLUActions.MoonFlute.ActionId, BluCapabilities.MoonFlute);
        Add(BLUActions.Gobskin.ActionId, BluCapabilities.Gobskin);
        Add(BLUActions.UtilityIds.Level5Death, BluCapabilities.Level5Death);
        Add(BLUActions.UtilityIds.StickyTongue, BluCapabilities.StickyTongue);
        Add(BLUActions.UtilityIds.Avail, BluCapabilities.Avail);
        Add(BLUActions.TheRamsVoice.ActionId, BluCapabilities.RamsVoice);
        Add(BLUActions.Ultravibration.ActionId, BluCapabilities.Ultravibration);

        // The tank is the Cactguard target and must hold the boss, so it never stings.
        if (role != BluRole.Tank)
        {
            Add(BLUActions.Cactguard.ActionId, BluCapabilities.Cactguard);
            if (fleetStingOptIn)
                Add(BLUActions.FinalSting.ActionId, BluCapabilities.FinalSting);
        }

        if (role == BluRole.Healer) caps |= BluCapabilities.HealerRole;
        if (role == BluRole.Tank) caps |= BluCapabilities.TankRole;
        if (BluFleetPreference.PreferFreezeShatter) caps |= BluCapabilities.PreferredFreezeShatter;

        return caps;
    }
}

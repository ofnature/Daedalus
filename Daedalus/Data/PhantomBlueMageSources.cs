using System.Collections.Generic;

namespace Daedalus.Data;

/// <param name="Enemy">The enemy that must use the spell in front of you, then die.</param>
/// <param name="Where">Zone location, or the critical encounter that spawns the enemy.</param>
public readonly record struct PhantomBlueMageSource(
    uint ActionId, string Spell, byte RequiredLevel, string Enemy, string Where);

/// <summary>
/// Which enemy teaches each Phantom Blue Mage spell. Reference data, kept apart from the
/// observed weakness table. The game data has no learn table for these, so this is transcribed
/// from https://ffxiv.consolegameswiki.com/wiki/Phantom_Blue_Mage (not from the AGPL dataset
/// of Another_Occult_Crescent_Helper).
/// </summary>
public static class PhantomBlueMageSources
{
    public const string UnlockedByDefault = "Unlocked by default";

    /// <summary>Every spell, in unlock order. All are learned in North Horn.</summary>
    public static readonly IReadOnlyList<PhantomBlueMageSource> All =
    [
        new(49085, "Occult Aero", 1, UnlockedByDefault, string.Empty),
        new(49086, "Occult Missile", 1, "Pallmagia", "Appalling Behavior (critical encounter)"),
        new(49087, "Occult Aqua Breath", 1, "Crescent Stoneshell", "North Horn (X:31, Y:8)"),
        new(49089, "Occult Aero II", 2, "Crescent Anila", "North Horn (X:16, Y:37)"),
        new(49088, "Occult Mighty Guard", 2, "Crescent Bibliotaph", "North Horn (X:38, Y:31)"),
        new(49091, "Occult Aero III", 3, "Alabaster Blade", "Quarried Away (critical encounter)"),
        new(49090, "Occult White Wind", 3, "Crescent Flame", "North Horn (X:5, Y:36)"),
    ];

    public static PhantomBlueMageSource? For(uint actionId)
    {
        foreach (var s in All)
        {
            if (s.ActionId == actionId)
                return s;
        }

        return null;
    }
}

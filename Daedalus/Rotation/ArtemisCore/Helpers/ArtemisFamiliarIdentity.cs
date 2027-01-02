using Daedalus.Data;

namespace Daedalus.Rotation.ArtemisCore.Helpers;

/// <summary>Which beast the summoned familiar is, and so the colour of its Trick.</summary>
public static class ArtemisFamiliarIdentity
{
    /// <summary>
    /// By in-world name first; otherwise by the last Battlehorn pressed (its XBMPet RowId is the Bestiary number),
    /// which covers non-English clients. Null when neither matches.
    /// </summary>
    public static BstFamiliar? Resolve(bool hasFamiliar, string? familiarName, uint activeBattlehornRow)
    {
        if (!hasFamiliar)
            return null;

        return BstFamiliars.ByName(familiarName) ?? BstFamiliars.ByBestiaryNo(activeBattlehornRow);
    }
}

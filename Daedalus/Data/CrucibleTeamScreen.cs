using System.Linq;

namespace Daedalus.Data;

/// <summary>
/// The team screen's values (XBMPetParty, both Team Composition and the horn screen): value 5 is the count, then one
/// block of <see cref="Stride"/> values per beast, starting with its rank text and its icon (<see cref="IconBase"/> +
/// Bestiary number).
/// </summary>
public static class CrucibleTeamScreen
{
    public const int CountIndex = 5;
    public const int FirstRankIndex = 6;
    public const int FirstIconIndex = 7;
    public const int Stride = 77;
    public const long IconBase = 242000;

    public static int RankIndex(int member) => FirstRankIndex + (Stride * member);

    public static int IconIndex(int member) => FirstIconIndex + (Stride * member);

    /// <summary>
    /// Null when the values are not a beast or a rank. The rank text starts with a paw glyph (U+E036), so only its digits
    /// are read.
    /// </summary>
    public static (int PetId, int Rank)? Member(string rankText, long icon)
    {
        var petId = icon - IconBase;
        var digits = new string(rankText.Where(char.IsAsciiDigit).ToArray());
        if (petId is < 1 or > 50 || !int.TryParse(digits, out var rank) || rank is < 1 or > CrucibleLevelPlan.MaxRank)
            return null;
        return ((int)petId, rank);
    }
}

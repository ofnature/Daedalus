using System.Linq;

namespace Daedalus.Data;

/// <summary>
/// The Master's Bestiary detail panel (XBMMonsterBookDetail), read from text nodes: 12 "No. 1", 40 "RANK 3", 42 "21/100"
/// (EXP). The rank shown is capped at the current board's sync; EXP is never synced and reads "-/-" at rank 25.
/// </summary>
public static class CrucibleBestiaryDetail
{
    public const string Window = "XBMMonsterBookDetail";
    public const string Notebook = "XBMMonsterNotebook";
    public const uint NumberNode = 12;
    public const uint RankNode = 40;
    public const uint ExpNode = 42;

    /// <summary>Beasts per Bestiary page (two pages, 50 beasts).</summary>
    public const int PageSize = 25;

    /// <summary>Null when the panel shows no beast or no rank. EXP "-/-" means rank 25 with EXP null.</summary>
    public static (int PetId, int Rank, int? Exp)? Parse(string numberText, string rankText, string expText)
    {
        if (!int.TryParse(Digits(numberText), out var petId) || petId is < 1 or > 50)
            return null;
        if (!int.TryParse(Digits(rankText), out var rank) || rank is < 1 or > CrucibleLevelPlan.MaxRank)
            return null;

        var before = expText.Split('/')[0];
        if (before.Contains('-') && Digits(before).Length == 0)
            return (petId, CrucibleLevelPlan.MaxRank, null);

        return (petId, rank, int.TryParse(Digits(before), out var e) ? (int?)e : null);
    }

    /// <summary>
    /// The rank and EXP to keep after a reading. The shown rank may be the sync cap, so it only raises the known rank.
    /// EXP lower than last time at the same rank means one rank up (assumes under 100 EXP between readings).
    /// </summary>
    public static (int Rank, int? Exp) Merge(int? knownRank, int? knownExp, int readRank, int? readExp)
    {
        if (knownRank is not { } known || readRank > known)
            return (readRank, readExp);
        if (readExp is not { } exp)
            return (known, knownExp);
        if (knownExp is { } last && exp < last && known < CrucibleLevelPlan.MaxRank)
            return (known + 1, exp);
        return (known, exp);
    }

    private static string Digits(string text) => new(text.Where(char.IsAsciiDigit).ToArray());
}

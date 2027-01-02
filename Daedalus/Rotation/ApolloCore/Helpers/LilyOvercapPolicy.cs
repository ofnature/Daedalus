namespace Daedalus.Rotation.ApolloCore.Helpers;

/// <summary>When to spend a Lily so none is wasted (as RSR's LilyAfterGCD).</summary>
public static class LilyOvercapPolicy
{
    public const int MaxLilies = 3;

    /// <summary>At 2/3, dump when the next Lily is due within about one GCD.</summary>
    public const float NearlyFullOvercapSeconds = 2.5f;

    /// <summary>True at 3/3, or at 2/3 with the next Lily due within <see cref="NearlyFullOvercapSeconds"/>.</summary>
    public static bool ShouldDump(int lilyCount, float secondsUntilNextLily) =>
        lilyCount >= MaxLilies
        || (lilyCount == MaxLilies - 1 && secondsUntilNextLily <= NearlyFullOvercapSeconds);
}

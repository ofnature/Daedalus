namespace Daedalus.Services.Positional;

/// <summary>Positionals apply only on single-target pulls.</summary>
public static class PositionalRequirementHelper
{
    public const float MeleeRangeYalms = 5f;

    /// <summary>Scan radius when counting engaged hostiles.</summary>
    public const float EngagedScanYalms = 25f;

    public static bool ShouldApply(int engagedEnemies)
        => engagedEnemies <= 1;
}

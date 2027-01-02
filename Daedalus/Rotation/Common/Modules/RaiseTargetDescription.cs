namespace Daedalus.Rotation.Common.Modules;

/// <summary>Explains why a healer has no raise target.</summary>
public static class RaiseTargetDescription
{
    /// <summary>Tells an empty party apart from a body out of raise range; the finder filters by range.</summary>
    public static string Describe(
        float? nearestDeadDistance, float raiseRangeYalms, bool resurrectionBlocked = false)
    {
        if (resurrectionBlocked)
            return "Resurrection blocked here — ordinary raises cannot land (Occult Raise only)";

        if (nearestDeadDistance is not { } distance)
            return "No target";

        return distance > raiseRangeYalms
            ? $"Dead ally {distance:F0}y away — out of {raiseRangeYalms:F0}y raise range"
            : "No target";
    }
}

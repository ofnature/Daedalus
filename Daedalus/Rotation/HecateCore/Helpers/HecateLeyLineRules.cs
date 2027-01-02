using Daedalus.Data;

namespace Daedalus.Rotation.HecateCore.Helpers;

/// <summary>
/// Ley Lines placement rules. The haste (status 738, Circle of Power) applies only while the player
/// stands in the circle (status 737); Retrace moves the circle to the player without resetting its duration.
/// </summary>
public static class HecateLeyLineRules
{
    // Below this much Ley Lines left, Retrace's 40s recast is worth more than the remaining haste.
    public const float RetraceMinRemainingSeconds = 5f;

    /// <summary>
    /// True when a circle exists, the player is outside it, and the player is not about to move.
    /// </summary>
    public static bool ShouldRetrace(
        bool enabled,
        byte level,
        bool retraceReady,
        bool hasLeyLines,
        bool inCircleOfPower,
        float leyLinesRemaining,
        bool isMoving,
        bool movementImminent)
        => enabled
           && level >= BLMActions.Retrace.MinLevel
           && retraceReady
           && hasLeyLines
           && !inCircleOfPower
           && leyLinesRemaining >= RetraceMinRemainingSeconds
           && !isMoving
           && !movementImminent;
}

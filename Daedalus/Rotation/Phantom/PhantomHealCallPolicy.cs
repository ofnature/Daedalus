using Daedalus.Data;

namespace Daedalus.Rotation.Phantom;

/// <summary>
/// A healer in a long phantom cast (Occult Comet 8s, the Phantom Summoner's 4-6s) cannot heal until it ends,
/// and Doom from Deep Freeze kills in 10s. When an urgent top-off is called (Deep Freeze, a Doom status, False
/// Prediction) the healer cancels the cast, and the layer must not restart it while the call stands.
/// </summary>
public static class PhantomHealCallPolicy
{
    /// <summary>Casts of 2.3-2.5s finish before the heal would be ready anyway.</summary>
    public const float LongCastSeconds = 3f;

    public const float MinRemainingToCancelSeconds = 0.5f;

    private static readonly uint[] HealingPhantomActionIds = [49068]; // Occult Cure III

    public static bool IsLongNonHealPhantomCast(uint actionId, float castSeconds)
    {
        if (castSeconds < LongCastSeconds || System.Array.IndexOf(HealingPhantomActionIds, actionId) >= 0)
            return false;

        foreach (var def in PhantomActions.All)
        {
            if (def.ActionId == actionId)
                return true;
        }

        return false;
    }

    public static bool ShouldCancel(bool isHealer, bool healCallPending, bool castIsLongNonHealPhantom,
        float castRemainingSeconds)
        => isHealer && healCallPending && castIsLongNonHealPhantom
           && castRemainingSeconds > MinRemainingToCancelSeconds;

    public static bool ShouldHoldLongCast(bool isHealer, bool healCallPending, bool actionIsLongNonHealPhantom)
        => isHealer && healCallPending && actionIsLongNonHealPhantom;
}

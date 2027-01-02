using Daedalus.Data;
using Daedalus.Rotation.HermesCore.Context;

namespace Daedalus.Rotation.HermesCore.Helpers;

/// <summary>
/// RSR's NIN mudra gate (status 496 and GcdRemaining over 0.6s), plus open GCDs reserved for
/// mudra and ninjutsu steps. NinjutsuModule runs before DamageModule.
/// </summary>
internal static class HermesMudraGate
{
    // Same value as RSR's gate (> 0.6f). Inside this band a combo weaponskill turns the chain into Rabbit Medium.
    public const float RsrGcdRemainingThresholdSeconds = 0.6f;

    public static bool ShouldBlockComboGcds(IHermesContext context)
    {
        // A combo GCD between Chi and Doton fails the sequence, so Rabbit is cleared first.
        if (HermesNinjutsuMudraExecutor.IsRabbitFailureSlot(context))
            return true;

        if (!context.MudraHelper.IsSequenceActive)
        {
            // Orphaned signs: our sequence aborted but the game still holds signs and a pending slot.
            // Any weaponskill turns that into Rabbit Medium, so hold until TryResumeOrphanedMudraSlot
            // adopts the chain or the signs expire.
            if (context.HasGameMudraStatus
                && !HermesNinjutsuSlotProbe.IsNoActiveNinjutsu(
                    HermesNinjutsuSlotProbe.GetEffectiveSlotId(context.ActionService)))
                return true;

            return false;
        }

        var aim = context.MudraHelper.TargetNinjutsu;
        if (aim == NINActions.NinjutsuType.None)
            return false;

        if (ShouldBlockComboGcds(context.HasGameMudraStatus, context.ActionService.GcdRemaining))
        {
            // Status 496 alone must not idle the rotation during Ten recast; block only when a step is due.
            if (HermesNinjutsuMudraExecutor.IsWaitingForSlotAcknowledge(context, aim)
                || HermesNinjutsuMudraExecutor.IsPendingNinjutsuFinishStep(context, aim)
                || HermesNinjutsuMudraExecutor.WillConsumeOpenGcdForMudraStep(context, aim))
                return true;
        }

        // A combo GCD between mudra presses turns the chain into Rabbit Medium.
        if (context.MudraHelper.MudraCount > 0)
            return true;

        if (HermesNinjutsuMudraExecutor.IsWaitingForSlotAcknowledge(context, aim))
            return true;

        // Slot shows the ninjutsu but the finish press is not ready yet: keep the GCD for it.
        if (HermesNinjutsuMudraExecutor.IsPendingNinjutsuFinishStep(context, aim))
            return true;

        // First mudra is out of charges, NinjutsuModule aborts, so filler may run.
        if (HermesNinjutsuMudraExecutor.IsFirstMudraBlockedOnCharge(context, aim))
            return false;

        // A mudra press is due on this GCD; a combo GCD must not take it.
        return HermesNinjutsuMudraExecutor.WillConsumeOpenGcdForMudraStep(context, aim);
    }

    public static bool ShouldBlockComboGcds(bool hasGameMudraStatus, float gcdRemainingSeconds)
        => hasGameMudraStatus && gcdRemainingSeconds > RsrGcdRemainingThresholdSeconds;
}

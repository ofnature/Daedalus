using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.HermesCore.Context;
using Daedalus.Services;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.HermesCore.Helpers;

/// <summary>Burst prep window: Shadow Walker up and Kunai's Bane or Trick Attack ready.</summary>
internal static class HermesBurstPrepHelper
{
    public static bool IsBurstPrepWindow(IHermesContext context)
    {
        if (!context.HasSuiton)
            return false;

        return IsKunaisBaneOrTrickReady(context.ActionService, context.Player.Level);
    }

    public static bool IsKunaisBaneOrTrickReady(IActionService actionService, byte level)
    {
        if (level >= NINActions.KunaisBane.MinLevel)
            return actionService.IsActionReady(NINActions.KunaisBane.ActionId);

        if (level >= NINActions.TrickAttack.MinLevel)
            return actionService.IsActionReady(NINActions.TrickAttack.ActionId);

        return false;
    }

    public static bool WouldHoldKunaisBane(IHermesContext context, IBurstWindowService? burstWindowService)
    {
        if (!HermesBurnHelper.ShouldPoolForRaidBurst(context))
            return false;

        if (BurstHoldHelper.ShouldHoldForPhaseTransition(context.TimelineService))
            return true;

        return BurstHoldHelper.ShouldHoldForBurst(
            burstWindowService,
            context.Configuration.Ninja.KunaisBaneHoldTime);
    }

    /// <summary>Combo GCDs are never held; holding them left multi-second gaps.</summary>
    public static bool ShouldHoldComboGcds(
        IHermesContext context,
        MudraHelper mudraHelper,
        IBurstWindowService? burstWindowService = null)
    {
        mudraHelper.ClearBurstPrepHold();
        return false;
    }

    /// <summary>Single target is forced only during burst prep, not for all of Shadow Walker.</summary>
    public static bool ShouldSuppressAoE(IHermesContext context, int enemyCount, int aoeThreshold)
        => IsBurstPrepWindow(context);
}

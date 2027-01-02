using Daedalus.Data;
using Daedalus.Services.Positional.Navigation;

namespace Daedalus.Services.Positional;

/// <summary>
/// SAM anticipation after Avarice <c>IsSAMAnticipatedRear/Flank</c>: fires after Jinpu/Shifu, after Hakaze/Gyofu,
/// or under Meikyo Shisui, where it follows <see cref="SAMActions.NextMeikyoFinisher"/>.
/// </summary>
public sealed class SamuraiPositionalAnticipationProvider : IPositionalAnticipationProvider
{
    /// <summary>Must match the Fugetsu/Fuka refresh threshold in <see cref="NikeCore.Modules.DamageModule"/>.</summary>
    private const float BuffRefreshThresholdSeconds = 10f;

    public PositionalAnticipation? GetAnticipatedPositional(in PositionalAnticipationContext context)
    {
        if (context.TargetHasPositionalImmunity || context.HasTrueNorth)
            return null;

        // Under Meikyo the rotation spends a stack before any combo step, so only the Meikyo order predicts the next GCD.
        if (context.HasMeikyoShisui && !context.SuppressMeikyoAnticipation)
            return MeikyoFinisher(in context);

        if (TryGetRear(in context, out var rear))
            return rear;

        if (TryGetFlank(in context, out var flank))
            return flank;

        return null;
    }

    private static bool TryGetRear(in PositionalAnticipationContext context, out PositionalAnticipation anticipation)
    {
        anticipation = default;
        if (context.PlayerLevel < SAMActions.Gekko.MinLevel)
            return false;

        if (context.LastComboAction == SAMActions.Jinpu.ActionId)
        {
            anticipation = new PositionalAnticipation(
                PositionalType.Rear,
                SAMActions.Gekko.ActionId,
                PositionalAnticipationReason.ComboSetup);
            return true;
        }

        return TryGetEarlyRear(in context, out anticipation);
    }

    private static bool TryGetFlank(in PositionalAnticipationContext context, out PositionalAnticipation anticipation)
    {
        anticipation = default;
        if (context.PlayerLevel < SAMActions.Kasha.MinLevel)
            return false;

        if (context.LastComboAction == SAMActions.Shifu.ActionId)
        {
            anticipation = new PositionalAnticipation(
                PositionalType.Flank,
                SAMActions.Kasha.ActionId,
                PositionalAnticipationReason.ComboSetup);
            return true;
        }

        return TryGetEarlyFlank(in context, out anticipation);
    }

    /// <summary>Null for Yukikaze, which has no positional.</summary>
    private static PositionalAnticipation? MeikyoFinisher(in PositionalAnticipationContext context)
    {
        var next = SAMActions.NextMeikyoFinisher(
            context.HasGetsuSen, context.HasKaSen, context.HasSetsuSen, context.IsAtFlank).ActionId;

        if (next == SAMActions.Gekko.ActionId && context.PlayerLevel >= SAMActions.Gekko.MinLevel)
            return new PositionalAnticipation(PositionalType.Rear, SAMActions.Gekko.ActionId, PositionalAnticipationReason.MeikyoSen);

        if (next == SAMActions.Kasha.ActionId && context.PlayerLevel >= SAMActions.Kasha.MinLevel)
            return new PositionalAnticipation(PositionalType.Flank, SAMActions.Kasha.ActionId, PositionalAnticipationReason.MeikyoSen);

        return null;
    }

    /// <summary>After Hakaze/Gyofu when the Jinpu path is likely (Fugetsu missing or expiring).</summary>
    private static bool TryGetEarlyRear(in PositionalAnticipationContext context, out PositionalAnticipation anticipation)
    {
        anticipation = default;
        if (!IsComboStarter(context.LastComboAction))
            return false;

        if (context.PlayerLevel < SAMActions.Jinpu.MinLevel)
            return false;

        if (!NeedsFugetsuRefresh(in context))
            return false;

        anticipation = new PositionalAnticipation(
            PositionalType.Rear,
            SAMActions.Gekko.ActionId,
            PositionalAnticipationReason.ComboSetup);
        return true;
    }

    /// <summary>After Hakaze/Gyofu when the Shifu path is likely; Jinpu comes first, as in the DamageModule.</summary>
    private static bool TryGetEarlyFlank(in PositionalAnticipationContext context, out PositionalAnticipation anticipation)
    {
        anticipation = default;
        if (!IsComboStarter(context.LastComboAction))
            return false;

        if (context.PlayerLevel < SAMActions.Shifu.MinLevel)
            return false;

        if (NeedsFugetsuRefresh(in context))
            return false;

        if (!NeedsFukaRefresh(in context))
            return false;

        anticipation = new PositionalAnticipation(
            PositionalType.Flank,
            SAMActions.Kasha.ActionId,
            PositionalAnticipationReason.ComboSetup);
        return true;
    }

    private static bool IsComboStarter(uint lastComboAction)
        => lastComboAction == SAMActions.Hakaze.ActionId
           || lastComboAction == SAMActions.Gyofu.ActionId;

    private static bool NeedsFugetsuRefresh(in PositionalAnticipationContext context)
        => !context.HasFugetsu || context.FugetsuRemainingSeconds < BuffRefreshThresholdSeconds;

    private static bool NeedsFukaRefresh(in PositionalAnticipationContext context)
        => !context.HasFuka || context.FukaRemainingSeconds < BuffRefreshThresholdSeconds;
}

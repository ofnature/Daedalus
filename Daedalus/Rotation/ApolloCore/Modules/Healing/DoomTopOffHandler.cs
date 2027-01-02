using System;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Abilities;
using Daedalus.Rotation.ApolloCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Action;

namespace Daedalus.Rotation.ApolloCore.Modules.Healing;

/// <summary>
/// Heals a Doomed member to full ahead of every other heal: Doom clears only at 100% HP, which the
/// threshold-gated handlers never aim for. Also covers a heavy priority DoT and a top-off announced by
/// another box. Order: Benediction, Tetragrammaton, then Afflatus Solace, or Cure II when standing still.
/// </summary>
public sealed class DoomTopOffHandler(Func<IBattleChara, bool>? needsTopOff = null) : IHealingHandler
{
    public HealingPriority Priority => HealingPriority.DoomTopOff;
    public string Name => "Doom top-off";

    public void CollectCandidates(IApolloContext context, RotationScheduler scheduler, bool isMoving)
    {
        var player = context.Player;
        var target = HealerPartyHelper.FindMemberNeedingTopOff(
            player, context.PartyHelper.GetAllPartyMembers(player), WHMActions.CureII.Range, needsTopOff);
        if (target is null) return;

        var level = player.Level;
        var ready = context.ActionService;
        var who = target.Name?.TextValue ?? "party member";
        Action<Daedalus.Rotation.Common.IRotationContext> planned(string heal) => _ => context.Debug.PlannedAction = $"{heal} (Doom top-off: {who})";

        // Claim the top-off only with a branch the scheduler will dispatch (toggle on and learned), or no heal goes out.
        bool usable(AbilityBehavior ability) =>
            ability.Toggle?.Invoke(context.Configuration) != false
            && ActionAvailability.MeetsLevelAndLearned(level, ready, ability.Action);

        if (usable(ApolloAbilities.Benediction) && ready.IsActionReady(WHMActions.Benediction.ActionId))
        {
            scheduler.PushOgcd(ApolloAbilities.Benediction, target.GameObjectId, priority: (int)Priority, onDispatched: planned("Benediction"));
            return;
        }

        if (usable(ApolloAbilities.Tetragrammaton) && ready.IsActionReady(WHMActions.Tetragrammaton.ActionId))
        {
            scheduler.PushOgcd(ApolloAbilities.Tetragrammaton, target.GameObjectId, priority: (int)Priority, onDispatched: planned("Tetragrammaton"));
            return;
        }

        if (usable(ApolloAbilities.AfflatusSolace) && context.LilyCount > 0)
            scheduler.PushGcd(ApolloAbilities.AfflatusSolace, target.GameObjectId, priority: (int)Priority, onDispatched: planned("Afflatus Solace"));
        else if (!isMoving)
            scheduler.PushGcd(ActionAvailability.MeetsLevelAndLearned(level, ready, WHMActions.CureII) ? ApolloAbilities.CureII : ApolloAbilities.Cure,
                target.GameObjectId, priority: (int)Priority, onDispatched: planned("Cure"));
    }
}

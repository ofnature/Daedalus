using System;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.AthenaCore.Abilities;
using Daedalus.Rotation.AthenaCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AthenaCore.Modules.Healing;

/// <summary>
/// Heals a Doomed party member to full ahead of every other heal: Doom clears only at 100% HP, which the
/// threshold-gated handlers never aim for. Also covers <see cref="HealerPartyHelper.NeedsPriorityHealing"/>.
/// <para>Lustrate with any Aetherflow, ignoring the reserve; else Physick standing still. Adloquium's shield is not HP and does not clear Doom.</para>
/// </summary>
public sealed class DoomTopOffHandler(Func<IBattleChara, bool>? needsTopOff = null) : IHealingHandler
{
    public int Priority => 1;
    public string Name => "Doom top-off";

    public void CollectCandidates(IAthenaContext context, RotationScheduler scheduler, bool isMoving)
    {
        var player = context.Player;
        var target = HealerPartyHelper.FindMemberNeedingTopOff(
            player, context.PartyHelper.GetAllPartyMembers(player), SCHActions.Physick.Range, needsTopOff);
        if (target is null) return;

        var level = player.Level;
        var who = target.Name?.TextValue ?? "party member";

        if (level >= SCHActions.Lustrate.MinLevel && context.AetherflowService.CurrentStacks > 0
            && context.ActionService.IsActionReady(SCHActions.Lustrate.ActionId))
        {
            scheduler.PushOgcd(AthenaAbilities.Lustrate, target.GameObjectId, priority: Priority,
                onDispatched: _ =>
                {
                    context.AetherflowService.ConsumeStack();
                    context.Debug.PlannedAction = $"Lustrate (Doom top-off: {who})";
                });
            return;
        }

        if (!isMoving && level >= SCHActions.Physick.MinLevel)
            scheduler.PushGcd(AthenaAbilities.Physick, target.GameObjectId, priority: Priority,
                onDispatched: _ => context.Debug.PlannedAction = $"Physick (Doom top-off: {who})");
    }
}

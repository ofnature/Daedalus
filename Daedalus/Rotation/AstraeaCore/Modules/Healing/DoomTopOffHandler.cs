using System;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.AstraeaCore.Abilities;
using Daedalus.Rotation.AstraeaCore.Context;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AstraeaCore.Modules.Healing;

/// <summary>
/// Heals a Doomed party member to full ahead of every other heal: Doom clears only at 100% HP, which the
/// threshold-gated handlers never aim for. Also covers <see cref="HealerPartyHelper.NeedsPriorityHealing"/>.
/// <para>Essential Dignity, else Celestial Intersection; with neither ready, Benefic II standing still or Aspected Benefic on the move.</para>
/// </summary>
public sealed class DoomTopOffHandler(Func<IBattleChara, bool>? needsTopOff = null) : IHealingHandler
{
    public int Priority => 1;
    public string Name => "Doom top-off";

    public bool TryExecute(IAstraeaContext context, bool isMoving) => false;

    public void CollectCandidates(IAstraeaContext context, RotationScheduler scheduler, bool isMoving)
    {
        var player = context.Player;
        var target = HealerPartyHelper.FindMemberNeedingTopOff(
            player, context.PartyHelper.GetAllPartyMembers(player), ASTActions.BeneficII.Range, needsTopOff);
        if (target is null) return;

        var level = player.Level;
        var ready = context.ActionService;
        var who = target.Name?.TextValue ?? "party member";
        Action<Daedalus.Rotation.Common.IRotationContext> planned(string heal) => _ => context.Debug.PlannedAction = $"{heal} (Doom top-off: {who})";

        if (level >= ASTActions.EssentialDignity.MinLevel && ready.IsActionReady(ASTActions.EssentialDignity.ActionId))
        {
            scheduler.PushOgcd(AstraeaAbilities.EssentialDignity, target.GameObjectId, priority: Priority, onDispatched: planned("Essential Dignity"));
            return;
        }

        if (level >= ASTActions.CelestialIntersection.MinLevel && ready.IsActionReady(ASTActions.CelestialIntersection.ActionId))
        {
            scheduler.PushOgcd(AstraeaAbilities.CelestialIntersection, target.GameObjectId, priority: Priority, onDispatched: planned("Celestial Intersection"));
            return;
        }

        if (!isMoving && level >= ASTActions.BeneficII.MinLevel)
            scheduler.PushGcd(AstraeaAbilities.BeneficII, target.GameObjectId, priority: Priority, onDispatched: planned("Benefic II"));
        else if (isMoving && level >= ASTActions.AspectedBenefic.MinLevel)
            scheduler.PushGcd(AstraeaAbilities.AspectedBenefic, target.GameObjectId, priority: Priority, onDispatched: planned("Aspected Benefic"));
    }
}

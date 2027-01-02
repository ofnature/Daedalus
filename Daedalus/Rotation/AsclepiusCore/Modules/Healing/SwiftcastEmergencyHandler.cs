using Daedalus.Data;
using Daedalus.Rotation.AsclepiusCore.Abilities;
using Daedalus.Rotation.AsclepiusCore.Context;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.AsclepiusCore.Modules.Healing;

/// <summary>Pops Swiftcast so the next emergency GCD heal is instant when a party member is critically low.</summary>
public sealed class SwiftcastEmergencyHandler : IHealingHandler
{
    private const int PushPriority = 4;

    public int Priority => 4;
    public string Name => "SwiftcastEmergency";

    public void CollectCandidates(IAsclepiusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.Configuration.Healing.UseSwiftcastForEmergencyHeal) return;

        if (context.HasSwiftcast) { context.Debug.EmergencySwiftcastState = "Active"; return; }

        var player = context.Player;
        if (player.Level < RoleActions.Swiftcast.MinLevel) return;
        if (!context.ActionService.IsActionReady(RoleActions.Swiftcast.ActionId))
        {
            context.Debug.EmergencySwiftcastState = "On CD";
            return;
        }

        var critical = context.Configuration.Healing.GcdEmergencyThreshold;
        var target = context.Configuration.Healing.UseDamageIntakeTriage
            ? context.PartyHelper.FindMostEndangeredPartyMember(
                player, context.DamageIntakeService, 0, context.DamageTrendService, context.ShieldTrackingService)
            : context.PartyHelper.FindLowestHpPartyMember(player);
        if (target == null) { context.Debug.EmergencySwiftcastState = "No target"; return; }

        // Raise owns Swiftcast: without this, emergency heals spend it and a raise that waits for Swiftcast never comes.
        if (context.Configuration.Resurrection.EnableRaise
            && context.PartyHelper.FindDeadPartyMemberNeedingRaise(player) != null)
        {
            context.Debug.EmergencySwiftcastState = "Held (raise pending)";
            return;
        }

        var hpPercent = target.MaxHp > 0 ? (float)target.CurrentHp / target.MaxHp : 1f;
        if (hpPercent > critical)
        {
            context.Debug.EmergencySwiftcastState = $"{hpPercent:P0} > {critical:P0}";
            return;
        }

        scheduler.PushOgcd(AsclepiusAbilities.SwiftcastHeal, player.GameObjectId, priority: PushPriority,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = RoleActions.Swiftcast.Name;
                context.Debug.EmergencySwiftcastState = $"Emergency ({hpPercent:P0})";
            });
    }
}

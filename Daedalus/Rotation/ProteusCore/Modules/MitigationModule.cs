using Daedalus.Config.DPS;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;

namespace Daedalus.Rotation.ProteusCore.Modules;

/// <summary>
/// Tank-role survival: Diamondback (~90% mitigation, 10s, locks all actions) below the configured
/// HP threshold. Deliberately blunt for v1 — a timeline/tankbuster-aware trigger is a later pass.
/// v3.3 adds Cactguard onto the party tank when BossMod forecasts a tankbuster (one designated
/// non-tank caster per fleet).
/// </summary>
public sealed class MitigationModule : IProteusModule
{
    public int Priority => 10;
    public string Name => "Mitigation";

    public bool TryExecute(IProteusContext context, bool isMoving) => false;
    public void UpdateDebugState(IProteusContext context) { }

    /// <summary>Injectable clock so tests can age the Cactguard latch.</summary>
    internal System.Func<System.DateTime> UtcNow = () => System.DateTime.UtcNow;

    /// <summary>Cactguard fires when BMR's tankbuster forecast is inside this lead (buff lasts 6s).</summary>
    private const float CactguardLeadSeconds = 5f;

    /// <summary>One Cactguard per buster window — the forecast keeps reading "soon" while it counts down.</summary>
    private const float CactguardRelatchSeconds = 10f;

    private System.DateTime _cactguardLatchUtc = System.DateTime.MinValue;

    public void CollectCandidates(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.InCombat) { context.Debug.MitigationState = "Not in combat"; return; }
        if (context.HasDiamondback) { context.Debug.MitigationState = "Diamondback (locked)"; return; }
        if (context.HasWaningNocturne) { context.Debug.MitigationState = "Waning Nocturne (locked out)"; return; }

        // Chelonian Gate is up: the only press is its payoff. Diamondback below may still break
        // the gate at low HP — 90% beats 20%.
        if (context.HasChelonianGate)
        {
            context.Debug.MitigationState = "Chelonian Gate (holding for Auspicious Trance)";
            if (context.HasAuspiciousTrance)
            {
                scheduler.PushGcd(ProteusAbilities.DivineCataract, context.Player.GameObjectId, priority: 1,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = Daedalus.Data.BLUActions.DivineCataract.Name;
                        context.Debug.MitigationState = "Divine Cataract";
                    });
            }
        }
        else
        {
            TryPushCactguard(context, scheduler, isMoving);
        }

        if (context.Role != BluRole.Tank && context.Role != BluRole.Solo)
        { context.Debug.MitigationState = "Not tank/solo role"; return; }

        if (!context.HasChelonianGate)
            TryPushTankCooldowns(context, scheduler, isMoving);
        if (!context.Configuration.BlueMage.EnableDiamondback) return;
        if (!context.IsSpellUsable(Daedalus.Data.BLUActions.Diamondback.ActionId))
        {
            context.Debug.MitigationState = "Diamondback not slotted";
            return;
        }
        // 2.0s hardcast: while moving the cast would start-cancel loop at exactly the moment it
        // matters — hold until stationary (movement is AutoDuty/mechanic-driven and brief).
        if (isMoving) { context.Debug.MitigationState = "Diamondback (waiting: moving)"; return; }

        var player = context.Player;
        var hpPercent = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp * 100f : 100f;
        if (hpPercent > context.Configuration.BlueMage.DiamondbackHpPercent)
        {
            context.Debug.MitigationState = $"Monitoring ({hpPercent:F0}% HP)";
            return;
        }
        if (context.CurrentMp < Daedalus.Data.BLUActions.Diamondback.MpCost) return;

        scheduler.PushGcd(ProteusAbilities.Diamondback, player.GameObjectId, priority: 1,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = Daedalus.Data.BLUActions.Diamondback.Name;
                context.Debug.MitigationState = $"Diamondback ({hpPercent:F0}% HP)";
            });
    }

    /// <summary>Dragon Force / Chelonian Gate fire when the forecast buster is this close.</summary>
    private const float BusterLeadSeconds = 5f;

    /// <summary>Chelonian Gate lasts 10s and holds every action — only right in front of the hit.</summary>
    private const float ChelonianGateLeadSeconds = 3.5f;

    /// <summary>Low-HP trigger for Dragon Force / Force Field: this far ABOVE the Diamondback threshold.</summary>
    private const int LowHpMarginPercent = 20;

    /// <summary>A counter buff pays back per hit taken — only with a pack on us.</summary>
    private const int CounterMinEnemies = 3;

    /// <summary>No-cooldown self buffs: the status lands after the cast ends, so one cast per window.</summary>
    private const float CounterRelatchSeconds = 5f;

    private System.DateTime _counterCastUtc = System.DateTime.MinValue;

    /// <summary>
    /// Spellbook wave (2026-12-06), tank / solo role: Dragon Force and Chelonian Gate into a
    /// forecast tankbuster, Dragon Force and Force Field at low HP, and a counter buff
    /// (Schiltron, else Ice Spikes) while a pack is on us. All 2.0s casts.
    /// </summary>
    private void TryPushTankCooldowns(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (isMoving) return;

        var cfg = context.Configuration.BlueMage;
        var player = context.Player;
        var hpPercent = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp * 100f : 100f;
        var lowHp = hpPercent <= cfg.DiamondbackHpPercent + LowHpMarginPercent;
        var busterIn = Daedalus.Services.Blu.BluCoordinationState.NextTankbusterInSeconds;
        var busterSoon = busterIn > 0f && busterIn <= BusterLeadSeconds;

        if (cfg.EnableDragonForce
            && (busterSoon || lowHp)
            && context.IsSpellUsable(Daedalus.Data.BLUActions.DragonForce.ActionId)
            && context.ActionService.GetCooldownRemaining(Daedalus.Data.BLUActions.DragonForce.ActionId) <= 0f
            && !Daedalus.Rotation.Common.Helpers.BaseStatusHelper.HasStatus(
                player, Daedalus.Data.BLUActions.StatusIds.DragonForce))
        {
            var reason = busterSoon ? $"buster in {busterIn:F1}s" : $"{hpPercent:F0}% HP";
            scheduler.PushGcd(ProteusAbilities.DragonForce, player.GameObjectId, priority: 2,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = Daedalus.Data.BLUActions.DragonForce.Name;
                    context.Debug.MitigationState = $"Dragon Force ({reason})";
                });
        }

        // Chelonian Gate — tank role only, and only into a forecast hit: it holds the whole
        // rotation for up to 10s, paid back by 20% mitigation and Divine Cataract.
        if (cfg.EnableChelonianGate
            && context.Role == BluRole.Tank
            && busterIn > 0f && busterIn <= ChelonianGateLeadSeconds
            && context.IsSpellUsable(Daedalus.Data.BLUActions.ChelonianGate.ActionId)
            && context.ActionService.GetCooldownRemaining(Daedalus.Data.BLUActions.ChelonianGate.ActionId) <= 0f)
        {
            scheduler.PushGcd(ProteusAbilities.ChelonianGate, player.GameObjectId, priority: 3,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = Daedalus.Data.BLUActions.ChelonianGate.Name;
                    context.Debug.MitigationState = $"Chelonian Gate (buster in {busterIn:F1}s)";
                });
        }

        if (cfg.EnableForceField
            && lowHp
            && context.IsSpellUsable(Daedalus.Data.BLUActions.ForceField.ActionId)
            && context.ActionService.GetCooldownRemaining(Daedalus.Data.BLUActions.ForceField.ActionId) <= 0f)
        {
            scheduler.PushGcd(ProteusAbilities.ForceField, player.GameObjectId, priority: 3,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = Daedalus.Data.BLUActions.ForceField.Name;
                    context.Debug.MitigationState = $"Force Field ({hpPercent:F0}% HP)";
                });
        }

        // Counter buff: Schiltron (50p per physical hit, 100p with the tank mimicry) over Ice
        // Spikes (40p). The three counters do not stack, and Veil of the Whorl is the oGCD one.
        if (cfg.EnableCounterSpells
            && (UtcNow() - _counterCastUtc).TotalSeconds >= CounterRelatchSeconds
            && !Daedalus.Rotation.Common.Helpers.BaseStatusHelper.HasStatus(player, Daedalus.Data.BLUActions.StatusIds.Schiltron)
            && !Daedalus.Rotation.Common.Helpers.BaseStatusHelper.HasStatus(player, Daedalus.Data.BLUActions.StatusIds.IceSpikes)
            && !Daedalus.Rotation.Common.Helpers.BaseStatusHelper.HasStatus(player, Daedalus.Data.BLUActions.StatusIds.VeilOfTheWhorl)
            && context.TargetingService.CountEnemiesInRange(6f, player) >= CounterMinEnemies)
        {
            var counter = context.IsSpellUsable(Daedalus.Data.BLUActions.Schiltron.ActionId)
                ? ProteusAbilities.Schiltron
                : context.IsSpellUsable(Daedalus.Data.BLUActions.IceSpikes.ActionId)
                    ? ProteusAbilities.IceSpikes
                    : null;
            if (counter != null)
            {
                scheduler.PushGcd(counter, player.GameObjectId, priority: 7,
                    onDispatched: _ =>
                    {
                        _counterCastUtc = UtcNow();
                        context.Debug.PlannedAction = counter.Action.Name;
                        context.Debug.MitigationState = $"{counter.Action.Name} (counter)";
                    });
            }
        }
    }

    /// <summary>
    /// v3.3: Cactguard (5% DR, 15% when the caster carries tank mimicry) onto the party tank when
    /// BossMod forecasts a tankbuster. ONE designated non-tank per fleet (capability election);
    /// a lone BLU in a mixed party self-designates. Deliberately NOT MechanicCastGate-gated —
    /// the forecast that opens this push is the same mechanic the gate would block on.
    /// </summary>
    private void TryPushCactguard(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        var cfg = context.Configuration.BlueMage;
        if (!cfg.EnableCactguard) return;
        if (context.Role == BluRole.Tank) return; // the tank is the TARGET, never the caster
        if (Daedalus.Services.Blu.BluCoordinationState.CoordinationActive
            && !Daedalus.Services.Blu.BluCoordinationState.IsCactguardOwner)
            return;
        if (!context.IsSpellUsable(Daedalus.Data.BLUActions.Cactguard.ActionId)) return;

        var busterIn = Daedalus.Services.Blu.BluCoordinationState.NextTankbusterInSeconds;
        if (busterIn <= 0f || busterIn > CactguardLeadSeconds) return;
        if (isMoving) return; // 1.0s cast

        var now = UtcNow();
        if ((now - _cactguardLatchUtc).TotalSeconds < CactguardRelatchSeconds) return;

        var player = context.Player;
        Dalamud.Game.ClientState.Objects.Types.IBattleChara? tank = null;
        foreach (var member in context.PartyHelper.GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId) continue;
            if (member.CurrentHp == 0) continue;
            // A real tank job, or the tank-mimic BLU in an all-BLU party (status 2124).
            var jobId = Daedalus.Rotation.Common.Helpers.TrustPartyRoleHelper.ResolveJobId(member, context.PartyList);
            var isTank = Daedalus.Data.JobRegistry.IsTank(jobId)
                         || Daedalus.Rotation.Common.Helpers.BaseStatusHelper.HasStatus(
                             member, Daedalus.Data.BLUActions.StatusIds.AethericMimicryTank);
            if (!isTank) continue;
            if (System.Numerics.Vector3.Distance(player.Position, member.Position)
                > Daedalus.Data.BLUActions.Cactguard.Range) continue;
            tank = member;
            break;
        }
        if (tank == null) return;

        var capturedTank = tank;
        var capturedBusterIn = busterIn;
        scheduler.PushGcd(ProteusAbilities.Cactguard, tank.GameObjectId, priority: 2,
            onDispatched: _ =>
            {
                _cactguardLatchUtc = UtcNow();
                context.Debug.PlannedAction = Daedalus.Data.BLUActions.Cactguard.Name;
                context.Debug.MitigationState =
                    $"Cactguard → {capturedTank.Name?.TextValue ?? "tank"} (buster in {capturedBusterIn:F1}s)";
            });
    }
}

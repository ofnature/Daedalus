using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using Daedalus.Config;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.PersephoneCore.Abilities;
using Daedalus.Rotation.PersephoneCore.Context;
using Daedalus.Services;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;

namespace Daedalus.Rotation.PersephoneCore.Modules;

public sealed class DamageModule : IPersephoneModule
{
    public int Priority => 30;
    public string Name => "Damage";

    private readonly IBurstWindowService? _burstWindowService;
    private readonly ISmartAoEService? _smartAoEService;

    public DamageModule(IBurstWindowService? burstWindowService = null, ISmartAoEService? smartAoEService = null)
    {
        _burstWindowService = burstWindowService;
        _smartAoEService = smartAoEService;
    }

    public bool TryExecute(IPersephoneContext context, bool isMoving) => false;

    public void UpdateDebugState(IPersephoneContext context) { }

    public unsafe void CollectCandidates(IPersephoneContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.InCombat)
        {
            context.Debug.DamageState = "Not in combat";
            return;
        }
        if (context.TargetingService.IsDamageTargetingPaused())
        {
            context.Debug.DamageState = "Paused (no target)";
            return;
        }
        if (context.Configuration.Targeting.SuppressDamageOnForcedMovement
            && PlayerSafetyHelper.IsForcedMovementActive(context.Player))
        {
            context.Debug.DamageState = "Paused (forced movement)";
            return;
        }

        var player = context.Player;
        var target = context.TargetingService.FindEnemy(
            context.Configuration.Targeting.EnemyStrategy,
            FFXIVConstants.CasterTargetingRange,
            player);
        if (target == null)
        {
            context.Debug.DamageState = "No target";
            return;
        }

        if (!context.HasPetSummoned)
        {
            TryPushSummonCarbuncle(context, scheduler);
            return;
        }

        var aoeEnabled = context.Configuration.Summoner.EnableAoERotation;
        var aoeThreshold = context.Configuration.Summoner.AoEMinTargets;
        var pack = EnemyPackDebugHelper.Count(context.TargetingService, 5f, player);
        EnemyPackDebugHelper.Apply(context.Debug, pack);
        var enemyCount = aoeEnabled ? pack.AoeRange : 0;
        var useAoe = aoeEnabled && pack.AoeRange >= aoeThreshold;

        TryPushAddle(context, scheduler, target);

        if (context.IsDemiSummonActive)
            TryPushDemiSummonGcdChain(context, scheduler, target, useAoe);

        if (context.IsIfritAttuned || context.IsTitanAttuned || context.IsGarudaAttuned)
            TryPushAttunementGcd(context, scheduler, target, useAoe, isMoving);

        TryPushPrimalFavor(context, scheduler, target, isMoving);

        if (context.PrimalsAvailable > 0 && !context.IsDemiSummonActive)
            TryPushSummonPrimal(context, scheduler, target);

        if (!context.IsDemiSummonActive && context.AttunementStacks == 0
            && context.PrimalsAvailable == 0)
        {
            FireSummonDemiRaw(context, target);
        }

        if (!context.IsDemiSummonActive && context.HasFurtherRuin)
            TryPushRuin4(context, scheduler, target);

        TryPushFiller(context, scheduler, target, useAoe, isMoving);
    }

    private void TryPushAddle(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target)
    {
        var player = context.Player;
        if (player.Level < RoleActions.Addle.MinLevel) return;
        if (!context.ActionService.IsActionReady(RoleActions.Addle.ActionId)) return;

        var partyCoord = context.PartyCoordinationService;
        var coordConfig = context.Configuration.PartyCoordination;
        if (coordConfig.EnableCooldownCoordination &&
            partyCoord?.WasActionUsedByOther(RoleActions.Addle.ActionId, 15f) == true)
        {
            return;
        }

        scheduler.PushOgcd(PersephoneAbilities.Addle, target.GameObjectId, priority: 7,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = RoleActions.Addle.Name;
                partyCoord?.OnCooldownUsed(RoleActions.Addle.ActionId, 90_000);
            });
    }

    private void TryPushSummonCarbuncle(IPersephoneContext context, RotationScheduler scheduler)
    {
        if (context.Player.Level < SMNActions.SummonCarbuncle.MinLevel) return;
        var castTime = context.HasInstantCast ? 0f : SMNActions.SummonCarbuncle.CastTime;
        if (MechanicCastGate.ShouldBlock(context, castTime))
        {
            context.Debug.DamageState = MechanicCastGate.FormatBlockedState(context);
            return;
        }
        scheduler.PushGcd(PersephoneAbilities.SummonCarbuncle, context.Player.GameObjectId, priority: 1,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = SMNActions.SummonCarbuncle.Name;
                context.Debug.DamageState = "Summon Carbuncle";
            });
    }

    private void TryPushDemiSummonGcdChain(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target, bool useAoe)
    {
        if (context.IsBahamutActive && !context.Configuration.Summoner.EnableBahamut) return;
        if (context.IsPhoenixActive && !context.Configuration.Summoner.EnablePhoenix) return;
        if (context.IsSolarBahamutActive && !context.Configuration.Summoner.EnableSolarBahamut) return;

        // RSR's demi fallback order; the scheduler dispatches the first one the game accepts.
        var chain = useAoe
            ? new[]
            {
                PersephoneAbilities.BrandOfPurgatory,
                PersephoneAbilities.UmbralFlare,
                PersephoneAbilities.AstralFlare,
            }
            : new[]
            {
                PersephoneAbilities.FountainOfFire,
                PersephoneAbilities.UmbralImpulse,
                PersephoneAbilities.AstralImpulse,
            };

        var priority = 2;
        foreach (var ability in chain)
        {
            var demiGcd = ability.Action;
            scheduler.PushGcd(ability, target.GameObjectId, priority: priority++,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = demiGcd.Name;
                    context.Debug.DamageState = $"{demiGcd.Name} (Demi phase)";

                    if (context.TrainingService?.IsTrainingEnabled == true)
                    {
                        var demiType = context.IsBahamutActive ? "Bahamut"
                            : context.IsPhoenixActive ? "Phoenix"
                            : "Solar Bahamut";
                        TrainingHelper.Decision(context.TrainingService)
                            .Action(demiGcd.ActionId, demiGcd.Name)
                            .AsSummon(demiType).Target(target.Name?.TextValue)
                            .Reason($"{demiGcd.Name} during {demiType} phase",
                                $"During {demiType} phase, your normal GCDs are replaced with powerful summon-specific attacks.")
                            .Factors($"{demiType} active", $"Timer: {context.DemiSummonTimer:F1}s")
                            .Alternatives("None - always use demi GCDs")
                            .Tip($"Maximize GCDs during {demiType} phase.")
                            .Concept(SmnConcepts.DemiPhases)
                            .Record();
                        context.TrainingService.RecordConceptApplication(
                            SmnConcepts.DemiPhases, true, "Demi-summon GCD used");
                    }
                });
        }
    }

    private void TryPushAttunementGcd(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target, bool useAoe, bool isMoving)
    {
        if (!context.Configuration.Summoner.EnablePrimalAbilities) return;
        var player = context.Player;

        var action = SMNActions.GetGemshinAction(context.CurrentAttunement, useAoe);
        if (action == null) return;

        if (context.IsIfritAttuned && isMoving && !context.HasInstantCast && !context.CanSlidecast)
        {
            if (context.SwiftcastReady)
            {
                scheduler.PushOgcd(PersephoneAbilities.Swiftcast, player.GameObjectId, priority: 7,
                    onDispatched: _ => context.Debug.DamageState = "Swiftcast for Ruby");
            }
            return;
        }

        var castTime = context.HasInstantCast ? 0f : action.CastTime;
        if (MechanicCastGate.ShouldBlock(context, castTime))
        {
            context.Debug.DamageState = MechanicCastGate.FormatBlockedState(context);
            return;
        }

        var ability = action.ActionId switch
        {
            var id when id == SMNActions.RubyRite.ActionId => PersephoneAbilities.RubyRite,
            var id when id == SMNActions.RubyCatastrophe.ActionId => PersephoneAbilities.RubyCatastrophe,
            var id when id == SMNActions.TopazRite.ActionId => PersephoneAbilities.TopazRite,
            var id when id == SMNActions.TopazCatastrophe.ActionId => PersephoneAbilities.TopazCatastrophe,
            var id when id == SMNActions.EmeraldRite.ActionId => PersephoneAbilities.EmeraldRite,
            var id when id == SMNActions.EmeraldCatastrophe.ActionId => PersephoneAbilities.EmeraldCatastrophe,
            _ => PersephoneAbilities.RubyRite,
        };

        scheduler.PushGcd(ability, target.GameObjectId, priority: 3,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = action.Name;
                context.Debug.DamageState = $"{action.Name} ({context.Debug.AttunementName} {context.AttunementStacks - 1})";

                if (context.TrainingService?.IsTrainingEnabled == true)
                {
                    var primalType = context.IsIfritAttuned ? "Ifrit" : context.IsTitanAttuned ? "Titan" : "Garuda";
                    TrainingHelper.Decision(context.TrainingService)
                        .Action(action.ActionId, action.Name)
                        .AsCasterDamage().Target(target.Name?.TextValue)
                        .Reason($"{action.Name} - {primalType} attunement",
                            "Gemshine attacks consume attunement stacks.")
                        .Factors($"{primalType} attuned", $"Stacks: {context.AttunementStacks}")
                        .Alternatives("None - spend all attunement stacks")
                        .Tip($"Use all {primalType} attunement stacks before next primal.")
                        .Concept(SmnConcepts.AttunementSystem)
                        .Record();
                    context.TrainingService.RecordConceptApplication(SmnConcepts.AttunementSystem, true, "Attunement stack spent");
                }
            });
    }

    private void TryPushPrimalFavor(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target, bool isMoving)
    {
        if (!context.Configuration.Summoner.EnablePrimalAbilities) return;
        var player = context.Player;
        var level = player.Level;

        // Crimson Strike (Ready is status 4403) is melee range, so it is pushed only in reach. It goes
        // ahead of the gemshine GCDs: right after the Cyclone dash is the one GCD sure to be in melee.
        if (context.HasCrimsonStrikeReady && level >= SMNActions.CrimsonStrike.MinLevel
            && TankTargetingHelper.IsWithinMeleeReach(player, target))
        {
            scheduler.PushGcd(PersephoneAbilities.CrimsonStrike, target.GameObjectId, priority: 2,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = SMNActions.CrimsonStrike.Name;
                    context.Debug.DamageState = "Crimson Strike (Cyclone follow-up)";
                });
        }

        if (context.HasIfritsFavor && level >= SMNActions.CrimsonCyclone.MinLevel)
        {
            scheduler.PushGcd(PersephoneAbilities.CrimsonCyclone, target.GameObjectId, priority: 4,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = SMNActions.CrimsonCyclone.Name;
                    context.Debug.DamageState = "Crimson Cyclone (gap closer)";
                });
        }

        if (context.HasGarudasFavor && level >= SMNActions.Slipstream.MinLevel)
        {
            if (isMoving && !context.HasInstantCast && !context.CanSlidecast)
            {
                if (context.SwiftcastReady)
                {
                    scheduler.PushOgcd(PersephoneAbilities.Swiftcast, player.GameObjectId, priority: 7,
                        onDispatched: _ => context.Debug.DamageState = "Swiftcast for Slipstream");
                }
                return;
            }

            var castTime = context.HasInstantCast ? 0f : SMNActions.Slipstream.CastTime;
            if (MechanicCastGate.ShouldBlock(context, castTime))
            {
                context.Debug.DamageState = MechanicCastGate.FormatBlockedState(context);
                return;
            }

            scheduler.PushGcd(PersephoneAbilities.Slipstream, target.GameObjectId, priority: 4,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = SMNActions.Slipstream.Name;
                    context.Debug.DamageState = "Slipstream";
                });
        }
    }

    private void TryPushSummonPrimal(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target)
    {
        var player = context.Player;
        var level = player.Level;
        if (context.IsDemiSummonActive || context.AttunementStacks > 0) return;

        var isMoving = context.IsMoving;
        var cfg = context.Configuration.Summoner;

        // Garuda first while moving: its attunement GCDs are all instant.
        if (cfg.AdaptOrderForMovement && isMoving)
        {
            if (cfg.EnableGaruda && context.CanSummonGaruda && level >= SMNActions.SummonGaruda.MinLevel)
            {
                scheduler.PushGcd(PersephoneAbilities.SummonGaruda, target.GameObjectId, priority: 5,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = "Summon Garuda";
                        context.Debug.DamageState = "Summon Garuda (movement priority)";
                    });
                return;
            }
        }

        switch (cfg.PrimalSummonOrder)
        {
            case PrimalOrder.TitanIfritGaruda:
                if (TryPushPrimalInOrder(context, scheduler, target, level,
                    (cfg.EnableTitan, context.CanSummonTitan, SMNActions.SummonTitan.MinLevel, PersephoneAbilities.SummonTitan, "Summon Titan"),
                    (cfg.EnableIfrit, context.CanSummonIfrit, SMNActions.SummonIfrit.MinLevel, PersephoneAbilities.SummonIfrit, "Summon Ifrit"),
                    (cfg.EnableGaruda, context.CanSummonGaruda, SMNActions.SummonGaruda.MinLevel, PersephoneAbilities.SummonGaruda, "Summon Garuda")))
                    return;
                break;
            case PrimalOrder.GarudaTitanIfrit:
                if (TryPushPrimalInOrder(context, scheduler, target, level,
                    (cfg.EnableGaruda, context.CanSummonGaruda, SMNActions.SummonGaruda.MinLevel, PersephoneAbilities.SummonGaruda, "Summon Garuda"),
                    (cfg.EnableTitan, context.CanSummonTitan, SMNActions.SummonTitan.MinLevel, PersephoneAbilities.SummonTitan, "Summon Titan"),
                    (cfg.EnableIfrit, context.CanSummonIfrit, SMNActions.SummonIfrit.MinLevel, PersephoneAbilities.SummonIfrit, "Summon Ifrit")))
                    return;
                break;
            case PrimalOrder.IfritGarudaTitan:
                if (TryPushPrimalInOrder(context, scheduler, target, level,
                    (cfg.EnableIfrit, context.CanSummonIfrit, SMNActions.SummonIfrit.MinLevel, PersephoneAbilities.SummonIfrit, "Summon Ifrit"),
                    (cfg.EnableGaruda, context.CanSummonGaruda, SMNActions.SummonGaruda.MinLevel, PersephoneAbilities.SummonGaruda, "Summon Garuda"),
                    (cfg.EnableTitan, context.CanSummonTitan, SMNActions.SummonTitan.MinLevel, PersephoneAbilities.SummonTitan, "Summon Titan")))
                    return;
                break;
        }
    }

    private bool TryPushPrimalInOrder(
        IPersephoneContext context, RotationScheduler scheduler, IBattleChara target, byte level,
        (bool enabled, bool canSummon, byte minLevel, AbilityBehavior ability, string name) first,
        (bool enabled, bool canSummon, byte minLevel, AbilityBehavior ability, string name) second,
        (bool enabled, bool canSummon, byte minLevel, AbilityBehavior ability, string name) third)
    {
        foreach (var primal in new[] { first, second, third })
        {
            if (!primal.enabled || !primal.canSummon || level < primal.minLevel) continue;
            var name = primal.name;
            var ability = primal.ability;
            scheduler.PushGcd(ability, target.GameObjectId, priority: 5,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = name;
                    context.Debug.DamageState = name;
                });
            return true;
        }
        return false;
    }

    /// <summary>
    /// Aethercharge (Bahamut, Phoenix or Solar Bahamut) goes straight to UseAction, outside the scheduler:
    /// it needs the adjusted action id at dispatch, which the ReplacementBaseId path does not give.
    /// </summary>
    private unsafe void FireSummonDemiRaw(IPersephoneContext context, IBattleChara target)
    {
        var player = context.Player;
        if (player.Level < SMNActions.Aethercharge.MinLevel) return;
        if (!context.Configuration.Summoner.UseDemiDuringBurst && context.HasSearingLight) return;
        if (IsPrimalSummonPetArrivalGap(context)) return;

        var actionManager = SafeGameAccess.GetActionManager(null);
        if (actionManager == null) return;

        var baseId = SMNActions.Aethercharge.ActionId;
        var adjustedId = actionManager->GetAdjustedActionId(baseId);
        var status = actionManager->GetActionStatus(ActionType.Action, adjustedId);
        if (status != 0) return;

        if (!context.CanExecuteGcd) return;

        var result = actionManager->UseAction(ActionType.Action, adjustedId, target.GameObjectId);
        if (result)
        {
            context.Debug.DamageState = "Demi-Summon";
        }
    }

    /// <summary>
    /// True while the last GCD was a primal summon. For 1-3s after one, until the pet lands, the gauge shows
    /// no attunement and no primals ready, which would let the demi fire inside the primal window.
    /// </summary>
    internal static bool IsPrimalSummonPetArrivalGap(IPersephoneContext context)
        => context.ActionService.WasLastGcd(SMNActions.SummonIfrit.ActionId)
        || context.ActionService.WasLastGcd(SMNActions.SummonTitan.ActionId)
        || context.ActionService.WasLastGcd(SMNActions.SummonGaruda.ActionId);

    private void TryPushRuin4(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target)
    {
        if (!context.Configuration.Summoner.EnableRuinIV) return;
        var player = context.Player;
        if (player.Level < SMNActions.Ruin4.MinLevel) return;
        if (!context.HasFurtherRuin) return;
        if (context.IsDemiSummonActive) return;

        bool expiring = context.FurtherRuinRemaining < 5f;
        bool filler = !context.IsDemiSummonActive && context.PrimalsAvailable == 0 && context.AttunementStacks == 0;
        if (!expiring && !filler) return;

        scheduler.PushGcd(PersephoneAbilities.Ruin4, target.GameObjectId, priority: 6,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = SMNActions.Ruin4.Name;
                context.Debug.DamageState = expiring ? $"Ruin IV (expiring: {context.FurtherRuinRemaining:F1}s)" : "Ruin IV (filler)";
            });
    }

    private void TryPushFiller(IPersephoneContext context, RotationScheduler scheduler, IBattleChara target, bool useAoe, bool isMoving)
    {
        if (!context.Configuration.Summoner.EnableRuin) return;
        var player = context.Player;
        var level = player.Level;

        if (isMoving && !context.HasInstantCast && !context.CanSlidecast)
        {
            if (context.HasFurtherRuin && level >= SMNActions.Ruin4.MinLevel)
            {
                scheduler.PushGcd(PersephoneAbilities.Ruin4, target.GameObjectId, priority: 7,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = SMNActions.Ruin4.Name;
                        context.Debug.DamageState = "Ruin IV (movement)";
                    });
                return;
            }

            // Nothing else is instant here (Ruin II has a cast too); the cast-gated filler below waits.
        }

        var action = useAoe ? SMNActions.GetAoeSpell(level, context.ActionService) : SMNActions.GetRuinSpell(level, context.ActionService);
        var ability = action.ActionId switch
        {
            var id when id == SMNActions.Ruin3.ActionId => PersephoneAbilities.Ruin3,
            var id when id == SMNActions.Ruin.ActionId => PersephoneAbilities.Ruin,
            var id when id == SMNActions.TriDisaster.ActionId => PersephoneAbilities.TriDisaster,
            var id when id == SMNActions.Outburst.ActionId => PersephoneAbilities.Outburst,
            _ => PersephoneAbilities.Ruin3,
        };

        var castTime = context.HasInstantCast ? 0f : action.CastTime;
        if (MechanicCastGate.ShouldBlock(context, castTime))
        {
            context.Debug.DamageState = MechanicCastGate.FormatBlockedState(context);
            return;
        }

        scheduler.PushGcd(ability, target.GameObjectId, priority: 9,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = action.Name;
                context.Debug.DamageState = action.Name;
            });
    }
}

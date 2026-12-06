using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;
using Daedalus.Rotation.ProteusCore.Helpers;

namespace Daedalus.Rotation.ProteusCore.Modules;

/// <summary>
/// Spellbook wave (2026-12-06): the rest of the Blue Mage spellbook. Everything here is gated on
/// the spell being learned AND slotted, so a loadout that slots none of it plays exactly as before.
///
/// GCDs: Flying Sardine interrupt → Off-guard / Peculiar Light → Whistle → Tingle → Triple Trident
/// (every other PHYSICAL spell held in between — they would eat the buffs) → 1000 Needles →
/// Revenge Blast → Conviction Marcato under Winged Redemption → Winged Reprobation chain →
/// Magic Hammer / Candy Cane → Devour → Blood Drain / Divination Rune at low MP → Wild Rage →
/// the filler ladder (best plain damage spell for the enemies in reach).
///
/// oGCDs: Being Mortal, Sea Shanty, Shock Strike / Mountain Buster, J Kick / Quasar, Nightbloom,
/// Eruption, Veil of the Whorl, and Phantom Flurry last — its 5s channel holds everything else.
/// </summary>
public sealed partial class DamageModule
{
    /// <summary>Jumps (J Kick, Flying Frenzy) only from this close — the leap is not hazard-checked.</summary>
    internal const float JumpMaxYalms = 8f;

    /// <summary>Start Whistle this long before Triple Trident comes off cooldown.</summary>
    private const float PhysicalBurstLeadSeconds = 5f;

    /// <summary>1000 Needles is a 6s cast: not worth it on something a filler or two would finish.</summary>
    internal const uint ThousandNeedlesMinTargetHp = 400;

    /// <summary>Press the Phantom Flurry finisher once the channel has this little left.</summary>
    private const float PhantomFlurryFinisherWindowSeconds = 1.0f;

    /// <summary>Inside a Moon Flute window Phantom Flurry goes last, so its ticks run through Waning.</summary>
    private const float PhantomFlurryWaxingTailSeconds = 3f;

    /// <summary>A +5% debuff costs a GCD: only worth it with this many of us hitting the target.</summary>
    private const int OffGuardMinPartySize = 4;

    /// <summary>Off-guard / Phantom Flurry are wasted on something about to die.</summary>
    private const float ShortFightTtkSeconds = 12f;

    /// <summary>
    /// A ladder spell replaces the usual filler only when it is worth this much more. Sonic Boom's
    /// 1s cast leaves the weave window a 2s cast does not, so a 220-potency spell is not an upgrade
    /// on its 210 — a real AoE or a much bigger hit is.
    /// </summary>
    internal const float FillerUpgradeMargin = 1.10f;

    /// <summary>
    /// A Triple Trident is being set up (Whistle and/or Tingle armed): every other PHYSICAL spell
    /// must wait this frame, GCD and oGCD alike. Reset at the top of each GCD pass.
    /// </summary>
    private bool _holdPhysical;

    private static float SelfHpPercent(IPlayerCharacter player)
        => player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp * 100f : 100f;

    private static bool OffCooldown(IProteusContext context, uint actionId)
        => context.ActionService.GetCooldownRemaining(actionId) <= 0f;

    /// <summary>Dragon Force (tank) and Angel's Snack (healer) share Matra Magic's recast — keep it for them.</summary>
    private static bool MatraRecastReserved(IProteusContext context, BlueMageConfig cfg)
        => (context.Role == BluRole.Tank && cfg.EnableDragonForce
                && context.IsSpellUsable(BLUActions.DragonForce.ActionId))
           || (context.Role == BluRole.Healer && cfg.EnableAngelsSnack
                && context.IsSpellUsable(BLUActions.AngelsSnack.ActionId));

    // ── Phantom Flurry channel ──────────────────────────────────────────────

    /// <summary>
    /// While Phantom Flurry channels, ANY other action ends it. Returns true when the module must
    /// push nothing else this frame; the only legal press is the finisher at the very end.
    /// </summary>
    private bool TryHandlePhantomFlurryChannel(IProteusContext context, RotationScheduler scheduler)
    {
        if (!context.HasPhantomFlurry) return false;

        var player = context.Player;
        var remaining = context.PhantomFlurryRemaining;
        if (remaining <= PhantomFlurryFinisherWindowSeconds)
        {
            scheduler.PushOgcd(ProteusAbilities.PhantomFlurryFinisher, player.GameObjectId, priority: 1,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.PhantomFlurryFinisher.Name;
                    context.Debug.DamageState = "Phantom Flurry (finisher)";
                });
        }

        context.Debug.DamageState = $"Phantom Flurry (channeling, {remaining:F1}s left)";
        return true;
    }

    // ── Moon Flute pieces ───────────────────────────────────────────────────

    /// <summary>The spellbook wave's big cooldowns the Flute should wait for (slotted ones only).</summary>
    private static void AddSpellbookFlutePieces(
        IProteusContext context, BlueMageConfig cfg, Action<uint, bool, Func<bool>> piece)
    {
        piece(BLUActions.BeingMortal.ActionId, cfg.EnableOffensiveOgcds,
            () => OffCooldown(context, BLUActions.BeingMortal.ActionId));
        piece(BLUActions.SeaShanty.ActionId, cfg.EnableOffensiveOgcds,
            () => OffCooldown(context, BLUActions.SeaShanty.ActionId));
        piece(BLUActions.Nightbloom.ActionId, cfg.EnableOffensiveOgcds,
            () => OffCooldown(context, BLUActions.Nightbloom.ActionId));
        piece(BLUActions.TripleTrident.ActionId, cfg.EnablePhysicalBurst,
            () => OffCooldown(context, BLUActions.TripleTrident.ActionId));
        piece(BLUActions.PhantomFlurry.ActionId, cfg.EnablePhantomFlurry,
            () => OffCooldown(context, BLUActions.PhantomFlurry.ActionId));
    }

    // ── Freeze→shatter gather ───────────────────────────────────────────────

    /// <summary>
    /// Hydro Pull draws a spread pack onto us so the 6y freeze can catch it: fires when the
    /// 15y ring holds enough enemies for the combo but the 6y ring does not yet.
    /// </summary>
    private void TryPushHydroPullGather(
        IProteusContext context, RotationScheduler scheduler, BlueMageConfig cfg, int packCount, bool isMoving)
    {
        if (packCount >= cfg.UltravibrationMinTargets) return; // already stacked
        if (isMoving) return;
        if (!context.IsSpellUsable(BLUActions.HydroPull.ActionId)) return;
        if (MechanicCastGate.ShouldBlock(context, BLUActions.HydroPull.CastTime)) return;

        var player = context.Player;
        var reachable = context.TargetingService.CountEnemiesInRange(BLUActions.HydroPull.Radius, player);
        if (reachable < cfg.UltravibrationMinTargets) return;

        scheduler.PushGcd(ProteusAbilities.HydroPull, player.GameObjectId, priority: 6,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = BLUActions.HydroPull.Name;
                context.Debug.DamageState = $"Hydro Pull (gathering {reachable} for the freeze)";
            });
    }

    // ── GCDs ────────────────────────────────────────────────────────────────

    private void PushSpellbookGcds(
        IProteusContext context, RotationScheduler scheduler,
        IPlayerCharacter player, IBattleNpc target, BlueMageConfig cfg,
        bool isMoving, float targetDistance, bool facingTarget)
    {
        var ttk = _packTtk.EstimateTtkSeconds();
        var shortFight = ttk is { } t && t < ShortFightTtkSeconds;
        var selfHp = SelfHpPercent(player);

        // Flying Sardine — the interrupt. Instant, so it works on the move.
        if (cfg.EnableSardineInterrupt
            && target.IsCasting && target.IsCastInterruptible && target.CurrentCastTime >= 0.4f
            && targetDistance <= BLUActions.FlyingSardine.Range
            && context.IsSpellUsable(BLUActions.FlyingSardine.ActionId))
        {
            scheduler.PushGcd(ProteusAbilities.FlyingSardine, target.GameObjectId, priority: 5,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.FlyingSardine.Name;
                    context.Debug.DamageState = "Flying Sardine (interrupt)";
                });
        }

        PushDamageTakenDebuff(context, scheduler, player, target, cfg, isMoving, targetDistance, shortFight);
        PushPhysicalBurst(context, scheduler, player, target, cfg, isMoving, targetDistance);

        // 1000 Needles — a FIXED 1,000 damage split between everything within 4y of us. Only
        // when our target's share kills it, and only on a healthy enemy: a 6s cast to finish
        // something a filler would have finished is a loss.
        if (cfg.EnableThousandNeedles
            && !isMoving
            && targetDistance <= BLUActions.ThousandNeedles.Radius
            && context.IsSpellUsable(BLUActions.ThousandNeedles.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.ThousandNeedles.CastTime))
        {
            var sharing = Math.Max(1, context.TargetingService.CountEnemiesInRange(BLUActions.ThousandNeedles.Radius, player));
            var share = 1000u / (uint)sharing;
            if (target.CurrentHp <= share
                && target.CurrentHp >= ThousandNeedlesMinTargetHp
                && target.CurrentHp * 2 >= target.MaxHp)
            {
                scheduler.PushGcd(ProteusAbilities.ThousandNeedles, player.GameObjectId, priority: 11,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.ThousandNeedles.Name;
                        context.Debug.DamageState = $"1000 Needles ({share} each on {sharing})";
                    });
            }
        }

        // Revenge Blast — 500p while we are below 20% HP (50p otherwise: never as a filler).
        if (cfg.EnableSpellbookFillers
            && selfHp < 20f
            && !isMoving && !_holdPhysical
            && targetDistance <= BLUActions.RevengeBlast.Range
            && context.IsSpellUsable(BLUActions.RevengeBlast.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.RevengeBlast.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.RevengeBlast, target.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.RevengeBlast.Name;
                    context.Debug.DamageState = "Revenge Blast (below 20% HP)";
                });
        }

        // Conviction Marcato at 440p while Winged Redemption (10s) lasts.
        if (cfg.EnableWingedReprobation
            && context.HasWingedRedemption
            && !isMoving
            && targetDistance <= BLUActions.ConvictionMarcato.Range
            && context.IsSpellUsable(BLUActions.ConvictionMarcato.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.ConvictionMarcato.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.ConvictionMarcatoRedeemed, target.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.ConvictionMarcato.Name;
                    context.Debug.DamageState = "Conviction Marcato (Winged Redemption)";
                });
        }

        // Winged Reprobation — each cast resets its own recast until the 4th, so "off cooldown"
        // is the whole rule: it chains four, then waits out the 90s.
        if (cfg.EnableWingedReprobation
            && !isMoving && !_holdPhysical
            && targetDistance <= BLUActions.WingedReprobation.Range
            && context.IsSpellUsable(BLUActions.WingedReprobation.ActionId)
            && OffCooldown(context, BLUActions.WingedReprobation.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.WingedReprobation.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.WingedReprobation, target.GameObjectId, priority: 13,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.WingedReprobation.Name;
                    context.Debug.DamageState = "Winged Reprobation";
                });
        }

        PushMpRecovery(context, scheduler, player, target, cfg, isMoving, targetDistance, facingTarget);

        // Devour — 250p that heals for what it deals and raises max HP (70s with the tank
        // mimicry). Better than the filler for every role, so: on cooldown, in melee reach.
        if (cfg.EnableDevour
            && !isMoving
            && targetDistance <= BLUActions.Devour.Range
            && context.IsSpellUsable(BLUActions.Devour.ActionId)
            && OffCooldown(context, BLUActions.Devour.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.Devour.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.Devour, target.GameObjectId, priority: 13,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.Devour.Name;
                    context.Debug.DamageState = "Devour";
                });
        }

        // Wild Rage — 500p for HALF our max HP. Opt-in; never solo, never when already hurt.
        if (cfg.EnableWildRage
            && !isMoving && !_holdPhysical
            && selfHp >= 80f
            && context.PartyList.Length > 0
            && context.IsSpellUsable(BLUActions.WildRage.ActionId)
            && context.TargetingService.CountEnemiesInRange(BLUActions.WildRage.Radius, player) >= 2
            && !MechanicCastGate.ShouldBlock(context, BLUActions.WildRage.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.WildRage, player.GameObjectId, priority: 15,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.WildRage.Name;
                    context.Debug.DamageState = "Wild Rage (costs half our HP)";
                });
        }

        // Aetherial Spark — the bleed when Song of Torment is not slotted (same shared status
        // 1714, so the same one-owner rule in a fleet).
        if (cfg.EnableSongOfTorment
            && !isMoving
            && (!Daedalus.Services.Blu.BluCoordinationState.CoordinationActive
                || Daedalus.Services.Blu.BluCoordinationState.IsBleedOwner)
            && !context.IsSpellUsable(BLUActions.SongOfTorment.ActionId)
            && context.IsSpellUsable(BLUActions.AetherialSpark.ActionId)
            && targetDistance <= BLUActions.AetherialSpark.Range
            && BaseStatusHelper.GetStatusRemaining(target, BLUActions.StatusIds.Bleeding) <= 3f
            && !MechanicCastGate.ShouldBlock(context, BLUActions.AetherialSpark.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.AetherialSpark, target.GameObjectId, priority: 10,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.AetherialSpark.Name;
                    context.Debug.DamageState = "Aetherial Spark (bleed)";
                });
        }
    }

    /// <summary>
    /// Off-guard (+5% damage taken, one target) or Peculiar Light (+5% magic, 6y around us) — they
    /// share a recast. A GCD spent on 5% only pays with a party hitting the target, or inside our
    /// own Moon Flute window, and never on something about to die.
    /// </summary>
    private void PushDamageTakenDebuff(
        IProteusContext context, RotationScheduler scheduler,
        IPlayerCharacter player, IBattleNpc target, BlueMageConfig cfg,
        bool isMoving, float targetDistance, bool shortFight)
    {
        if (!cfg.EnableOffGuard || isMoving || shortFight) return;

        if (!context.HasWaxingNocturne)
        {
            var partySize = 0;
            foreach (var _ in context.PartyHelper.GetAllPartyMembers(player))
                partySize++;
            if (partySize < OffGuardMinPartySize) return;
        }

        // Either debuff already on the target (ours or another Blue Mage's) — nothing to add.
        if (BaseStatusHelper.HasStatus(target, BLUActions.StatusIds.OffGuard)
            || BaseStatusHelper.HasStatus(target, BLUActions.StatusIds.PeculiarLight))
            return;

        if (context.IsSpellUsable(BLUActions.OffGuard.ActionId)
            && OffCooldown(context, BLUActions.OffGuard.ActionId)
            && targetDistance <= BLUActions.OffGuard.Range
            && !MechanicCastGate.ShouldBlock(context, BLUActions.OffGuard.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.OffGuard, target.GameObjectId, priority: 10,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.OffGuard.Name;
                    context.Debug.DamageState = "Off-guard (+5% damage taken)";
                });
            return;
        }

        if (context.IsSpellUsable(BLUActions.PeculiarLight.ActionId)
            && OffCooldown(context, BLUActions.PeculiarLight.ActionId)
            && targetDistance <= BLUActions.PeculiarLight.Radius
            && !MechanicCastGate.ShouldBlock(context, BLUActions.PeculiarLight.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.PeculiarLight, player.GameObjectId, priority: 10,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.PeculiarLight.Name;
                    context.Debug.DamageState = "Peculiar Light (+5% magic damage taken)";
                });
        }
    }

    /// <summary>
    /// Whistle (+80%) → Tingle (+100 potency per hit) → Triple Trident (3 hits): 450 potency
    /// becomes 1,350. Both buffs are eaten by the NEXT physical spell whatever it is, so while
    /// either is armed every other physical cast waits (<see cref="_holdPhysical"/>).
    /// </summary>
    private void PushPhysicalBurst(
        IProteusContext context, RotationScheduler scheduler,
        IPlayerCharacter player, IBattleNpc target, BlueMageConfig cfg,
        bool isMoving, float targetDistance)
    {
        if (!cfg.EnablePhysicalBurst) return;
        if (!context.IsSpellUsable(BLUActions.TripleTrident.ActionId)) return;

        // Armed for the Trident: hold other physical casts even while out of reach or moving.
        var harmonized = context.HasHarmonized;
        var tingling = context.HasTingling;
        _holdPhysical = harmonized || tingling;

        if (isMoving || targetDistance > BLUActions.TripleTrident.Range) return;

        var tridentIn = context.ActionService.GetCooldownRemaining(BLUActions.TripleTrident.ActionId);
        if (tridentIn > PhysicalBurstLeadSeconds) return;

        // Whistle first (30s buff). It cannot stack with Bristle's Boost.
        if (!harmonized && !tingling && !context.HasBoost
            && context.IsSpellUsable(BLUActions.Whistle.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.Whistle.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.Whistle, player.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.Whistle.Name;
                    context.Debug.DamageState = "Whistle (for Triple Trident)";
                });
            return;
        }

        // Tingle next (15s buff) — only once the Trident will be ready right behind it.
        if (!tingling && tridentIn <= BLUActions.Tingle.RecastTime
            && context.IsSpellUsable(BLUActions.Tingle.ActionId)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.Tingle.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.Tingle, target.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.Tingle.Name;
                    context.Debug.DamageState = "Tingle (for Triple Trident)";
                });
            return;
        }

        if (tridentIn <= 0f && !MechanicCastGate.ShouldBlock(context, BLUActions.TripleTrident.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.TripleTrident, target.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.TripleTrident.Name;
                    context.Debug.DamageState = "Triple Trident";
                });
        }
    }

    /// <summary>
    /// Magic Hammer / Candy Cane (250p splash + 10% MP, shared 90s recast) on cooldown once the
    /// refund would not overflow; Divination Rune / Blood Drain replace the filler when MP is low.
    /// </summary>
    private void PushMpRecovery(
        IProteusContext context, RotationScheduler scheduler,
        IPlayerCharacter player, IBattleNpc target, BlueMageConfig cfg,
        bool isMoving, float targetDistance, bool facingTarget)
    {
        if (!cfg.EnableMpRecovery || isMoving) return;

        var mpPercent = context.MaxMp > 0 ? (float)context.CurrentMp / context.MaxMp * 100f : 100f;

        if (mpPercent <= 90f)
        {
            if (context.IsSpellUsable(BLUActions.MagicHammer.ActionId)
                && OffCooldown(context, BLUActions.MagicHammer.ActionId)
                && targetDistance <= BLUActions.MagicHammer.Range
                && !MechanicCastGate.ShouldBlock(context, BLUActions.MagicHammer.CastTime))
            {
                scheduler.PushGcd(ProteusAbilities.MagicHammer, target.GameObjectId, priority: 13,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.MagicHammer.Name;
                        context.Debug.DamageState = "Magic Hammer (+10% MP)";
                    });
            }

            if (context.IsSpellUsable(BLUActions.CandyCane.ActionId)
                && OffCooldown(context, BLUActions.CandyCane.ActionId)
                && targetDistance <= BLUActions.CandyCane.Range
                && !MechanicCastGate.ShouldBlock(context, BLUActions.CandyCane.CastTime))
            {
                scheduler.PushGcd(ProteusAbilities.CandyCane, target.GameObjectId, priority: 13,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.CandyCane.Name;
                        context.Debug.DamageState = "Candy Cane (+10% MP)";
                    });
            }
        }

        if (mpPercent > cfg.MpRecoveryPercent) return;

        if (facingTarget
            && context.IsSpellUsable(BLUActions.DivinationRune.ActionId)
            && targetDistance <= BLUActions.DivinationRune.Radius
            && !MechanicCastGate.ShouldBlock(context, BLUActions.DivinationRune.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.DivinationRune, player.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.DivinationRune.Name;
                    context.Debug.DamageState = $"Divination Rune (MP {mpPercent:F0}%)";
                });
        }

        if (context.IsSpellUsable(BLUActions.BloodDrain.ActionId)
            && targetDistance <= BLUActions.BloodDrain.Range
            && !MechanicCastGate.ShouldBlock(context, BLUActions.BloodDrain.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.BloodDrain, target.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.BloodDrain.Name;
                    context.Debug.DamageState = $"Blood Drain (MP {mpPercent:F0}%)";
                });
        }
    }

    // ── Filler ladder ───────────────────────────────────────────────────────

    /// <summary>
    /// Score every slotted plain damage spell against the enemies in its reach and push the best
    /// one — ahead of the usual fillers when it clearly beats <paramref name="usualFillerScore"/>, behind
    /// them otherwise (so it still carries the GCD when the usual ones are not slotted).
    /// </summary>
    private void PushSpellbookFiller(
        IProteusContext context, RotationScheduler scheduler,
        IPlayerCharacter player, IBattleNpc target, BlueMageConfig cfg,
        bool isMoving, float targetDistance, bool facingTarget, float usualFillerScore)
    {
        if (!cfg.EnableSpellbookFillers || isMoving) return; // every ladder spell has a cast time

        BluFillerSpell? best = null;
        var bestScore = 0f;
        var bestHits = 0;

        foreach (var spell in BluSpellbookFillers.All)
        {
            var action = spell.Behavior.Action;
            if (!context.IsSpellUsable(action.ActionId)) continue;
            if (spell.Physical && _holdPhysical) continue;
            if (spell.Jump && (!cfg.EnableJumpAttacks || targetDistance > JumpMaxYalms)) continue;
            // Under the healer mimicry Stotram is a heal, not an attack.
            if (action.ActionId == BLUActions.Stotram.ActionId && context.HasHealerMimicry) continue;
            if (action.RecastTime > 2.5f && !OffCooldown(context, action.ActionId)) continue;
            if (MechanicCastGate.ShouldBlock(context, action.CastTime)) continue;

            int hits;
            switch (spell.Shape)
            {
                case BluFillerShape.Single:
                case BluFillerShape.Line: // credited with the target only — a line's extra hits are luck
                    hits = targetDistance <= action.Range ? 1 : 0;
                    break;
                case BluFillerShape.TargetCircle:
                    hits = targetDistance <= action.Range
                        ? Math.Max(1, context.TargetingService.CountEnemiesInRangeOfTarget(action.Radius, target, player))
                        : 0;
                    break;
                case BluFillerShape.SelfCircle:
                    hits = targetDistance <= action.Radius
                        ? Math.Max(1, context.TargetingService.CountEnemiesInRange(action.Radius, player))
                        : 0;
                    break;
                default: // SelfCone — cast on self, the game never turns us for it
                    hits = facingTarget && targetDistance <= action.Radius
                        ? Math.Max(1, BluSpellbookFillers.ConeHits(
                            context.TargetingService.CountEnemiesInRange(action.Radius, player)))
                        : 0;
                    break;
            }

            var score = BluSpellbookFillers.Score(action, hits, spell.Falloff);
            if (score > bestScore)
            {
                best = spell;
                bestScore = score;
                bestHits = hits;
            }
        }

        if (best == null) return;

        var onSelf = best.Shape is BluFillerShape.SelfCircle or BluFillerShape.SelfCone;
        var name = best.Behavior.Action.Name;
        var hitsCaptured = bestHits;
        // 16 ties with Plaincracker and wins on insertion order (this runs first); 20 sits behind
        // Water Cannon as the last resort.
        scheduler.PushGcd(best.Behavior, onSelf ? player.GameObjectId : target.GameObjectId,
            priority: bestScore > usualFillerScore * FillerUpgradeMargin ? 16 : 20,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = name;
                context.Debug.DamageState = hitsCaptured > 1 ? $"{name} ({hitsCaptured} enemies)" : name;
            });
    }

    /// <summary>What the usual fillers pushed below the ladder are worth this frame.</summary>
    private float UsualFillerScore(
        IProteusContext context, BlueMageConfig cfg, int packCount, bool isMoving, float targetDistance)
    {
        var best = 0f;
        if (isMoving) return best;

        if (cfg.EnableAoERotation && packCount >= cfg.AoEMinTargets
            && context.IsSpellUsable(BLUActions.Plaincracker.ActionId))
            best = Math.Max(best, BluSpellbookFillers.Score(BLUActions.Plaincracker, packCount));

        if ((context.Role == BluRole.Tank || context.Role == BluRole.Solo)
            && !_holdPhysical
            && targetDistance <= BLUActions.GoblinPunch.Range
            && context.IsSpellUsable(BLUActions.GoblinPunch.ActionId))
            best = Math.Max(best, context.HasMightyGuard ? 400f : BLUActions.GoblinPunch.DamagePotency);

        if (context.IsSpellUsable(BLUActions.SonicBoom.ActionId))
            best = Math.Max(best, BLUActions.SonicBoom.DamagePotency);
        if (context.IsSpellUsable(BLUActions.WaterCannon.ActionId))
            best = Math.Max(best, BLUActions.WaterCannon.DamagePotency);

        return best;
    }

    // ── oGCDs ───────────────────────────────────────────────────────────────

    private void PushSpellbookOgcds(
        IProteusContext context, RotationScheduler scheduler,
        IPlayerCharacter player, IBattleNpc target, BlueMageConfig cfg, float targetDistance)
    {
        void Self(AbilityBehavior behavior, int priority)
            => scheduler.PushOgcd(behavior, player.GameObjectId, priority,
                onDispatched: _ => context.Debug.PlannedAction = behavior.Action.Name);

        void Enemy(AbilityBehavior behavior, int priority)
            => scheduler.PushOgcd(behavior, target.GameObjectId, priority,
                onDispatched: _ => context.Debug.PlannedAction = behavior.Action.Name);

        var facingTarget = ConeFacingHelper.IsFacing(player, target);

        if (cfg.EnableOffensiveOgcds)
        {
            if (context.IsSpellUsable(BLUActions.BeingMortal.ActionId)
                && targetDistance <= BLUActions.BeingMortal.Radius)
                Self(ProteusAbilities.BeingMortal, 5);

            if (context.IsSpellUsable(BLUActions.SeaShanty.ActionId)
                && targetDistance <= BLUActions.SeaShanty.Radius)
                Self(ProteusAbilities.SeaShanty, 6);

            // Shock Strike / Mountain Buster share a recast: the targeted one first, the cone
            // (physical, and only when faced) as the alternative.
            if (context.IsSpellUsable(BLUActions.ShockStrike.ActionId)
                && targetDistance <= BLUActions.ShockStrike.Range)
                Enemy(ProteusAbilities.ShockStrike, 7);

            if (!_holdPhysical && facingTarget
                && context.IsSpellUsable(BLUActions.MountainBuster.ActionId)
                && targetDistance <= BLUActions.MountainBuster.Radius)
                Self(ProteusAbilities.MountainBuster, 8);

            // J Kick JUMPS onto the target — close range only (the leap is not hazard-checked).
            // Quasar shares its recast and stays put.
            if (!_holdPhysical && cfg.EnableJumpAttacks
                && context.IsSpellUsable(BLUActions.JKick.ActionId)
                && targetDistance <= JumpMaxYalms)
                Enemy(ProteusAbilities.JKick, 9);

            if (context.IsSpellUsable(BLUActions.Quasar.ActionId)
                && targetDistance <= BLUActions.Quasar.Radius)
                Self(ProteusAbilities.Quasar, 10);

            // Nightbloom shares Both Ends' recast (Both Ends is pushed ahead of it).
            if (context.IsSpellUsable(BLUActions.Nightbloom.ActionId)
                && targetDistance <= BLUActions.Nightbloom.Radius)
                Self(ProteusAbilities.Nightbloom, 11);

            // Eruption shares Feather Rain's recast — only when Feather Rain is not slotted.
            if (!context.IsSpellUsable(BLUActions.FeatherRain.ActionId)
                && context.IsSpellUsable(BLUActions.Eruption.ActionId)
                && targetDistance <= BLUActions.Eruption.Range)
            {
                scheduler.PushGroundTargetedOgcd(ProteusAbilities.Eruption, target.Position, priority: 12,
                    onDispatched: _ => context.Debug.PlannedAction = BLUActions.Eruption.Name);
            }
        }

        // Veil of the Whorl — counter-damage while something is hitting us. It shares Glass
        // Dance's recast, so only when Glass Dance is not slotted.
        if (cfg.EnableCounterSpells
            && (context.Role == BluRole.Tank || context.Role == BluRole.Solo)
            && !context.IsSpellUsable(BLUActions.GlassDance.ActionId)
            && context.IsSpellUsable(BLUActions.VeilOfTheWhorl.ActionId)
            && !BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.VeilOfTheWhorl)
            && !BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.Schiltron)
            && !BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.IceSpikes)
            && context.TargetingService.FindNearestAggroedEnemy(10f, player) != null)
            Self(ProteusAbilities.VeilOfTheWhorl, 13);

        // Phantom Flurry — LAST: once it starts, everything else waits out the 5s channel. It
        // needs us standing still and faced (it is a self-cast cone), on something that will live.
        // With Moon Flute in play it is saved for the end of the window, where its ticks keep
        // running through the Waning lockout.
        if (cfg.EnablePhantomFlurry
            && !_holdPhysical
            && !context.IsMoving
            && facingTarget
            && targetDistance <= BLUActions.PhantomFlurry.Radius
            && context.IsSpellUsable(BLUActions.PhantomFlurry.ActionId)
            && !(_packTtk.EstimateTtkSeconds() is { } ttk && ttk < ShortFightTtkSeconds))
        {
            bool timingOk;
            if (context.HasWaxingNocturne)
                timingOk = BaseStatusHelper.GetStatusRemaining(player, BLUActions.StatusIds.WaxingNocturne)
                           <= PhantomFlurryWaxingTailSeconds;
            else
                timingOk = !(cfg.EnableMoonFlute && context.IsSpellUsable(BLUActions.MoonFlute.ActionId));

            if (timingOk)
            {
                scheduler.PushOgcd(ProteusAbilities.PhantomFlurry, player.GameObjectId, priority: 14,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.PhantomFlurry.Name;
                        context.Debug.DamageState = "Phantom Flurry (channel)";
                    });
            }
        }
    }
}

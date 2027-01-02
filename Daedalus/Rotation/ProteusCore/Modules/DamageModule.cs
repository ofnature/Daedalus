using System;
using System.Collections.Generic;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.PrometheusCore.Helpers;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;

namespace Daedalus.Rotation.ProteusCore.Modules;

/// <summary>
/// Blue Mage damage: the GCD chain and the offensive weaves. During a freeze→shatter window all other
/// damage is suppressed, because Deep Freeze breaks on damage.
/// </summary>
public sealed partial class DamageModule : IProteusModule
{
    public int Priority => 30;
    public string Name => "Damage";

    public bool TryExecute(IProteusContext context, bool isMoving) => false;
    public void UpdateDebugState(IProteusContext context) { }

    /// <summary>Injectable clock for tests.</summary>
    internal Func<DateTime> UtcNow = () => DateTime.UtcNow;

    private DateTime? _freezeArmedUtc;
    private bool _packFreezeImmune;
    private bool _wasInCombat;

    // Mortal Flame latch: covers status apply latency, short enough to retry an interrupted cast.
    private readonly Dictionary<ulong, DateTime> _mortalFlameLatch = new();
    private const float MortalFlameRetrySeconds = 5f;

    // At most one Breath of Magic per target per window, even if the cone misses. Recasts at +10s were
    // seen on a target that had the status (row 3712), cause unknown; 20s caps the waste.
    private readonly Dictionary<ulong, DateTime> _breathOfMagicLatch = new();
    private const float BreathOfMagicRelatchSeconds = 20f;

    // Bristle's Boost exists only at cast end, so weaves hold from Bristle dispatch or one would eat it.
    private DateTime _bristleInFlightUntilUtc = DateTime.MinValue;

    /// <summary>Cold Fog's payoff is 15s of White Death, pointless on a pack about to die.</summary>
    private const float ColdFogMinTtkSeconds = 10f;

    // Targets carrying a Moon Flute-buffed Mortal Flame. During Waxing an unbuffed one is recast once,
    // since a recast replaces the snapshot; a buffed one is never touched again.
    private readonly HashSet<ulong> _mortalFlameBuffedTargets = new();

    // Moon Flute gate: a Flute on a dying pack burns 15s of Waning for nothing.
    private readonly PackTtkEstimator _packTtk = new();

    /// <summary>Deep Freeze must outlast Ultravibration's 2.0s cast to be shatterable.</summary>
    private const float ShatterMinFreezeRemaining = 2.2f;

    /// <summary>
    /// Deep Freeze applies at 12s, so remaining &gt; 7s means a freeze under 5s old: non-owners hold damage
    /// only that long, then resume if the owner has not shattered.
    /// </summary>
    private const float FleetShatterHoldFloorSeconds = 7f;

    /// <summary>No Deep Freeze this long after Ram's Voice dispatch means the pack is freeze-immune.</summary>
    private const float FreezeImmuneGraceSeconds = 4f;

    /// <summary>Hard cap on a freeze→shatter window (freeze lasts 12s from application).</summary>
    private const float FreezeWindowMaxSeconds = 12f;

    /// <summary>Re-announce burst readiness at this cadence while pieces stay ready.</summary>
    private const float BurstReadyRebroadcastSeconds = 5f;

    /// <summary>How long after the burst signal (plus stagger delay) the Flute may still fire; shorter
    /// than Waxing's 15s so one signal never fires two windows.</summary>
    private const float SyncedFluteGraceSeconds = 12f;

    private DateTime _lastBurstReadySentUtc = DateTime.MinValue;

    public void CollectCandidates(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        if (!context.InCombat)
        {
            if (_wasInCombat) ResetCombatState();
            context.Debug.DamageState = "Not in combat";
            return;
        }
        _wasInCombat = true;

        if (context.HasDiamondback) { context.Debug.DamageState = "Diamondback (locked)"; return; }
        if (context.HasWaningNocturne) { context.Debug.DamageState = "Waning Nocturne (locked out)"; return; }
        // Channels that end on any other action: Phantom Flurry (only its finisher is legal) and
        // Chelonian Gate (the mitigation module owns its payoff).
        if (TryHandlePhantomFlurryChannel(context, scheduler)) return;
        if (context.HasChelonianGate) { context.Debug.DamageState = "Chelonian Gate (holding)"; return; }
        if (context.TargetingService.IsDamageTargetingPaused())
        {
            context.Debug.DamageState = "Paused (no target)";
            return;
        }

        var player = context.Player;
        var target = context.TargetingService.FindEnemy(
            context.Configuration.Targeting.EnemyStrategy,
            FFXIVConstants.CasterTargetingRange,
            player);
        if (target == null) { context.Debug.DamageState = "No target"; return; }

        var cfg = context.Configuration.BlueMage;

        context.Debug.Coordination = Daedalus.Services.Blu.BluCoordinationState.CoordinationActive
            ? Daedalus.Services.Blu.BluCoordinationState.Summary
            : "";

        _packTtk.Sample(
            context.TargetingService.SumEnemyCurrentHpInRange(FFXIVConstants.CasterTargetingRange, player),
            UtcNow());

        if (TryHandleFreezeShatter(context, scheduler, isMoving))
            return;

        // GCD chain first: it decides whether a Bristle boost is armed for a DoT, and BLU oGCDs are
        // spells that would eat it.
        var holdWeavesForBoost = PushGcdChain(context, scheduler, player, target, cfg, isMoving);
        if (!holdWeavesForBoost)
            PushOffensiveOgcds(context, scheduler, player, target);
    }

    private void ResetCombatState()
    {
        _freezeArmedUtc = null;
        _packFreezeImmune = false;
        _wasInCombat = false;
        _mortalFlameLatch.Clear();
        _mortalFlameBuffedTargets.Clear();
        _breathOfMagicLatch.Clear();
        _bristleInFlightUntilUtc = DateTime.MinValue;
        _packTtk.Reset();
    }

    // Once Waxing Nocturne is up the normal chain is the burst. This only decides when to start:
    // every slotted big piece ready, Surpanakha at 4 charges, and a pack that lives through 15s of Waning.
    private void TryPushMoonFlute(
        IProteusContext context, RotationScheduler scheduler, BlueMageConfig cfg,
        Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player, bool isMoving)
    {
        if (!cfg.EnableMoonFlute) return;
        if (context.HasWaxingNocturne) return; // window already running
        if (!context.IsSpellUsable(BLUActions.MoonFlute.ActionId)) return;
        if (isMoving || MechanicCastGate.ShouldBlock(context, BLUActions.MoonFlute.CastTime)) return;

        // Every enabled and slotted piece must be ready, with at least two (Waning costs about 6 GCDs).
        var pieces = 0;
        var allReady = true;
        void Piece(uint actionId, bool enabled, Func<bool> ready)
        {
            if (!enabled || !context.IsSpellUsable(actionId)) return;
            pieces++;
            if (!ready()) allReady = false;
        }

        Piece(BLUActions.MatraMagic.ActionId, cfg.EnableMatraMagic,
            () => context.ActionService.GetCooldownRemaining(BLUActions.MatraMagic.ActionId) <= 0f);
        Piece(BLUActions.TheRoseOfDestruction.ActionId, cfg.EnableRoseOfDestruction,
            () => context.ActionService.GetCooldownRemaining(BLUActions.TheRoseOfDestruction.ActionId) <= 0f);
        Piece(BLUActions.BothEnds.ActionId, cfg.EnableOffensiveOgcds,
            () => context.ActionService.GetCooldownRemaining(BLUActions.BothEnds.ActionId) <= 0f);
        Piece(BLUActions.GlassDance.ActionId, cfg.EnableOffensiveOgcds,
            () => context.ActionService.GetCooldownRemaining(BLUActions.GlassDance.ActionId) <= 0f);
        Piece(BLUActions.FeatherRain.ActionId, cfg.EnableOffensiveOgcds,
            () => context.ActionService.GetCooldownRemaining(BLUActions.FeatherRain.ActionId) <= 0f);
        Piece(BLUActions.Surpanakha.ActionId, cfg.EnableSurpanakha,
            () => context.ActionService.GetCurrentCharges(BLUActions.Surpanakha.ActionId) >= 4);
        AddSpellbookFlutePieces(context, cfg, Piece);

        if (pieces < 2 || !allReady) return;

        // Hold only when the estimate says the pack dies too soon; no estimate means fire.
        if (cfg.MoonFluteMinTtkSeconds > 0
            && _packTtk.EstimateTtkSeconds() is { } ttk
            && ttk < cfg.MoonFluteMinTtkSeconds)
            return;

        // With 2+ BLU, announce readiness and wait for the shared burst signal. Stagger groups offset
        // the start (group B +30s) so half the party is never in Waning at once.
        if (Daedalus.Services.Blu.BluCoordinationState.CoordinationActive && cfg.SyncMoonFluteWithParty)
        {
            var now = UtcNow();
            if ((now - _lastBurstReadySentUtc).TotalSeconds >= BurstReadyRebroadcastSeconds)
            {
                _lastBurstReadySentUtc = now;
                Daedalus.Services.Blu.BluCoordinationState.SignalBurstReady?.Invoke();
            }

            var sinceSignal = Daedalus.Services.Blu.BluCoordinationState.SecondsSinceBurstFire(now);
            var delay = Daedalus.Services.Blu.BluCoordinationState.MoonFluteStaggerDelaySeconds;
            if (sinceSignal < delay)
            {
                context.Debug.DamageState =
                    $"Moon Flute: staggered start in {delay - sinceSignal:F0}s "
                    + $"(group {Daedalus.Services.Blu.BluCoordinationState.StaggerGroup})";
                return;
            }
            if (sinceSignal > delay + SyncedFluteGraceSeconds)
            {
                context.Debug.DamageState = "Moon Flute: ready — waiting for party burst signal";
                return;
            }
        }

        scheduler.PushGcd(ProteusAbilities.MoonFlute, player.GameObjectId, priority: 6,
            onDispatched: _ =>
            {
                context.Debug.PlannedAction = BLUActions.MoonFlute.Name;
                context.Debug.DamageState = "MOON FLUTE (burst window)";
            });
    }

    /// <summary>True inside a freeze window: all other damage is suppressed this frame.</summary>
    private bool TryHandleFreezeShatter(IProteusContext context, RotationScheduler scheduler, bool isMoving)
    {
        var cfg = context.Configuration.BlueMage;
        if (!cfg.EnableFreezeShatter) return false;
        if (!context.IsSpellUsable(BLUActions.TheRamsVoice.ActionId)
            || !context.IsSpellUsable(BLUActions.Ultravibration.ActionId))
            return false;

        var player = context.Player;
        var now = UtcNow();
        var freezeRemaining = context.TargetingService.GetBestStatusRemainingOnAnyEnemy(
            [BLUActions.StatusIds.DeepFreeze], BLUActions.Ultravibration.Radius, player);

        if (_freezeArmedUtc is { } armed)
        {
            var age = (now - armed).TotalSeconds;
            if (age > FreezeWindowMaxSeconds)
            {
                _freezeArmedUtc = null;
            }
            else if (age > FreezeImmuneGraceSeconds && freezeRemaining <= 0f)
            {
                // Ram's Voice froze nothing: immune pack, no retry this combat.
                _packFreezeImmune = true;
                _freezeArmedUtc = null;
                context.Debug.DamageState = "Freeze→shatter: pack immune (no Deep Freeze landed)";
            }
        }

        var ultraReady = context.ActionService.GetCooldownRemaining(BLUActions.Ultravibration.ActionId) <= 0f;

        // With 2+ BLU, only the ShatterOwner casts Ultravibration and only the FreezeLead casts Ram's
        // Voice; the rest hold damage while a nearby enemy carries Deep Freeze.
        var coopActive = Daedalus.Services.Blu.BluCoordinationState.CoordinationActive;
        var mayShatter = !coopActive || Daedalus.Services.Blu.BluCoordinationState.IsShatterOwner;
        var mayFreeze = !coopActive || Daedalus.Services.Blu.BluCoordinationState.IsFreezeLead;

        if (mayShatter && ultraReady && freezeRemaining > ShatterMinFreezeRemaining && !isMoving)
        {
            scheduler.PushGcd(ProteusAbilities.Ultravibration, player.GameObjectId, priority: 5,
                onDispatched: _ =>
                {
                    _freezeArmedUtc = null;
                    context.Debug.PlannedAction = BLUActions.Ultravibration.Name;
                    context.Debug.DamageState = "ULTRAVIBRATION (shatter)";
                });
            context.Debug.DamageState = "Freeze→shatter: holding damage for the shatter";
            return true; // damage breaks the freeze
        }

        // Keep suppressing while the shatter cannot fire yet. Non-owners hold on the freeze status
        // alone; their own Ultravibration cooldown is irrelevant.
        if (_freezeArmedUtc is not null
            || (mayShatter && ultraReady && freezeRemaining > 0f)
            || (coopActive && !mayShatter && freezeRemaining > FleetShatterHoldFloorSeconds))
        {
            context.Debug.DamageState = coopActive && !mayShatter
                ? "Freeze→shatter: holding damage (fleet shatter incoming)"
                : "Freeze→shatter: waiting (freeze pending)";
            return true;
        }

        // Start a window. In a fleet only the FreezeLead: repeated Deep Freeze builds resistance.
        var packCount = context.TargetingService.CountEnemiesInRange(BLUActions.TheRamsVoice.Radius, player);
        if (mayFreeze && !_packFreezeImmune && ultraReady)
            TryPushHydroPullGather(context, scheduler, cfg, packCount, isMoving);
        if (mayFreeze
            && !_packFreezeImmune
            && (ultraReady || (coopActive && mayFreeze != mayShatter))
            && packCount >= cfg.UltravibrationMinTargets
            && !isMoving
            && !MechanicCastGate.ShouldBlock(context, BLUActions.TheRamsVoice.CastTime))
        {
            var capturedCount = packCount;
            scheduler.PushGcd(ProteusAbilities.TheRamsVoice, player.GameObjectId, priority: 6,
                onDispatched: _ =>
                {
                    _freezeArmedUtc = UtcNow();
                    context.Debug.PlannedAction = BLUActions.TheRamsVoice.Name;
                    context.Debug.DamageState = $"Ram's Voice (freezing {capturedCount})";
                });
            // No suppression until the freeze is armed, so the normal chain plays if this loses dispatch.
        }

        return false;
    }

    private void PushOffensiveOgcds(
        IProteusContext context, RotationScheduler scheduler,
        Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player,
        Dalamud.Game.ClientState.Objects.Types.IBattleNpc target)
    {
        var cfg = context.Configuration.BlueMage;
        var targetDistance = System.Numerics.Vector3.Distance(player.Position, target.Position)
                             - target.HitboxRadius;

        // Surpanakha: all 4 charges back to back, started only at 4; once the fury stack is live any
        // other action drops it.
        var midDump = context.HasSurpanakhasFury;
        if (cfg.EnableSurpanakha
            && context.IsSpellUsable(BLUActions.Surpanakha.ActionId)
            && targetDistance <= BLUActions.Surpanakha.Radius
            // Weave slot only: a press while the GCD is idle delays the next cast.
            && context.ActionService.GcdRemaining > 0.6f
            && (midDump || context.ActionService.GetCurrentCharges(BLUActions.Surpanakha.ActionId) >= 4))
        {
            scheduler.PushOgcd(ProteusAbilities.Surpanakha, player.GameObjectId, priority: 1,
                onDispatched: _ => context.Debug.PlannedAction = BLUActions.Surpanakha.Name);
        }
        if (midDump) return; // never weave anything else through a Surpanakha dump

        PushSpellbookOgcds(context, scheduler, player, target, cfg, targetDistance);

        if (!cfg.EnableOffensiveOgcds) return;

        // Ground-placed at the target.
        if (context.IsSpellUsable(BLUActions.FeatherRain.ActionId)
            && targetDistance <= BLUActions.FeatherRain.Range)
        {
            scheduler.PushGroundTargetedOgcd(ProteusAbilities.FeatherRain, target.Position, priority: 2,
                onDispatched: _ => context.Debug.PlannedAction = BLUActions.FeatherRain.Name);
        }

        if (context.IsSpellUsable(BLUActions.GlassDance.ActionId)
            && targetDistance <= BLUActions.GlassDance.Radius)
        {
            scheduler.PushOgcd(ProteusAbilities.GlassDance, player.GameObjectId, priority: 3,
                onDispatched: _ => context.Debug.PlannedAction = BLUActions.GlassDance.Name);
        }

        if (context.IsSpellUsable(BLUActions.BothEnds.ActionId)
            && targetDistance <= BLUActions.BothEnds.Radius)
        {
            scheduler.PushOgcd(ProteusAbilities.BothEnds, player.GameObjectId, priority: 4,
                onDispatched: _ => context.Debug.PlannedAction = BLUActions.BothEnds.Name);
        }
    }

    /// <summary>True when a Bristle boost is armed for a pending DoT: the caller then holds the weaves.</summary>
    private bool PushGcdChain(
        IProteusContext context, RotationScheduler scheduler,
        Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter player,
        Dalamud.Game.ClientState.Objects.Types.IBattleNpc target,
        BlueMageConfig cfg, bool isMoving)
    {
        var now = UtcNow();
        var targetDistance = System.Numerics.Vector3.Distance(player.Position, target.Position)
                             - target.HitboxRadius;
        _holdPhysical = false; // re-armed below when a Triple Trident is being set up

        TryPushMoonFlute(context, scheduler, cfg, player, isMoving);

        // Fleet Final Sting order: normal rotation until this toon's slot, then the sting outranks all.
        // A dead boss clears the order, so later slots never fire. 3y: dispatch holds it until in reach.
        if (Daedalus.Services.Blu.BluFleetStingCommand.TryGetMyOrder(now, out var stingTargetId, out var fireAtUtc, out var stingSlot))
        {
            var stingObj = context.ObjectTable.SearchById(stingTargetId);
            if (stingObj is not Dalamud.Game.ClientState.Objects.Types.IBattleChara stingBoss
                || stingBoss.IsDead || stingBoss.CurrentHp == 0)
            {
                Daedalus.Services.Blu.BluFleetStingCommand.Clear();
                context.Debug.DamageState = "Fleet sting: target down — order cleared";
            }
            else if (now < fireAtUtc)
            {
                context.Debug.DamageState = $"Fleet sting: slot {stingSlot} in {(fireAtUtc - now).TotalSeconds:F0}s";
            }
            else if (context.IsSpellUsable(BLUActions.FinalSting.ActionId)
                     && !BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.BrushWithDeath)
                     && !isMoving
                     && !MechanicCastGate.ShouldBlock(context, BLUActions.FinalSting.CastTime))
            {
                scheduler.PushGcd(ProteusAbilities.FleetFinalSting, stingBoss.GameObjectId, priority: 3,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.FinalSting.Name;
                        context.Debug.DamageState = $"FLEET STING (slot {stingSlot} — this kills us)";
                    });
            }
        }

        // Solo execute: about 2000p, kills the caster, 10 min lockout (Brush with Death). Only on the
        // last engaged enemy at or below the HP threshold. 3y: dispatch holds it until in reach.
        if (cfg.EnableFinalSting
            && context.Role == BluRole.Solo
            && context.IsSpellUsable(BLUActions.FinalSting.ActionId)
            && !BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.BrushWithDeath)
            && target.MaxHp > 0
            && (float)target.CurrentHp / target.MaxHp * 100f <= cfg.FinalStingTargetHpPercent
            && context.TargetingService.CountEngagedEnemies(30f, player) <= 1
            && !isMoving
            && !MechanicCastGate.ShouldBlock(context, BLUActions.FinalSting.CastTime))
        {
            scheduler.PushGcd(ProteusAbilities.FinalSting, target.GameObjectId, priority: 4,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.FinalSting.Name;
                    context.Debug.DamageState = "FINAL STING (execute — this kills us)";
                });
        }

        // Missile: 50% of current HP on death-vulnerable enemies (one immunity flag shared by Missile,
        // Tail Screw, Launcher, L5D and Ultravibration). An unknown enemy gets one probe, whose outcome
        // feeds the death-immunity ledger. Outranks the DoT block.
        if (cfg.EnableMissileCheese
            && context.IsSpellUsable(BLUActions.Missile.ActionId)
            && PlayerSafetyHelper.IsInInstancedDuty()
            && target.MaxHp >= (uint)cfg.MissileMinTargetMaxHp
            && (float)target.CurrentHp / target.MaxHp * 100f >= cfg.MissileHpFloorPercent
            && context.DeathLedger?.GetVerdict(target.NameId) != Daedalus.Services.Blu.DeathImmunityVerdict.Immune
            && !MechanicCastGate.ShouldBlock(context, BLUActions.Missile.CastTime)
            && !isMoving)
        {
            var probeTarget = target;
            scheduler.PushGcd(ProteusAbilities.Missile, target.GameObjectId, priority: 6,
                onDispatched: _ =>
                {
                    context.DeathLedger?.NotifyProbeCast(
                        probeTarget.GameObjectId, probeTarget.NameId,
                        probeTarget.Name?.TextValue ?? "", probeTarget.MaxHp, probeTarget.CurrentHp);
                    context.Debug.PlannedAction = BLUActions.Missile.Name;
                    context.Debug.DamageState = "MISSILE (death cheese)";
                });
        }

        // DoT block with a Bristle snapshot in front. With 2+ BLU each DoT has one elected owner: a
        // recast replaces the snapshot, and bleed status 1714 is shared across the family.
        var coordActive = Daedalus.Services.Blu.BluCoordinationState.CoordinationActive;

        var needMortalFlame = false;
        if (cfg.EnableMortalFlame
            && (!coordActive || Daedalus.Services.Blu.BluCoordinationState.IsMortalFlameOwner)
            && context.IsSpellUsable(BLUActions.MortalFlame.ActionId)
            && targetDistance <= BLUActions.MortalFlame.Range)
        {
            if (context.HasWaxingNocturne)
            {
                needMortalFlame = !_mortalFlameBuffedTargets.Contains(target.GameObjectId);
            }
            else if (!BaseStatusHelper.HasStatus(target, BLUActions.StatusIds.MortalFlame))
            {
                needMortalFlame = !_mortalFlameLatch.TryGetValue(target.GameObjectId, out var lastTry)
                                  || (now - lastTry).TotalSeconds > MortalFlameRetrySeconds;
            }
        }

        // A self-cast cone, so the game never auto-faces for it: gate on actual facing. Inside the
        // Flute window a buffed re-snapshot is worth an early refresh.
        var bomRefreshThreshold = context.HasWaxingNocturne ? 45f : 5f;
        var bomLatched = _breathOfMagicLatch.TryGetValue(target.GameObjectId, out var bomLast)
                         && (now - bomLast).TotalSeconds < BreathOfMagicRelatchSeconds;
        var bomWanted = cfg.EnableBreathOfMagic
            && (!coordActive || Daedalus.Services.Blu.BluCoordinationState.IsBreathOfMagicOwner)
            && context.IsSpellUsable(BLUActions.BreathOfMagic.ActionId)
            && !bomLatched
            && targetDistance <= BLUActions.BreathOfMagic.Radius
            && BaseStatusHelper.GetStatusRemaining(target, BLUActions.StatusIds.BreathOfMagic) <= bomRefreshThreshold;
        var facingTarget = Helpers.ConeFacingHelper.IsFacing(player, target);
        var needBreathOfMagic = bomWanted && facingTarget;
        if (bomWanted && !facingTarget)
        {
            // Turn actively: a self-cast cone is never rejected, and with the boost armed nothing else
            // turns the toon either.
            context.ActionService.NotifyFacingRejection(target.GameObjectId);
            context.Debug.DamageState = "Breath of Magic: turning to face target";
        }

        // With 2+ BLU only the BleedOwner casts the bleed family, refreshed with a Bristle snapshot:
        // at 25s left inside a Flute window, else at 5s. Solo uses the plain refresh further below.
        Dalamud.Game.ClientState.Objects.Types.IBattleNpc? sotSnapshotTarget = null;
        if (coordActive
            && cfg.EnableSongOfTorment
            && Daedalus.Services.Blu.BluCoordinationState.IsBleedOwner
            && context.IsSpellUsable(BLUActions.SongOfTorment.ActionId)
            && !isMoving)
        {
            var sotThreshold = context.HasWaxingNocturne ? 25f : 5f;
            sotSnapshotTarget = context.TargetingService.FindEnemyNeedingDot(
                BLUActions.StatusIds.Bleeding, sotThreshold, BLUActions.SongOfTorment.Range, player);
        }
        var needSongOfTormentBuffed = sotSnapshotTarget != null;

        if ((needMortalFlame || needBreathOfMagic || needSongOfTormentBuffed) && !isMoving)
        {
            if (cfg.EnableBristle
                && !context.HasBoost
                && context.IsSpellUsable(BLUActions.Bristle.ActionId)
                && !MechanicCastGate.ShouldBlock(context, BLUActions.Bristle.CastTime))
            {
                scheduler.PushGcd(ProteusAbilities.Bristle, player.GameObjectId, priority: 7,
                    onDispatched: _ =>
                    {
                        _bristleInFlightUntilUtc = UtcNow().AddSeconds(4); // cast + one GCD of cover
                        context.Debug.PlannedAction = BLUActions.Bristle.Name;
                        context.Debug.DamageState = "Bristle (snapshotting DoT)";
                    });
            }

            if (needMortalFlame && !MechanicCastGate.ShouldBlock(context, BLUActions.MortalFlame.CastTime))
            {
                var capturedId = target.GameObjectId;
                var buffedCast = context.HasWaxingNocturne;
                scheduler.PushGcd(ProteusAbilities.MortalFlame, target.GameObjectId, priority: 8,
                    onDispatched: _ =>
                    {
                        _mortalFlameLatch[capturedId] = UtcNow();
                        if (buffedCast) _mortalFlameBuffedTargets.Add(capturedId);
                        context.Debug.PlannedAction = BLUActions.MortalFlame.Name;
                        context.Debug.DamageState = "Mortal Flame (permanent DoT)";
                    });
            }

            if (needBreathOfMagic && !MechanicCastGate.ShouldBlock(context, BLUActions.BreathOfMagic.CastTime))
            {
                var capturedBomTarget = target.GameObjectId;
                scheduler.PushGcd(ProteusAbilities.BreathOfMagic, player.GameObjectId, priority: 9,
                    onDispatched: _ =>
                    {
                        _breathOfMagicLatch[capturedBomTarget] = UtcNow();
                        context.Debug.PlannedAction = BLUActions.BreathOfMagic.Name;
                        context.Debug.DamageState = "Breath of Magic (DoT)";
                    });
            }

            if (needSongOfTormentBuffed
                && !MechanicCastGate.ShouldBlock(context, BLUActions.SongOfTorment.CastTime))
            {
                scheduler.PushGcd(ProteusAbilities.SongOfTorment, sotSnapshotTarget!.GameObjectId, priority: 10,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.SongOfTorment.Name;
                        context.Debug.DamageState = "Song of Torment (owner snapshot)";
                    });
            }
        }

        // Bristle's +50% goes to the next offensive spell, so while it is armed or Bristle is still
        // casting, every other damage cast waits for the DoT.
        var bristleInFlight = UtcNow() < _bristleInFlightUntilUtc;
        if ((context.HasBoost || bristleInFlight) && (bomWanted || needMortalFlame || needSongOfTormentBuffed))
        {
            if (!needBreathOfMagic && !needMortalFlame && !needSongOfTormentBuffed)
                context.Debug.DamageState = "Holding damage (Bristle boost armed, waiting to face/stand)";
            return true; // caller holds the offensive weaves too
        }

        // Solo Song of Torment. The Bleeding (1714) read is not source-aware and is shared with
        // Nightbloom and Aetherial Spark, which is fine with one BLU.
        if (!coordActive
            && cfg.EnableSongOfTorment
            && context.IsSpellUsable(BLUActions.SongOfTorment.ActionId)
            && !isMoving)
        {
            var dotTarget = context.TargetingService.FindEnemyNeedingDot(
                BLUActions.StatusIds.Bleeding, 3f, BLUActions.SongOfTorment.Range, player);
            if (dotTarget != null && !MechanicCastGate.ShouldBlock(context, BLUActions.SongOfTorment.CastTime))
            {
                scheduler.PushGcd(ProteusAbilities.SongOfTorment, dotTarget.GameObjectId, priority: 10,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.SongOfTorment.Name;
                        context.Debug.DamageState = "Song of Torment (DoT)";
                    });
            }
        }

        // White Death: instant 400p while Touch of Frost is up, the best filler and the movement filler.
        if (cfg.EnableColdFog
            && context.HasTouchOfFrost
            && context.IsSpellUsable(BLUActions.WhiteDeath.ActionId))
        {
            scheduler.PushGcd(ProteusAbilities.WhiteDeath, target.GameObjectId, priority: 11,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.WhiteDeath.Name;
                    context.Debug.DamageState = "White Death (Touch of Frost)";
                });
        }

        // Own 30s recast: GetCooldownRemaining, since IsActionReady reads not-ready mid-GCD.
        if (cfg.EnableRoseOfDestruction
            && context.IsSpellUsable(BLUActions.TheRoseOfDestruction.ActionId)
            && context.ActionService.GetCooldownRemaining(BLUActions.TheRoseOfDestruction.ActionId) <= 0f
            && !MechanicCastGate.ShouldBlock(context, BLUActions.TheRoseOfDestruction.CastTime)
            && !isMoving)
        {
            scheduler.PushGcd(ProteusAbilities.TheRoseOfDestruction, target.GameObjectId, priority: 12,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.TheRoseOfDestruction.Name;
                    context.Debug.DamageState = "Rose of Destruction";
                });
        }

        // 120s; shares its recast group with Dragon Force and Angel's Snack.
        if (cfg.EnableMatraMagic
            && context.IsSpellUsable(BLUActions.MatraMagic.ActionId)
            && context.ActionService.GetCooldownRemaining(BLUActions.MatraMagic.ActionId) <= 0f
            && targetDistance <= BLUActions.MatraMagic.Range
            && !MatraRecastReserved(context, cfg)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.MatraMagic.CastTime)
            && !isMoving)
        {
            scheduler.PushGcd(ProteusAbilities.MatraMagic, target.GameObjectId, priority: 13,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.MatraMagic.Name;
                    context.Debug.DamageState = "Matra Magic";
                });
        }

        PushSpellbookGcds(context, scheduler, player, target, cfg, isMoving, targetDistance, facingTarget);

        // Cold Fog needs a hit within 5s to convert, so only with an aggroed enemy close and a pack that
        // lives through the 15s payoff. Never inside a Flute window.
        if (cfg.EnableColdFog
            && !context.HasWaxingNocturne
            && !context.HasTouchOfFrost
            && context.IsSpellUsable(BLUActions.ColdFog.ActionId)
            && context.ActionService.GetCooldownRemaining(BLUActions.ColdFog.ActionId) <= 0f
            && context.TargetingService.FindNearestAggroedEnemy(10f, player) != null
            && !(_packTtk.EstimateTtkSeconds() is { } coldFogTtk && coldFogTtk < ColdFogMinTtkSeconds)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.ColdFog.CastTime)
            && !isMoving)
        {
            scheduler.PushGcd(ProteusAbilities.ColdFog, player.GameObjectId, priority: 14,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.ColdFog.Name;
                    context.Debug.DamageState = "Cold Fog (arming White Death)";
                });
        }

        // Bad Breath once per pack (8y self cone); Malodorous on the target marks it done.
        var packCount = context.TargetingService.CountEnemiesInRange(BLUActions.Plaincracker.Radius, player);
        context.Debug.AoeRangeEnemies = packCount;

        if (cfg.EnableBadBreath
            && context.IsSpellUsable(BLUActions.BadBreath.ActionId)
            && packCount >= cfg.AoEMinTargets
            && targetDistance <= BLUActions.BadBreath.Radius
            && facingTarget // self cone: no auto-face
            && !BaseStatusHelper.HasStatus(target, BLUActions.StatusIds.Malodorous)
            && !MechanicCastGate.ShouldBlock(context, BLUActions.BadBreath.CastTime)
            && !isMoving)
        {
            scheduler.PushGcd(ProteusAbilities.BadBreath, player.GameObjectId, priority: 15,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.BadBreath.Name;
                    context.Debug.DamageState = "Bad Breath (pack debuff)";
                });
        }

        PushSpellbookFiller(context, scheduler, player, target, cfg, isMoving, targetDistance, facingTarget,
            UsualFillerScore(context, cfg, packCount, isMoving, targetDistance));

        // Point-blank, so the count is player-anchored.
        if (cfg.EnableAoERotation
            && packCount >= cfg.AoEMinTargets
            && context.IsSpellUsable(BLUActions.Plaincracker.ActionId)
            && !isMoving
            && !MechanicCastGate.ShouldBlock(context, BLUActions.Plaincracker.CastTime))
        {
            var capturedCount = packCount;
            scheduler.PushGcd(ProteusAbilities.Plaincracker, player.GameObjectId, priority: 16,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.Plaincracker.Name;
                    context.Debug.DamageState = $"Plaincracker ({capturedCount} enemies)";
                });
        }

        // Goblin Punch: instant, 3y, 400p under Mighty Guard. Tank/Solo filler and the movement filler
        // for any role in reach.
        if ((context.Role == BluRole.Tank || context.Role == BluRole.Solo || isMoving)
            && !_holdPhysical // physical: it would eat the Whistle/Tingle meant for Triple Trident
            && context.IsSpellUsable(BLUActions.GoblinPunch.ActionId))
        {
            scheduler.PushGcd(ProteusAbilities.GoblinPunch, target.GameObjectId, priority: 17,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.GoblinPunch.Name;
                    context.Debug.DamageState = "Goblin Punch";
                });
        }

        if (!isMoving && !MechanicCastGate.ShouldBlock(context, BLUActions.SonicBoom.CastTime))
        {
            if (context.IsSpellUsable(BLUActions.SonicBoom.ActionId))
            {
                scheduler.PushGcd(ProteusAbilities.SonicBoom, target.GameObjectId, priority: 18,
                    onDispatched: _ =>
                    {
                        context.Debug.PlannedAction = BLUActions.SonicBoom.Name;
                        context.Debug.DamageState = "Sonic Boom";
                    });
            }

            // Fallback when Sonic Boom is not slotted: the starter spell is always there.
            scheduler.PushGcd(ProteusAbilities.WaterCannon, target.GameObjectId, priority: 19,
                onDispatched: _ =>
                {
                    context.Debug.PlannedAction = BLUActions.WaterCannon.Name;
                    context.Debug.DamageState = "Water Cannon (fallback)";
                });
        }

        return false;
    }
}

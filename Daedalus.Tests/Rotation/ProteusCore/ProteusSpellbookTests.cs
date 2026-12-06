using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;
using Daedalus.Rotation.ProteusCore.Helpers;
using Daedalus.Rotation.ProteusCore.Modules;
using Daedalus.Services.Blu;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ProteusCore;

/// <summary>
/// Spellbook wave (2026-12-06): the rest of the Blue Mage spellbook — 1000 Needles, the
/// Whistle → Tingle → Triple Trident setup, the filler ladder, Phantom Flurry's channel, the
/// shared-recast oGCDs, MP recovery, and the tank / healer additions. Each test slots only the
/// spells it is about, the way a real loadout would.
/// </summary>
[Collection("BluStaticState")] // BluCoordinationState is static — serialize with the other Proteus tests
public class ProteusSpellbookTests : IDisposable
{
    public ProteusSpellbookTests() => BluCoordinationState.Reset();
    public void Dispose() => BluCoordinationState.Reset();

    private static readonly uint[] NeedlesKit = [BLUActions.ThousandNeedles.ActionId, BLUActions.SonicBoom.ActionId];

    // ── 1000 Needles ────────────────────────────────────────────────────────

    [Fact]
    public void ThousandNeedles_Cast_WhenItKillsAHealthyTarget()
    {
        var h = new Harness(usable: NeedlesKit);
        h.SetEnemyHp(900, 1000);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        var needles = gcd.Single(c => c.Behavior == ProteusAbilities.ThousandNeedles);
        Assert.Equal(h.Context.Player.GameObjectId, needles.TargetId); // self-anchored
        var filler = gcd.First(c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.True(needles.Priority < filler.Priority, "1000 Needles must outrank the filler when it kills");
    }

    [Fact]
    public void ThousandNeedles_NotCast_WhenTheSplitShareWillNotKill()
    {
        // 3 enemies inside 4y share the 1,000 → 333 each, the target has 900.
        var h = new Harness(packCount: 3, usable: NeedlesKit);
        h.SetEnemyHp(900, 1000);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ThousandNeedles);
    }

    [Fact]
    public void ThousandNeedles_NotCast_OnATargetItCannotKill()
    {
        var h = new Harness(usable: NeedlesKit);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false); // 100,000 HP

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ThousandNeedles);
    }

    [Fact]
    public void ThousandNeedles_NotCast_ToFinishAnAlmostDeadTarget()
    {
        // 900 HP left of 50,000: a filler finishes it faster than a 6s cast.
        var h = new Harness(usable: NeedlesKit);
        h.SetEnemyHp(900, 50000);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ThousandNeedles);
    }

    [Fact]
    public void ThousandNeedles_NotCast_WhileMoving_OrToggledOff()
    {
        var moving = new Harness(usable: NeedlesKit);
        moving.SetEnemyHp(900, 1000);
        moving.Damage.CollectCandidates(moving.Context, moving.Scheduler, isMoving: true);
        Assert.DoesNotContain(moving.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ThousandNeedles);

        var off = new Harness(usable: NeedlesKit);
        off.SetEnemyHp(900, 1000);
        off.Config.BlueMage.EnableThousandNeedles = false;
        off.Damage.CollectCandidates(off.Context, off.Scheduler, isMoving: false);
        Assert.DoesNotContain(off.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ThousandNeedles);
    }

    // ── Whistle → Tingle → Triple Trident ───────────────────────────────────

    private static readonly uint[] TridentKit =
    [
        BLUActions.Whistle.ActionId, BLUActions.Tingle.ActionId, BLUActions.TripleTrident.ActionId,
        BLUActions.GoblinPunch.ActionId, BLUActions.SharpenedKnife.ActionId, BLUActions.SonicBoom.ActionId,
    ];

    [Fact]
    public void PhysicalBurst_StartsWithWhistle()
    {
        var h = new Harness(usable: TridentKit);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.Whistle);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.Tingle);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.TripleTrident);
    }

    [Fact]
    public void PhysicalBurst_TingleFollowsWhistle()
    {
        var h = new Harness(usable: TridentKit);
        Mock.Get(h.Context).Setup(x => x.HasHarmonized).Returns(true);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.Tingle);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.Whistle);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.TripleTrident);
    }

    [Fact]
    public void PhysicalBurst_TridentWhenBothBuffsAreUp()
    {
        var h = new Harness(usable: TridentKit);
        Mock.Get(h.Context).Setup(x => x.HasHarmonized).Returns(true);
        Mock.Get(h.Context).Setup(x => x.HasTingling).Returns(true);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.TripleTrident);
    }

    [Fact]
    public void PhysicalBurst_HoldsEveryOtherPhysicalSpell_WhileABuffIsArmed()
    {
        // Tank role would normally Goblin Punch, and Sharpened Knife is a ladder spell: both
        // are physical and would eat the Whistle meant for the Trident.
        var h = new Harness(role: BluRole.Tank, usable: TridentKit);
        Mock.Get(h.Context).Setup(x => x.HasHarmonized).Returns(true);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.GoblinPunch);
        Assert.DoesNotContain(gcd, c => c.Behavior.Action.ActionId == BLUActions.SharpenedKnife.ActionId);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom); // the magic filler still runs
    }

    [Fact]
    public void PhysicalBurst_NotStarted_WhileTridentIsFarFromReady()
    {
        var h = new Harness(usable: TridentKit);
        h.ActionService.Setup(x => x.GetCooldownRemaining(BLUActions.TripleTrident.ActionId)).Returns(40f);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Whistle);
    }

    // ── Filler ladder ───────────────────────────────────────────────────────

    [Fact]
    public void Filler_CarriesTheRotation_WhenItIsTheOnlyDamageSpellSlotted()
    {
        var h = new Harness(usable: [BLUActions.FlameThrower.ActionId]);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var flame = h.Scheduler.InspectGcdQueue()
            .Single(c => c.Behavior.Action.ActionId == BLUActions.FlameThrower.ActionId);
        Assert.Equal(h.Context.Player.GameObjectId, flame.TargetId); // cone: cast on self
    }

    [Fact]
    public void Filler_SimilarPotency_StaysBehindSonicBoom()
    {
        // 220 potency behind a 2s cast is not worth giving up Sonic Boom's weave window.
        var h = new Harness(usable: [BLUActions.Reflux.ActionId, BLUActions.SonicBoom.ActionId]);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        var reflux = gcd.Single(c => c.Behavior.Action.ActionId == BLUActions.Reflux.ActionId);
        var boom = gcd.Single(c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.True(boom.Priority < reflux.Priority);
    }

    [Fact]
    public void Filler_SplashSpell_OutranksSonicBoom_OnTwoEnemies()
    {
        // Two enemies is below Plaincracker's threshold, but Choco Meteor's splash is worth 300.
        var h = new Harness(usable: [BLUActions.ChocoMeteor.ActionId, BLUActions.SonicBoom.ActionId]);
        h.Targeting.Setup(x => x.CountEnemiesInRangeOfTarget(
                It.IsAny<float>(), It.IsAny<IBattleNpc>(), It.IsAny<IPlayerCharacter>()))
            .Returns(2);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        var meteor = gcd.Single(c => c.Behavior.Action.ActionId == BLUActions.ChocoMeteor.ActionId);
        var boom = gcd.Single(c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.True(meteor.Priority < boom.Priority);
        Assert.Equal(h.Enemy.Object.GameObjectId, meteor.TargetId);
    }

    [Fact]
    public void Filler_NothingWhileMoving_AndNothingWhenToggledOff()
    {
        var moving = new Harness(usable: [BLUActions.FlameThrower.ActionId]);
        moving.Damage.CollectCandidates(moving.Context, moving.Scheduler, isMoving: true);
        Assert.Empty(moving.Scheduler.InspectGcdQueue());

        var off = new Harness(usable: [BLUActions.FlameThrower.ActionId]);
        off.Config.BlueMage.EnableSpellbookFillers = false;
        off.Damage.CollectCandidates(off.Context, off.Scheduler, isMoving: false);
        Assert.DoesNotContain(off.Scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == BLUActions.FlameThrower.ActionId);
    }

    [Fact]
    public void Filler_JumpSpell_OnlyFromCloseRange()
    {
        var far = new Harness(usable: [BLUActions.FlyingFrenzy.ActionId]);
        far.Enemy.Setup(x => x.Position).Returns(new Vector3(0, 0, 15));
        far.Damage.CollectCandidates(far.Context, far.Scheduler, isMoving: false);
        Assert.DoesNotContain(far.Scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == BLUActions.FlyingFrenzy.ActionId);

        var near = new Harness(usable: [BLUActions.FlyingFrenzy.ActionId]);
        near.Enemy.Setup(x => x.Position).Returns(new Vector3(0, 0, 5));
        near.Damage.CollectCandidates(near.Context, near.Scheduler, isMoving: false);
        Assert.Contains(near.Scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == BLUActions.FlyingFrenzy.ActionId);
    }

    [Fact]
    public void FillerScore_ChargesLongCasts_AndAppliesFalloff()
    {
        Assert.Equal(220f, BluSpellbookFillers.Score(BLUActions.Reflux, 1));            // 2s cast: a full GCD
        Assert.Equal(220f * 2.5f / 3f, BluSpellbookFillers.Score(BLUActions.PerpetualRay, 1), 3); // 3s cast
        Assert.Equal(200f * 2f, BluSpellbookFillers.Score(BLUActions.ChocoMeteor, 3));  // 100% + 50% + 50%
        Assert.Equal(140f * 3f, BluSpellbookFillers.Score(BLUActions.Stotram, 3, falloff: false));
        Assert.Equal(0f, BluSpellbookFillers.Score(BLUActions.Reflux, 0));
    }

    [Fact]
    public void FillerCatalog_IsWellFormed()
    {
        var ids = BluSpellbookFillers.All.Select(s => s.Behavior.Action.ActionId).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.All(BluSpellbookFillers.All,
            s => Assert.True(s.Behavior.Action.DamagePotency > 0, s.Behavior.Action.Name));
        // Anything that counts enemies needs a radius; anything cast at an enemy needs a range.
        Assert.All(BluSpellbookFillers.All, s =>
        {
            var selfAnchored = s.Shape is BluFillerShape.SelfCircle or BluFillerShape.SelfCone;
            if (selfAnchored || s.Shape == BluFillerShape.TargetCircle)
                Assert.True(s.Behavior.Action.Radius > 0f, s.Behavior.Action.Name);
            if (!selfAnchored)
                Assert.True(s.Behavior.Action.Range > 0f, s.Behavior.Action.Name);
        });
        Assert.Equal(1, BluSpellbookFillers.ConeHits(1));
        Assert.Equal(3, BluSpellbookFillers.ConeHits(5)); // the one we face + half of the other four
    }

    // ── Phantom Flurry ──────────────────────────────────────────────────────

    [Fact]
    public void PhantomFlurry_WhileChanneling_NothingElseIsQueued()
    {
        var h = new Harness(); // every spell slotted
        Mock.Get(h.Context).Setup(x => x.HasPhantomFlurry).Returns(true);
        Mock.Get(h.Context).Setup(x => x.PhantomFlurryRemaining).Returns(3.5f);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Empty(h.Scheduler.InspectGcdQueue());
        Assert.Empty(h.Scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void PhantomFlurry_Finisher_PressedInTheLastSecond()
    {
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasPhantomFlurry).Returns(true);
        Mock.Get(h.Context).Setup(x => x.PhantomFlurryRemaining).Returns(0.8f);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Empty(h.Scheduler.InspectGcdQueue());
        var only = Assert.Single(h.Scheduler.InspectOgcdQueue());
        Assert.Equal(ProteusAbilities.PhantomFlurryFinisher, only.Behavior);
    }

    [Fact]
    public void PhantomFlurry_Started_WhenNoMoonFluteIsSlotted()
    {
        var h = new Harness(usable: [BLUActions.PhantomFlurry.ActionId, BLUActions.SonicBoom.ActionId]);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var flurry = h.Scheduler.InspectOgcdQueue().Single(c => c.Behavior == ProteusAbilities.PhantomFlurry);
        Assert.Equal(h.Context.Player.GameObjectId, flurry.TargetId);
    }

    [Fact]
    public void PhantomFlurry_SavedForTheFluteWindow_WhenMoonFluteIsInPlay()
    {
        var h = new Harness(usable:
            [BLUActions.PhantomFlurry.ActionId, BLUActions.MoonFlute.ActionId, BLUActions.SonicBoom.ActionId]);
        h.Config.BlueMage.EnableMoonFlute = true;

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.PhantomFlurry);
    }

    [Fact]
    public void PhantomFlurry_NotStarted_WhileMoving()
    {
        var h = new Harness(usable: [BLUActions.PhantomFlurry.ActionId, BLUActions.SonicBoom.ActionId]);
        Mock.Get(h.Context).Setup(x => x.IsMoving).Returns(true);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: true);

        Assert.DoesNotContain(h.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.PhantomFlurry);
    }

    // ── oGCDs ───────────────────────────────────────────────────────────────

    [Fact]
    public void Ogcds_SlottedOnesAreWeaved()
    {
        var h = new Harness(usable:
        [
            BLUActions.BeingMortal.ActionId, BLUActions.SeaShanty.ActionId, BLUActions.ShockStrike.ActionId,
            BLUActions.Quasar.ActionId, BLUActions.Nightbloom.ActionId, BLUActions.SonicBoom.ActionId,
        ]);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var ogcd = h.Scheduler.InspectOgcdQueue();
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.BeingMortal);
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.SeaShanty);
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.ShockStrike);
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.Quasar);
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.Nightbloom);
    }

    [Fact]
    public void Ogcds_Eruption_OnlyWhenFeatherRainIsNotSlotted()
    {
        // They share a recast, and Feather Rain adds a DoT.
        var both = new Harness(usable: [BLUActions.Eruption.ActionId, BLUActions.FeatherRain.ActionId]);
        both.Damage.CollectCandidates(both.Context, both.Scheduler, isMoving: false);
        Assert.DoesNotContain(both.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.Eruption);

        var alone = new Harness(usable: [BLUActions.Eruption.ActionId]);
        alone.Damage.CollectCandidates(alone.Context, alone.Scheduler, isMoving: false);
        Assert.Contains(alone.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.Eruption);
    }

    [Fact]
    public void Ogcds_JKick_OnlyFromCloseRange()
    {
        var far = new Harness(usable: [BLUActions.JKick.ActionId]);
        far.Enemy.Setup(x => x.Position).Returns(new Vector3(0, 0, 20));
        far.Damage.CollectCandidates(far.Context, far.Scheduler, isMoving: false);
        Assert.DoesNotContain(far.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.JKick);

        var near = new Harness(usable: [BLUActions.JKick.ActionId]);
        near.Enemy.Setup(x => x.Position).Returns(new Vector3(0, 0, 5));
        near.Damage.CollectCandidates(near.Context, near.Scheduler, isMoving: false);
        Assert.Contains(near.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.JKick);
    }

    [Fact]
    public void Ogcds_JKick_ToggleIsOnTheBehavior_SoNoJumpsMeansNoJKick()
    {
        var cfg = new Configuration();
        Assert.True(ProteusAbilities.JKick.Toggle!(cfg));

        cfg.BlueMage.EnableJumpAttacks = false;
        Assert.False(ProteusAbilities.JKick.Toggle!(cfg));
        Assert.True(ProteusAbilities.Quasar.Toggle!(cfg)); // its shared-recast partner stays put, stays on
    }

    [Fact]
    public void Ogcds_PhysicalOnes_HeldWhileTheTridentIsBeingSetUp()
    {
        var h = new Harness(usable:
        [
            BLUActions.MountainBuster.ActionId, BLUActions.JKick.ActionId, BLUActions.TripleTrident.ActionId,
            BLUActions.Whistle.ActionId, BLUActions.SonicBoom.ActionId,
        ]);
        Mock.Get(h.Context).Setup(x => x.HasHarmonized).Returns(true);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var ogcd = h.Scheduler.InspectOgcdQueue();
        Assert.DoesNotContain(ogcd, c => c.Behavior == ProteusAbilities.MountainBuster);
        Assert.DoesNotContain(ogcd, c => c.Behavior == ProteusAbilities.JKick);
    }

    // ── Utility GCDs ────────────────────────────────────────────────────────

    [Fact]
    public void FlyingSardine_InterruptsAnInterruptibleCast_Only()
    {
        uint[] kit = [BLUActions.FlyingSardine.ActionId, BLUActions.SonicBoom.ActionId];

        var h = new Harness(usable: kit);
        h.Enemy.Setup(x => x.IsCasting).Returns(true);
        h.Enemy.Setup(x => x.IsCastInterruptible).Returns(true);
        h.Enemy.Setup(x => x.CurrentCastTime).Returns(1.0f);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FlyingSardine);

        var plain = new Harness(usable: kit);
        plain.Enemy.Setup(x => x.IsCasting).Returns(true);
        plain.Enemy.Setup(x => x.IsCastInterruptible).Returns(false);
        plain.Enemy.Setup(x => x.CurrentCastTime).Returns(1.0f);
        plain.Damage.CollectCandidates(plain.Context, plain.Scheduler, isMoving: false);
        Assert.DoesNotContain(plain.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FlyingSardine);
    }

    [Fact]
    public void OffGuard_NotWorthAGcd_Solo_ButCastInsideAFluteWindow()
    {
        uint[] kit = [BLUActions.OffGuard.ActionId, BLUActions.SonicBoom.ActionId];

        var solo = new Harness(usable: kit);
        solo.Damage.CollectCandidates(solo.Context, solo.Scheduler, isMoving: false);
        Assert.DoesNotContain(solo.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.OffGuard);

        var waxing = new Harness(usable: kit);
        Mock.Get(waxing.Context).Setup(x => x.HasWaxingNocturne).Returns(true);
        waxing.Damage.CollectCandidates(waxing.Context, waxing.Scheduler, isMoving: false);
        Assert.Contains(waxing.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.OffGuard);
    }

    [Fact]
    public void MpRecovery_BloodDrainReplacesTheFiller_OnlyWhenMpIsLow()
    {
        uint[] kit = [BLUActions.BloodDrain.ActionId, BLUActions.SonicBoom.ActionId];

        var low = new Harness(usable: kit);
        Mock.Get(low.Context).Setup(x => x.MaxMp).Returns(10000);
        Mock.Get(low.Context).Setup(x => x.CurrentMp).Returns(2000);
        low.Damage.CollectCandidates(low.Context, low.Scheduler, isMoving: false);
        var gcd = low.Scheduler.InspectGcdQueue();
        var drain = gcd.Single(c => c.Behavior == ProteusAbilities.BloodDrain);
        Assert.True(drain.Priority < gcd.Single(c => c.Behavior == ProteusAbilities.SonicBoom).Priority);

        var full = new Harness(usable: kit);
        Mock.Get(full.Context).Setup(x => x.MaxMp).Returns(10000);
        full.Damage.CollectCandidates(full.Context, full.Scheduler, isMoving: false);
        Assert.DoesNotContain(full.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BloodDrain);
    }

    [Fact]
    public void MpRecovery_MagicHammer_HeldAtFullMp_SoTheRefundIsNotWasted()
    {
        uint[] kit = [BLUActions.MagicHammer.ActionId, BLUActions.SonicBoom.ActionId];

        var full = new Harness(usable: kit);
        Mock.Get(full.Context).Setup(x => x.MaxMp).Returns(10000);
        full.Damage.CollectCandidates(full.Context, full.Scheduler, isMoving: false);
        Assert.DoesNotContain(full.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MagicHammer);

        var spent = new Harness(usable: kit);
        Mock.Get(spent.Context).Setup(x => x.MaxMp).Returns(10000);
        Mock.Get(spent.Context).Setup(x => x.CurrentMp).Returns(8000);
        spent.Damage.CollectCandidates(spent.Context, spent.Scheduler, isMoving: false);
        Assert.Contains(spent.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MagicHammer);
    }

    [Fact]
    public void WingedReprobation_ChainsWhileOffCooldown_ThenSpendsRedemption()
    {
        uint[] kit =
        [
            BLUActions.WingedReprobation.ActionId, BLUActions.ConvictionMarcato.ActionId,
            BLUActions.SonicBoom.ActionId,
        ];

        var ready = new Harness(usable: kit);
        ready.Damage.CollectCandidates(ready.Context, ready.Scheduler, isMoving: false);
        Assert.Contains(ready.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WingedReprobation);

        var spent = new Harness(usable: kit);
        spent.ActionService.Setup(x => x.GetCooldownRemaining(BLUActions.WingedReprobation.ActionId)).Returns(60f);
        Mock.Get(spent.Context).Setup(x => x.HasWingedRedemption).Returns(true);
        spent.Damage.CollectCandidates(spent.Context, spent.Scheduler, isMoving: false);
        var gcd = spent.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.WingedReprobation);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.ConvictionMarcatoRedeemed);
    }

    [Fact]
    public void WildRage_IsOptIn()
    {
        uint[] kit = [BLUActions.WildRage.ActionId, BLUActions.SonicBoom.ActionId];

        var h = new Harness(packCount: 3, partySize: 4, usable: kit);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WildRage);

        var on = new Harness(packCount: 3, partySize: 4, usable: kit);
        on.Config.BlueMage.EnableWildRage = true;
        on.Damage.CollectCandidates(on.Context, on.Scheduler, isMoving: false);
        Assert.Contains(on.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WildRage);
    }

    [Fact]
    public void HydroPull_GathersASpreadPack_ForTheFreeze()
    {
        var h = new Harness(usable:
        [
            BLUActions.HydroPull.ActionId, BLUActions.TheRamsVoice.ActionId,
            BLUActions.Ultravibration.ActionId, BLUActions.SonicBoom.ActionId,
        ]);
        h.Config.BlueMage.UltravibrationMinTargets = 3;
        h.Targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((float radius, IPlayerCharacter _) => radius >= 15f ? 4 : 1);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        var pull = gcd.First(c => c.Behavior == ProteusAbilities.HydroPull);
        Assert.Equal(6, pull.Priority);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.TheRamsVoice); // not stacked yet
    }

    [Fact]
    public void MatraMagic_RecastKeptForDragonForce_OnATank()
    {
        uint[] kit = [BLUActions.MatraMagic.ActionId, BLUActions.DragonForce.ActionId, BLUActions.SonicBoom.ActionId];

        var tank = new Harness(role: BluRole.Tank, usable: kit);
        tank.Damage.CollectCandidates(tank.Context, tank.Scheduler, isMoving: false);
        Assert.DoesNotContain(tank.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MatraMagic);

        var dps = new Harness(role: BluRole.Dps, usable: kit);
        dps.Damage.CollectCandidates(dps.Context, dps.Scheduler, isMoving: false);
        Assert.Contains(dps.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MatraMagic);
    }

    // ── Chelonian Gate / channel locks ──────────────────────────────────────

    [Fact]
    public void ChelonianGate_Up_DamageAndBuffsHold()
    {
        var h = new Harness(role: BluRole.Tank);
        Mock.Get(h.Context).Setup(x => x.HasChelonianGate).Returns(true);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Empty(h.Scheduler.InspectGcdQueue());
        Assert.Empty(h.Scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void Buff_UpkeepRuns_WhenNoChannelIsUp()
    {
        // Baseline for the lock tests: the same harness does queue upkeep when nothing is channeling.
        var h = new Harness(role: BluRole.Tank);

        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.NotEmpty(h.Scheduler.InspectGcdQueue());
    }

    // ── Mitigation ──────────────────────────────────────────────────────────

    [Fact]
    public void DragonForce_CastIntoAForecastTankbuster()
    {
        var h = new Harness(role: BluRole.Tank, usable: [BLUActions.DragonForce.ActionId]);
        BluCoordinationState.NextTankbusterInSeconds = 4f;

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.DragonForce);
    }

    [Fact]
    public void DragonForce_NotCast_AtFullHealthWithNothingComing()
    {
        var h = new Harness(role: BluRole.Tank, usable: [BLUActions.DragonForce.ActionId]);

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.DragonForce);
    }

    [Fact]
    public void DragonForce_AndForceField_CastAtLowHp()
    {
        var h = new Harness(role: BluRole.Solo, playerHpPercent: 35,
            usable: [BLUActions.DragonForce.ActionId, BLUActions.ForceField.ActionId]);
        h.Config.BlueMage.DiamondbackHpPercent = 20; // low-HP trigger = 40%

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.DragonForce);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.ForceField);
    }

    [Fact]
    public void TankCooldowns_NotForDpsRole()
    {
        var h = new Harness(role: BluRole.Dps, packCount: 4, playerHpPercent: 20,
            usable: [BLUActions.DragonForce.ActionId, BLUActions.ForceField.ActionId, BLUActions.Schiltron.ActionId]);
        BluCoordinationState.NextTankbusterInSeconds = 2f;

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Empty(h.Scheduler.InspectGcdQueue());
    }

    [Fact]
    public void ChelonianGate_TankRoleOnly_AndOnlyRightBeforeTheHit()
    {
        var early = new Harness(role: BluRole.Tank, usable: [BLUActions.ChelonianGate.ActionId]);
        BluCoordinationState.NextTankbusterInSeconds = 4.5f;
        early.Mitigation.CollectCandidates(early.Context, early.Scheduler, isMoving: false);
        Assert.DoesNotContain(early.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ChelonianGate);

        var onTime = new Harness(role: BluRole.Tank, usable: [BLUActions.ChelonianGate.ActionId]);
        BluCoordinationState.NextTankbusterInSeconds = 3f;
        onTime.Mitigation.CollectCandidates(onTime.Context, onTime.Scheduler, isMoving: false);
        Assert.Contains(onTime.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ChelonianGate);

        var solo = new Harness(role: BluRole.Solo, usable: [BLUActions.ChelonianGate.ActionId]);
        solo.Mitigation.CollectCandidates(solo.Context, solo.Scheduler, isMoving: false);
        Assert.DoesNotContain(solo.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ChelonianGate);
    }

    [Fact]
    public void ChelonianGate_Up_OnlyDivineCataractOnceTranceProcs()
    {
        uint[] kit = [BLUActions.ChelonianGate.ActionId, BLUActions.DragonForce.ActionId, BLUActions.Schiltron.ActionId];

        var holding = new Harness(role: BluRole.Tank, packCount: 4, usable: kit);
        Mock.Get(holding.Context).Setup(x => x.HasChelonianGate).Returns(true);
        BluCoordinationState.NextTankbusterInSeconds = 2f;
        holding.Mitigation.CollectCandidates(holding.Context, holding.Scheduler, isMoving: false);
        Assert.Empty(holding.Scheduler.InspectGcdQueue());

        var trance = new Harness(role: BluRole.Tank, packCount: 4, usable: kit);
        Mock.Get(trance.Context).Setup(x => x.HasChelonianGate).Returns(true);
        Mock.Get(trance.Context).Setup(x => x.HasAuspiciousTrance).Returns(true);
        trance.Mitigation.CollectCandidates(trance.Context, trance.Scheduler, isMoving: false);
        var only = Assert.Single(trance.Scheduler.InspectGcdQueue());
        Assert.Equal(ProteusAbilities.DivineCataract, only.Behavior);
    }

    [Fact]
    public void CounterBuff_SchiltronFirst_IceSpikesOtherwise_OnlyWithAPack()
    {
        var both = new Harness(role: BluRole.Tank, packCount: 3,
            usable: [BLUActions.Schiltron.ActionId, BLUActions.IceSpikes.ActionId]);
        both.Mitigation.CollectCandidates(both.Context, both.Scheduler, isMoving: false);
        Assert.Contains(both.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Schiltron);
        Assert.DoesNotContain(both.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.IceSpikes);

        var spikes = new Harness(role: BluRole.Tank, packCount: 3, usable: [BLUActions.IceSpikes.ActionId]);
        spikes.Mitigation.CollectCandidates(spikes.Context, spikes.Scheduler, isMoving: false);
        Assert.Contains(spikes.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.IceSpikes);

        var single = new Harness(role: BluRole.Tank, packCount: 1, usable: [BLUActions.Schiltron.ActionId]);
        single.Mitigation.CollectCandidates(single.Context, single.Scheduler, isMoving: false);
        Assert.Empty(single.Scheduler.InspectGcdQueue());
    }

    // ── Healing ─────────────────────────────────────────────────────────────

    [Fact]
    public void AngelsSnack_HealerRole_WhenThePartyIsHurt()
    {
        var hurt = new Harness(role: BluRole.Healer, usable: [BLUActions.AngelsSnack.ActionId]);
        Mock.Get(hurt.Context).Setup(x => x.PartyHealthMetrics).Returns((0.70f, 0.50f, 3));
        hurt.Healing.CollectCandidates(hurt.Context, hurt.Scheduler, isMoving: false);
        Assert.Contains(hurt.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.AngelsSnack);

        var fine = new Harness(role: BluRole.Healer, usable: [BLUActions.AngelsSnack.ActionId]);
        Mock.Get(fine.Context).Setup(x => x.PartyHealthMetrics).Returns((0.95f, 0.90f, 2));
        fine.Healing.CollectCandidates(fine.Context, fine.Scheduler, isMoving: false);
        Assert.DoesNotContain(fine.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.AngelsSnack);
    }

    [Fact]
    public void AngelsSnack_NotForDpsRole_AndNotWhileMoving()
    {
        var dps = new Harness(role: BluRole.Dps, usable: [BLUActions.AngelsSnack.ActionId]);
        Mock.Get(dps.Context).Setup(x => x.PartyHealthMetrics).Returns((0.50f, 0.30f, 4));
        dps.Healing.CollectCandidates(dps.Context, dps.Scheduler, isMoving: false);
        Assert.Empty(dps.Scheduler.InspectGcdQueue());

        var moving = new Harness(role: BluRole.Healer, usable: [BLUActions.AngelsSnack.ActionId]);
        Mock.Get(moving.Context).Setup(x => x.PartyHealthMetrics).Returns((0.50f, 0.30f, 4));
        moving.Healing.CollectCandidates(moving.Context, moving.Scheduler, isMoving: true);
        Assert.Empty(moving.Scheduler.InspectGcdQueue());
    }

    [Fact]
    public void Stotram_HealsOnlyUnderTheHealerMimicry()
    {
        var mimic = new Harness(role: BluRole.Healer, usable: [BLUActions.Stotram.ActionId]);
        Mock.Get(mimic.Context).Setup(x => x.PartyHealthMetrics).Returns((0.75f, 0.60f, 2));
        Mock.Get(mimic.Context).Setup(x => x.HasHealerMimicry).Returns(true);
        mimic.Healing.CollectCandidates(mimic.Context, mimic.Scheduler, isMoving: false);
        Assert.Contains(mimic.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.StotramHeal);

        var none = new Harness(role: BluRole.Healer, usable: [BLUActions.Stotram.ActionId]);
        Mock.Get(none.Context).Setup(x => x.PartyHealthMetrics).Returns((0.75f, 0.60f, 2));
        none.Healing.CollectCandidates(none.Context, none.Scheduler, isMoving: false);
        Assert.DoesNotContain(none.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.StotramHeal);
    }

    [Fact]
    public void Stotram_IsAnAttack_WithoutTheHealerMimicry_AndNotOneWithIt()
    {
        var attack = new Harness(usable: [BLUActions.Stotram.ActionId]);
        attack.Damage.CollectCandidates(attack.Context, attack.Scheduler, isMoving: false);
        Assert.Contains(attack.Scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == BLUActions.Stotram.ActionId);

        var heal = new Harness(usable: [BLUActions.Stotram.ActionId]);
        Mock.Get(heal.Context).Setup(x => x.HasHealerMimicry).Returns(true);
        heal.Damage.CollectCandidates(heal.Context, heal.Scheduler, isMoving: false);
        Assert.DoesNotContain(heal.Scheduler.InspectGcdQueue(),
            c => c.Behavior.Action.ActionId == BLUActions.Stotram.ActionId);
    }

    [Fact]
    public void Rehydration_AnyRole_AtLowHp_WhenWhiteWindIsNotSlotted()
    {
        var low = new Harness(role: BluRole.Dps, playerHpPercent: 30, usable: [BLUActions.Rehydration.ActionId]);
        low.Healing.CollectCandidates(low.Context, low.Scheduler, isMoving: false);
        Assert.Contains(low.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Rehydration);

        var healthy = new Harness(role: BluRole.Dps, playerHpPercent: 80, usable: [BLUActions.Rehydration.ActionId]);
        healthy.Healing.CollectCandidates(healthy.Context, healthy.Scheduler, isMoving: false);
        Assert.Empty(healthy.Scheduler.InspectGcdQueue());

        var withWind = new Harness(role: BluRole.Dps, playerHpPercent: 30,
            usable: [BLUActions.Rehydration.ActionId, BLUActions.WhiteWind.ActionId]);
        withWind.Healing.CollectCandidates(withWind.Context, withWind.Scheduler, isMoving: false);
        Assert.DoesNotContain(withWind.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Rehydration);
    }

    // ── Sheet data ──────────────────────────────────────────────────────────

    [Fact]
    public void SpellData_MatchesTheClientSheet_ForTheGimmickSpells()
    {
        Assert.Equal(11397u, BLUActions.ThousandNeedles.ActionId);
        Assert.Equal(6.0f, BLUActions.ThousandNeedles.CastTime);
        Assert.Equal(4f, BLUActions.ThousandNeedles.Radius);
        Assert.Equal(23288u, BLUActions.PhantomFlurry.ActionId);
        Assert.Equal(23289u, BLUActions.PhantomFlurryFinisher.ActionId);
        Assert.Equal(23273u, BLUActions.ChelonianGate.ActionId);
        Assert.Equal(23274u, BLUActions.DivineCataract.ActionId);
        Assert.Equal(23264u, BLUActions.TripleTrident.ActionId);
        Assert.Equal(2118u, BLUActions.StatusIds.Harmonized);
        Assert.Equal(2492u, BLUActions.StatusIds.Tingling);
        Assert.Equal(2502u, BLUActions.StatusIds.PhantomFlurry);
    }

    // ── Harness ─────────────────────────────────────────────────────────────

    private sealed class Harness
    {
        public IProteusContext Context { get; }
        public Daedalus.Rotation.Common.Scheduling.RotationScheduler Scheduler { get; }
        public DamageModule Damage { get; } = new();
        public BuffModule Buff { get; } = new();
        public HealingModule Healing { get; } = new();
        public MitigationModule Mitigation { get; } = new();
        public Mock<ITargetingService> Targeting { get; }
        public Mock<Daedalus.Services.Action.IActionService> ActionService { get; }
        public Mock<IBattleNpc> Enemy { get; }
        public Configuration Config { get; }

        /// <param name="usable">The slotted spells; null slots the whole spellbook.</param>
        public Harness(
            BluRole role = BluRole.Dps, int packCount = 1, int partySize = 0, int playerHpPercent = 100,
            uint[]? usable = null)
        {
            Config = new Configuration();
            Config.BlueMage.Role = role;

            Enemy = new Mock<IBattleNpc>();
            Enemy.Setup(x => x.GameObjectId).Returns(4242UL);
            Enemy.Setup(x => x.CurrentHp).Returns(100000u);
            Enemy.Setup(x => x.MaxHp).Returns(100000u);

            Targeting = MockBuilders.CreateMockTargetingService();
            Targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
            Targeting.Setup(x => x.FindEnemy(
                    It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
                .Returns(Enemy.Object);
            Targeting.Setup(x => x.FindEnemyNeedingDot(
                    It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
                .Returns((IBattleNpc?)null);
            Targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
                .Returns(packCount);

            ActionService = MockBuilders.CreateMockActionService();
            ActionService.Setup(x => x.IsActionLearned(It.IsAny<uint>())).Returns(true);
            ActionService.Setup(x => x.GcdRemaining).Returns(1.2f); // mid-roll: weave slots open

            var hp = (uint)(100000L * playerHpPercent / 100);
            var player = MockBuilders.CreateMockPlayerCharacter(level: 80, currentHp: hp, maxHp: 100000);

            var objectTable = MockBuilders.CreateMockObjectTable();
            var partyList = MockBuilders.CreateMockPartyList(length: partySize);

            var slotted = usable == null ? null : new HashSet<uint>(usable);

            var mock = new Mock<IProteusContext>();
            mock.Setup(x => x.Player).Returns(player.Object);
            mock.Setup(x => x.InCombat).Returns(true);
            mock.Setup(x => x.Configuration).Returns(Config);
            mock.Setup(x => x.ActionService).Returns(ActionService.Object);
            mock.Setup(x => x.TargetingService).Returns(Targeting.Object);
            mock.Setup(x => x.Role).Returns(role);
            mock.Setup(x => x.HasCorrectMimicry).Returns(true);
            mock.Setup(x => x.IsSpellUsable(It.IsAny<uint>()))
                .Returns((uint id) => slotted == null || slotted.Contains(id));
            mock.Setup(x => x.CurrentMp).Returns(10000);
            mock.Setup(x => x.PartyHealthMetrics).Returns((1f, 1f, 0));
            mock.Setup(x => x.Debug).Returns(new ProteusDebugState());
            mock.Setup(x => x.PartyList).Returns(partyList.Object);
            mock.Setup(x => x.ObjectTable).Returns(objectTable.Object);
            mock.Setup(x => x.PartyHelper).Returns(new CasterPartyHelper(objectTable.Object, partyList.Object));
            mock.Setup(x => x.DebuffDetectionService).Returns(MockBuilders.CreateMockDebuffDetectionService().Object);

            Context = mock.Object;
            Scheduler = SchedulerFactory.CreateForTest(actionService: ActionService, config: Config);
        }

        public void SetEnemyHp(uint current, uint max)
        {
            Enemy.Setup(x => x.CurrentHp).Returns(current);
            Enemy.Setup(x => x.MaxHp).Returns(max);
        }
    }
}

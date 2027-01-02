using System;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;
using Daedalus.Rotation.ProteusCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ProteusCore;

[Collection("BluStaticState")] // BluMimicryCommand is static, so serialize with ProteusTests
public class ProteusLoadoutWave2Tests
{
    [Fact]
    public void Damage_BristlePrecedesBreathOfMagic_WhenNoBoost()
    {
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        var bristle = gcd.First(c => c.Behavior == ProteusAbilities.Bristle);
        var bom = gcd.First(c => c.Behavior == ProteusAbilities.BreathOfMagic);
        Assert.True(bristle.Priority < bom.Priority, "Bristle must win the GCD before the DoT");
    }

    [Fact]
    public void Damage_BoostActive_SkipsBristle_DoTStillPushed()
    {
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasBoost).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.Bristle);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.BreathOfMagic);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.MortalFlame);
    }

    [Fact]
    public void Damage_BoostArmed_HoldsEverythingButTheDot()
    {
        // The next offensive spell of any kind eats Bristle's boost, so filler and weaves wait for the DoT.
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasBoost).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.BreathOfMagic);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.TheRoseOfDestruction);
        Assert.Empty(h.Scheduler.InspectOgcdQueue()); // weaves are spells too
    }

    [Fact]
    public void Damage_BristleInFlight_HoldsWeaves_BeforeBoostExists()
    {
        // Boost appears when Bristle's cast ends; a weave pushed during the cast would land after and eat it.
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.NotEmpty(h.Scheduler.InspectOgcdQueue()); // pre-Bristle: weaves flow

        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.Bristle).OnDispatched!(h.Context);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false); // HasBoost still false, cast in flight

        Assert.Empty(h.Scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void Damage_BoostHold_Releases_AfterDotLands()
    {
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasBoost).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.BreathOfMagic).OnDispatched!(h.Context);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.MortalFlame).OnDispatched!(h.Context);

        Mock.Get(h.Context).Setup(x => x.HasBoost).Returns(false); // consumed by the DoT
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.NotEmpty(h.Scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void Damage_MortalFlame_OnceLatch_NoSecondPush()
    {
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        var mf = h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.MortalFlame);

        mf.OnDispatched!(h.Context); // simulate the cast landing

        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MortalFlame);
    }

    [Fact]
    public void Damage_MortalFlame_LatchExpires_AfterRetryWindow()
    {
        var h = new Harness();
        var now = DateTime.UtcNow;
        h.Damage.UtcNow = () => now;

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.MortalFlame).OnDispatched!(h.Context);

        h.Damage.UtcNow = () => now.AddSeconds(6); // past the 5s latency/retry window
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MortalFlame);
    }

    [Fact]
    public void Damage_BreathOfMagic_HeldWhenNotFacingTarget()
    {
        // A self-anchored cone is dispatched on self, so the game never auto-faces.
        // Rotation 0 faces +Z; the enemy is at -Z.
        var h = new Harness();
        h.Enemy.Setup(x => x.Position).Returns(new System.Numerics.Vector3(0f, 0f, -10f));
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.BreathOfMagic);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom); // targeted casts still flow
        Assert.Contains("turning to face", h.Context.Debug.DamageState);
        // A self-cast cone never triggers passive facing recovery, so the nudge has to turn us.
        h.ActionService.Verify(x => x.NotifyFacingRejection(4242UL), Moq.Times.AtLeastOnce());
    }

    [Fact]
    public void Damage_BreathOfMagic_LatchPreventsChainCast()
    {
        // One cast per target per 10s, whatever the status read says.
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.BreathOfMagic).OnDispatched!(h.Context);

        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BreathOfMagic);
    }

    [Fact]
    public void Damage_BadBreath_HeldWhenNotFacingTarget()
    {
        var h = new Harness(packCount: 3);
        h.Config.BlueMage.EnableFreezeShatter = false;
        h.Enemy.Setup(x => x.Position).Returns(new System.Numerics.Vector3(0f, 0f, -10f));
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BadBreath);
    }

    [Fact]
    public void Damage_ColdFog_HeldWhenPackDyingSoon()
    {
        // A 90s cooldown for 15s of White Death is wasted on a pack about to die.
        var h = new Harness();
        h.Targeting.Setup(x => x.FindNearestAggroedEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(h.Enemy.Object);
        var now = DateTime.UtcNow;
        long packHp = 100_000;
        h.Damage.UtcNow = () => now;
        h.Targeting.Setup(x => x.SumEnemyCurrentHpInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(() => packHp);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ColdFog);

        packHp = 20_000; // about 2s TTK
        now = now.AddSeconds(3);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ColdFog);
    }

    [Fact]
    public void Damage_WhiteDeath_PushedWhileTouchOfFrost_EvenMoving()
    {
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasTouchOfFrost).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: true);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WhiteDeath);
    }

    [Fact]
    public void Damage_WhiteDeath_NotPushed_WithoutTouchOfFrost()
    {
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WhiteDeath);
    }

    [Fact]
    public void Damage_ColdFog_OnlyWhenAggroedEnemyClose()
    {
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ColdFog);

        h.Targeting.Setup(x => x.FindNearestAggroedEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(h.Enemy.Object);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ColdFog);
    }

    [Fact]
    public void Damage_MatraMagic_PushedOffCooldown_HeldOnCooldown()
    {
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MatraMagic);

        h.ActionService.Setup(x => x.GetCooldownRemaining(BLUActions.MatraMagic.ActionId)).Returns(60f);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MatraMagic);
    }

    [Fact]
    public void Damage_OffensiveOgcds_Pushed()
    {
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var ogcd = h.Scheduler.InspectOgcdQueue();
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.FeatherRain);
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.GlassDance);
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.BothEnds);
    }

    [Fact]
    public void Damage_Surpanakha_OnlyStartsAtFourCharges()
    {
        var h = new Harness();
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(2u);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.Surpanakha);

        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(4u);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.Surpanakha);
    }

    [Fact]
    public void Damage_Surpanakha_NeverPressedAtGcdIdle()
    {
        // Pressed with the GCD idle it only delays the next GCD.
        var h = new Harness();
        h.ActionService.Setup(x => x.GcdRemaining).Returns(0f);
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(4u);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectOgcdQueue(), c => c.Behavior == ProteusAbilities.Surpanakha);
    }

    [Fact]
    public void Damage_SurpanakhaMidDump_SuppressesAllOtherWeaves()
    {
        // Any weave other than the next Surpanakha drops the Fury stack.
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasSurpanakhasFury).Returns(true);
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(1u);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var ogcd = h.Scheduler.InspectOgcdQueue();
        Assert.Contains(ogcd, c => c.Behavior == ProteusAbilities.Surpanakha);
        Assert.DoesNotContain(ogcd, c => c.Behavior == ProteusAbilities.FeatherRain);
        Assert.DoesNotContain(ogcd, c => c.Behavior == ProteusAbilities.GlassDance);
        Assert.DoesNotContain(ogcd, c => c.Behavior == ProteusAbilities.BothEnds);
    }

    [Fact]
    public void Damage_WaningNocturne_LocksEverything()
    {
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasWaningNocturne).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Empty(h.Scheduler.InspectGcdQueue());
        Assert.Empty(h.Scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void FreezeShatter_StartsWindow_AtMinTargets()
    {
        var h = new Harness(packCount: 3);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.TheRamsVoice);
    }

    [Fact]
    public void FreezeShatter_NoStart_BelowMinTargets()
    {
        var h = new Harness(packCount: 1);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.TheRamsVoice);
    }

    [Fact]
    public void FreezeShatter_NoStart_WhenUltravibrationOnCooldown()
    {
        var h = new Harness(packCount: 3);
        h.ActionService.Setup(x => x.GetCooldownRemaining(BLUActions.Ultravibration.ActionId)).Returns(90f);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.TheRamsVoice);
    }

    [Fact]
    public void FreezeShatter_FrozenEnemies_ShatterOnly_AllDamageSuppressed()
    {
        var h = new Harness(packCount: 3);
        h.Targeting.Setup(x => x.GetBestStatusRemainingOnAnyEnemy(
                It.IsAny<uint[]>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(8f); // pack is frozen
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.Single(gcd);
        Assert.Equal(ProteusAbilities.Ultravibration, gcd[0].Behavior);
        Assert.Empty(h.Scheduler.InspectOgcdQueue()); // weaves would break the freeze too
    }

    [Fact]
    public void FreezeShatter_ArmedButFreezeNotLandedYet_HoldsAllDamage()
    {
        var h = new Harness(packCount: 3);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.TheRamsVoice).OnDispatched!(h.Context);

        // Next frame the freeze cast is still in flight.
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Empty(h.Scheduler.InspectGcdQueue());
        Assert.Empty(h.Scheduler.InspectOgcdQueue());
    }

    [Fact]
    public void FreezeShatter_NoFreezeLanded_MarksPackImmune_ResumesNormalChain()
    {
        var h = new Harness(packCount: 3);
        var now = DateTime.UtcNow;
        h.Damage.UtcNow = () => now;

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.TheRamsVoice).OnDispatched!(h.Context);

        // 5s later and still no Deep Freeze: treated as immune, with no Ram's Voice retry.
        h.Damage.UtcNow = () => now.AddSeconds(5);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.TheRamsVoice);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.Ultravibration);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.Contains("immune", h.Context.Debug.DamageState, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void FreezeShatter_ImmuneMark_ResetsOnCombatEnd()
    {
        var h = new Harness(packCount: 3);
        var now = DateTime.UtcNow;
        h.Damage.UtcNow = () => now;

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.TheRamsVoice).OnDispatched!(h.Context);
        h.Damage.UtcNow = () => now.AddSeconds(5);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false); // marks immune

        Mock.Get(h.Context).Setup(x => x.InCombat).Returns(false);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false); // combat end resets it

        Mock.Get(h.Context).Setup(x => x.InCombat).Returns(true);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.TheRamsVoice);
    }

    [Fact]
    public void FreezeShatter_NotSlotted_NormalChainUnaffected()
    {
        var h = new Harness(packCount: 3);
        Mock.Get(h.Context).Setup(x => x.IsSpellUsable(BLUActions.Ultravibration.ActionId)).Returns(false);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.TheRamsVoice);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom);
    }

    private static Harness FluteReadyHarness()
    {
        var h = new Harness();
        h.Config.BlueMage.EnableMoonFlute = true;
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(4u);
        return h;
    }

    [Fact]
    public void MoonFlute_DefaultOff_NeverPushed()
    {
        var h = new Harness();
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(4u);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void MoonFlute_PushedWhenAllSlottedPiecesReady()
    {
        var h = FluteReadyHarness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void MoonFlute_Held_WhenSurpanakhaChargesMissing()
    {
        var h = FluteReadyHarness();
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(3u);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void MoonFlute_Held_WhenBigCooldownRolling()
    {
        var h = FluteReadyHarness();
        h.ActionService.Setup(x => x.GetCooldownRemaining(BLUActions.MatraMagic.ActionId)).Returns(45f);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void MoonFlute_Held_WhenPackDiesBeforeTheWindowPays()
    {
        var h = FluteReadyHarness();
        var now = DateTime.UtcNow;
        long packHp = 100_000;
        h.Damage.UtcNow = () => now;
        h.Targeting.Setup(x => x.SumEnemyCurrentHpInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(() => packHp);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false); // sample 1

        packHp = 40_000; // 20k HP/s, about 2s TTK, far below the 30s default
        now = now.AddSeconds(3);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false); // sample 2 + decision

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void MoonFlute_NotRepushed_DuringWaxing_ChainKeepsRunning()
    {
        var h = FluteReadyHarness();
        Mock.Get(h.Context).Setup(x => x.HasWaxingNocturne).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.MoonFlute);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom); // buffed chain continues
    }

    [Fact]
    public void MoonFlute_NakedKit_NotWorthTheWaning()
    {
        var h = FluteReadyHarness();
        foreach (var id in new[]
                 {
                     BLUActions.MatraMagic.ActionId, BLUActions.TheRoseOfDestruction.ActionId,
                     BLUActions.BothEnds.ActionId, BLUActions.GlassDance.ActionId,
                     BLUActions.FeatherRain.ActionId, BLUActions.Surpanakha.ActionId,
                     BLUActions.BeingMortal.ActionId, BLUActions.SeaShanty.ActionId,
                     BLUActions.Nightbloom.ActionId, BLUActions.TripleTrident.ActionId,
                     BLUActions.PhantomFlurry.ActionId,
                 })
        {
            Mock.Get(h.Context).Setup(x => x.IsSpellUsable(id)).Returns(false);
        }

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void Waxing_MortalFlame_BuffedRecastExactlyOnce()
    {
        var h = new Harness();

        // Unbuffed cast latches the target.
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.MortalFlame).OnDispatched!(h.Context);

        // Under Waxing the unbuffed snapshot is replaced once by a buffed recast.
        Mock.Get(h.Context).Setup(x => x.HasWaxingNocturne).Returns(true);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        var buffed = h.Scheduler.InspectGcdQueue().First(c => c.Behavior == ProteusAbilities.MortalFlame);
        buffed.OnDispatched!(h.Context);

        // The buffed snapshot is never replaced.
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MortalFlame);
    }

    [Fact]
    public void Waxing_ColdFog_Suppressed()
    {
        var h = new Harness();
        h.Targeting.Setup(x => x.FindNearestAggroedEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(h.Enemy.Object);
        Mock.Get(h.Context).Setup(x => x.HasWaxingNocturne).Returns(true);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ColdFog);
    }

    [Fact]
    public void Damage_Missile_ProbesUnknownBosses_AndRespectsImmuneVerdict()
    {
        // No ledger data: the probe fires.
        var h = new Harness();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Missile);

        // Ledger says immune.
        var ledger = new Mock<Daedalus.Services.Blu.IDeathImmunityLedger>();
        ledger.Setup(x => x.GetVerdict(It.IsAny<uint>()))
            .Returns(Daedalus.Services.Blu.DeathImmunityVerdict.Immune);
        Mock.Get(h.Context).Setup(x => x.DeathLedger).Returns(ledger.Object);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Missile);
    }

    [Fact]
    public void Damage_Missile_StopsAtHpFloor_AndIgnoresTrash()
    {
        var low = new Harness();
        low.Enemy.Setup(x => x.CurrentHp).Returns(20_000u); // 20% < default 30% floor
        low.Damage.CollectCandidates(low.Context, low.Scheduler, isMoving: false);
        Assert.DoesNotContain(low.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Missile);

        var trash = new Harness();
        trash.Enemy.Setup(x => x.MaxHp).Returns(15_000u);
        trash.Enemy.Setup(x => x.CurrentHp).Returns(15_000u);
        trash.Damage.CollectCandidates(trash.Context, trash.Scheduler, isMoving: false);
        Assert.DoesNotContain(trash.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Missile);
    }

    [Fact]
    public void Damage_BadBreath_OncePerPack_ViaMalodorousOnTarget()
    {
        // Freeze and shatter would take the pack first, so it is disabled.
        var h = new Harness(packCount: 3);
        h.Config.BlueMage.EnableFreezeShatter = false;
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BadBreath);
        // The once-marker is Malodorous on the target; mock status reads are empty, so only this path is tested.
    }

    [Fact]
    public void Mimicry_ManualRequest_BypassesAutoToggleOff()
    {
        Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.Clear();
        Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.ClearSuppression();
        try
        {
            var h = new Harness();
            h.Config.BlueMage.EnableMimicry = false; // auto off; the buttons still work
            Mock.Get(h.Context).Setup(x => x.HasCorrectMimicry).Returns(false);
            Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.Request(BluRole.Tank);

            h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

            // No tank is in the mocked area, so the scan reports "Tank" only if the request drove it.
            Assert.Contains("Tank", h.Context.Debug.MimicryState);
            Assert.DoesNotContain("BEFORE queuing", h.Context.Debug.MimicryState);
        }
        finally
        {
            Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.Clear();
        }
    }

    [Fact]
    public void Mimicry_ManualBehavior_HasNoToggle_AutoKeepsIt()
    {
        // The Toggle gate runs again at dispatch, so a manual request needs a behavior with no toggle.
        Assert.Null(ProteusAbilities.AethericMimicryManual.Toggle);
        Assert.NotNull(ProteusAbilities.AethericMimicry.Toggle);
        Assert.Same(BLUActions.AethericMimicry, ProteusAbilities.AethericMimicryManual.Action);
    }

    [Fact]
    public void Mimicry_AutoSuppressed_AfterManualRemoval()
    {
        Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.Clear();
        Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.SuppressAuto(15);
        try
        {
            var h = new Harness();
            Mock.Get(h.Context).Setup(x => x.HasCorrectMimicry).Returns(false);

            h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

            Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.AethericMimicry);
            Assert.Contains("paused", h.Context.Debug.MimicryState);
        }
        finally
        {
            Daedalus.Rotation.ProteusCore.Helpers.BluMimicryCommand.ClearSuppression();
        }
    }

    [Fact]
    public void Buff_MimicryHeld_WhileLoadoutApplyPending()
    {
        // The game refuses set changes while mimicry is up, so the apply cancels it; recasting would deadlock.
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasCorrectMimicry).Returns(false);
        var svc = new Mock<Daedalus.Services.Action.IBluLoadoutService>();
        svc.Setup(x => x.IsApplyPending).Returns(true);
        Mock.Get(h.Context).Setup(x => x.LoadoutService).Returns(svc.Object);

        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.AethericMimicry);
        Assert.Equal("Holding (loadout apply in progress)", h.Context.Debug.MimicryState);
    }

    [Fact]
    public void Buff_BasicInstinct_PushedWhenSolo()
    {
        var h = new Harness();
        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BasicInstinct);
    }

    [Fact]
    public void Buff_BasicInstinct_NotWhenPartyPresent_AndSaysWhy()
    {
        var h = new Harness(partySize: 4);
        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BasicInstinct);
        Assert.Contains("party present", h.Context.Debug.BuffState);
    }

    [Fact]
    public void Buff_BasicInstinct_NotWhenBuffActive()
    {
        var h = new Harness();
        Mock.Get(h.Context).Setup(x => x.HasBasicInstinctBuff).Returns(true);
        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.BasicInstinct);
    }

    [Fact]
    public void Buff_ToadOil_TankRoleAndSolo_NotForPartyDps()
    {
        var tank = new Harness(role: BluRole.Tank, partySize: 4);
        tank.Buff.CollectCandidates(tank.Context, tank.Scheduler, isMoving: false);
        Assert.Contains(tank.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ToadOil);

        var soloDps = new Harness(role: BluRole.Dps, partySize: 0);
        soloDps.Buff.CollectCandidates(soloDps.Context, soloDps.Scheduler, isMoving: false);
        Assert.Contains(soloDps.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ToadOil);

        var partyDps = new Harness(role: BluRole.Dps, partySize: 4);
        partyDps.Buff.CollectCandidates(partyDps.Context, partyDps.Scheduler, isMoving: false);
        Assert.DoesNotContain(partyDps.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.ToadOil);
    }

    [Fact]
    public void Solo_MightyGuard_WaitsForBasicInstinct()
    {
        // Mighty Guard cuts damage by 40%; Basic Instinct's +100% cancels it, so BI goes first.
        var h = new Harness(role: BluRole.Solo);
        h.Buff.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.BasicInstinct);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.MightyGuard);

        var h2 = new Harness(role: BluRole.Solo);
        Mock.Get(h2.Context).Setup(x => x.HasBasicInstinctBuff).Returns(true);
        h2.Buff.CollectCandidates(h2.Context, h2.Scheduler, isMoving: false);
        Assert.Contains(h2.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MightyGuard);
    }

    [Fact]
    public void Solo_FinalSting_OnlyWithinItsWindow()
    {
        // Off by default.
        var off = new Harness(role: BluRole.Solo);
        off.Enemy.Setup(x => x.CurrentHp).Returns(20_000u); // 20%
        off.Damage.CollectCandidates(off.Context, off.Scheduler, isMoving: false);
        Assert.DoesNotContain(off.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FinalSting);

        var on = new Harness(role: BluRole.Solo);
        on.Config.BlueMage.EnableFinalSting = true;
        on.Enemy.Setup(x => x.CurrentHp).Returns(20_000u);
        on.Damage.CollectCandidates(on.Context, on.Scheduler, isMoving: false);
        Assert.Contains(on.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FinalSting);

        var healthy = new Harness(role: BluRole.Solo);
        healthy.Config.BlueMage.EnableFinalSting = true;
        healthy.Damage.CollectCandidates(healthy.Context, healthy.Scheduler, isMoving: false);
        Assert.DoesNotContain(healthy.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FinalSting);

        // Only in the Solo role.
        var dps = new Harness(role: BluRole.Dps);
        dps.Config.BlueMage.EnableFinalSting = true;
        dps.Enemy.Setup(x => x.CurrentHp).Returns(20_000u);
        dps.Damage.CollectCandidates(dps.Context, dps.Scheduler, isMoving: false);
        Assert.DoesNotContain(dps.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FinalSting);
    }

    [Fact]
    public void Solo_WhiteWindSelfSustain_AndDiamondbackPanic()
    {
        var h = new Harness(role: BluRole.Solo, playerHpPercent: 40);
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WhiteWind);

        h.Scheduler.Reset();
        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Diamondback);
    }

    [Fact]
    public void Solo_GoblinPunchFiller_AndLoadoutMapping()
    {
        var h = new Harness(role: BluRole.Solo);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.GoblinPunch);

        var solo = Daedalus.Services.Action.BluLoadoutComposer.ForRole(BluRole.Solo);
        Assert.Equal("Solo", solo.Name);
        Assert.Equal(24, solo.Core.Length);
        Assert.Contains(BLUActions.BasicInstinct.ActionId, solo.Core);
        Assert.Contains(BLUActions.MightyGuard.ActionId, solo.Core);
        Assert.Contains(BLUActions.WhiteWind.ActionId, solo.Core);
        Assert.Contains(BLUActions.FinalSting.ActionId, solo.Core);
        Assert.DoesNotContain(18316u, solo.Core); // Revenge Blast
        Assert.DoesNotContain(11411u, solo.Core); // Off-guard
    }

    [Fact]
    public void Heal_PomCure_RequiresHealerMimicry()
    {
        // Pom Cure is only 100 potency without the healer mimicry.
        var h = new Harness(role: BluRole.Healer, playerHpPercent: 40);
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.PomCure);
    }

    [Fact]
    public void Heal_PomCure_PushedOnInjuredAlly_WithMimicry()
    {
        var h = new Harness(role: BluRole.Healer, playerHpPercent: 40);
        Mock.Get(h.Context).Setup(x => x.HasHealerMimicry).Returns(true);
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.PomCure);
    }

    [Fact]
    public void Heal_Gobskin_RefreshedWhenMissingAndPartyInjured()
    {
        var h = new Harness(role: BluRole.Healer);
        Mock.Get(h.Context).Setup(x => x.PartyHealthMetrics).Returns((0.8f, 0.7f, 2));
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Gobskin);

        Mock.Get(h.Context).Setup(x => x.HasGobskin).Returns(true);
        h.Scheduler.Reset();
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Gobskin);
    }

    [Fact]
    public void Heal_Exuviation_PushedWhenNearbyPartyMemberDispellable()
    {
        var h = new Harness(role: BluRole.Healer);
        Mock.Get(h.Context).Setup(x => x.DebuffDetectionService).Returns(
            MockBuilders.CreateMockDebuffDetectionService(
                _ => (1234u, Daedalus.Services.Debuff.DebuffPriority.High, 10f)).Object);
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Exuviation);
    }

    [Fact]
    public void Heal_HealerKit_InactiveOutsideHealerRole()
    {
        var h = new Harness(role: BluRole.Dps, playerHpPercent: 40);
        Mock.Get(h.Context).Setup(x => x.HasHealerMimicry).Returns(true);
        Mock.Get(h.Context).Setup(x => x.DebuffDetectionService).Returns(
            MockBuilders.CreateMockDebuffDetectionService(
                _ => (1234u, Daedalus.Services.Debuff.DebuffPriority.High, 10f)).Object);
        h.Healing.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.PomCure);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.Exuviation);
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.Gobskin);
    }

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

        public Harness(BluRole role = BluRole.Dps, int packCount = 1, int partySize = 0, int playerHpPercent = 100)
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
            ActionService.Setup(x => x.GcdRemaining).Returns(1.2f); // mid-GCD, so weave slots are open

            var hp = (uint)(100000L * playerHpPercent / 100);
            var player = MockBuilders.CreateMockPlayerCharacter(level: 80, currentHp: hp, maxHp: 100000);

            var objectTable = MockBuilders.CreateMockObjectTable();
            var partyList = MockBuilders.CreateMockPartyList(length: partySize);

            var mock = new Mock<IProteusContext>();
            mock.Setup(x => x.Player).Returns(player.Object);
            mock.Setup(x => x.InCombat).Returns(true);
            mock.Setup(x => x.Configuration).Returns(Config);
            mock.Setup(x => x.ActionService).Returns(ActionService.Object);
            mock.Setup(x => x.TargetingService).Returns(Targeting.Object);
            mock.Setup(x => x.Role).Returns(role);
            mock.Setup(x => x.HasCorrectMimicry).Returns(true);
            mock.Setup(x => x.IsSpellUsable(It.IsAny<uint>())).Returns(true);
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
    }
}

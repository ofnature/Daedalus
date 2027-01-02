using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Rotation.HecateCore.Abilities;
using Daedalus.Rotation.HecateCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.HecateCore.Modules;

/// <summary>
/// Below Lv60, Fire continues while MP is at least the fire cost plus 800 (Astral Fire doubles the
/// cost, so the floor is 2400), as in RSR.
/// </summary>
public class DamageModuleLowLevelFireTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void LowLevelFirePhase_MpHealthy_CastsFire()
    {
        var (context, scheduler) = Setup(level: 25, currentMp: 10000);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
    }

    [Fact]
    public void LowLevelFirePhase_MpExhausted_TransposesToIce()
    {
        // Blizzard in Astral Fire only strips the fire stacks (only Blizzard III grants Umbral Ice),
        // so the sub-35 swap is Transpose.
        var (context, scheduler) = Setup(level: 25, currentMp: 2000);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HecateAbilities.Transpose);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
    }

    [Fact]
    public void LowLevelFirePhase_MpExhausted_TransposeDown_FallsBackToBlizzardStrip()
    {
        // Transpose on cooldown: Blizzard strips to neutral, then the low-MP start opens ice.
        var (context, scheduler) = Setup(level: 25, currentMp: 2000, transposeReady: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
    }

    [Fact]
    public void StartRotation_Neutral_LowMp_OpensWithIce_NotFire()
    {
        // From neutral, MP below 7200 opens ice (RSR AddElementBase).
        var (context, scheduler) = Setup(level: 25, currentMp: 2000, neutral: true);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
    }

    [Fact]
    public void StartRotation_Neutral_FullMp_StillOpensWithFire()
    {
        var (context, scheduler) = Setup(level: 25, currentMp: 10000, neutral: true);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
    }

    [Fact]
    public void LowLevelFirePhase_MpAtFloor_StillFires()
    {
        // 2400 = doubled Fire cost (1600) plus the 800 buffer.
        var (context, scheduler) = Setup(level: 25, currentMp: 2400);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
    }

    [Fact]
    public void LowLevelFirePhase_NeverLeavesAllQueuesEmpty()
    {
        // Fire is unaffordable, so a Transpose or Blizzard transition must queue.
        var (context, scheduler) = Setup(level: 12, currentMp: 800);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.True(scheduler.InspectGcdQueue().Count > 0 || scheduler.InspectOgcdQueue().Count > 0);
    }

    // Fire from Umbral Ice only removes the ice stacks, so below Fire III the switch is Transpose.
    [Fact]
    public void LowLevelIceExit_UsesTranspose_NotFireHardcast()
    {
        var (context, scheduler) = Setup(level: 25, currentMp: 10000, inIce: true);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HecateAbilities.Transpose);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
    }

    [Fact]
    public void LowLevelIceExit_TransposeOnCooldown_FallsBackToFireHardcast()
    {
        var (context, scheduler) = Setup(level: 25, currentMp: 10000, inIce: true, transposeReady: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == HecateAbilities.Transpose);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire);
    }

    [Fact]
    public void LowLevelIcePhase_FullMpAtUi1_ExitsViaTranspose_NoBlizzardChain()
    {
        // Blizzard I only refreshes Umbral Ice I, so at full MP the phase exits whatever the stacks.
        var (context, scheduler) = Setup(level: 25, currentMp: 10000, inIce: true, iceStacks: 1);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HecateAbilities.Transpose);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
    }

    [Fact]
    public void LowLevelIcePhase_LowMpAtUi1_KeepsRefillingWithBlizzard()
    {
        var (context, scheduler) = Setup(level: 25, currentMp: 4000, inIce: true, iceStacks: 1);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == HecateAbilities.Transpose);
    }

    [Fact]
    public void FireIiiLevel_IceExit_KeepsFire3Transition()
    {
        var (context, scheduler) = Setup(level: 40, currentMp: 10000, inIce: true, fire3Learned: true);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Fire3);
        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == HecateAbilities.Transpose);
    }

    private static (Daedalus.Rotation.HecateCore.Context.IHecateContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler) Setup(
        byte level, int currentMp, bool inIce = false, bool transposeReady = true, bool fire3Learned = false,
        bool neutral = false, int iceStacks = 3)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(99999UL);
        enemy.Setup(x => x.CurrentHp).Returns(100000u);
        enemy.Setup(x => x.MaxHp).Returns(100000u);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        actionService.Setup(x => x.IsActionReady(Daedalus.Data.BLMActions.Transpose.ActionId))
            .Returns(transposeReady);
        actionService.Setup(x => x.IsActionLearned(It.IsAny<uint>())).Returns(fire3Learned);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = HecateTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: level,
            inAstralFire: !inIce && !neutral,
            astralFireStacks: inIce || neutral ? 0 : 1,
            inUmbralIce: inIce,
            umbralIceStacks: inIce ? iceStacks : 0,
            elementStacks: neutral ? 0 : inIce ? iceStacks : 1,
            elementTimer: 12f,
            currentMp: currentMp,
            mpPercent: currentMp / 10000f,
            hasThunderhead: false,
            hasThunderDoT: true,
            thunderDoTRemaining: 20f);

        return (context, scheduler);
    }
}

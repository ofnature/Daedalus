using System;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Rotation.HermesCore.Abilities;
using Daedalus.Rotation.HermesCore.Modules;
using Daedalus.Rotation.PrometheusCore.Helpers;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.HermesCore.Modules;

// The pack-TTK estimator holds Trick Attack / Kunai's Bane on a dying pack, so the 60s cooldown
// opens the next pack instead.
[Collection("HermesMudraStaticState")] // HermesNinjutsuMudraExecutor holds per-frame statics
public class HermesTrickTtkHoldTests
{
    private static (BuffModule module, Daedalus.Rotation.HermesCore.Context.IHermesContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler) Setup(
        PackTtkEstimator estimator, long currentPackHp, int? ttkThreshold = null)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(4242UL);
        enemy.Setup(x => x.CurrentHp).Returns(10000u);
        enemy.Setup(x => x.MaxHp).Returns(100000u);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.SumEnemyCurrentHpInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(currentPackHp);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = HermesTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: 60,
            hasSuiton: true,
            suitonRemaining: 15f);
        if (ttkThreshold is { } t)
            context.Configuration.Ninja.TrickMinPackTtkSeconds = t;

        return (new BuffModule(packTtk: estimator), context, scheduler);
    }

    private static PackTtkEstimator FedEstimator(long hpFourSecondsAgo, long hpNow)
    {
        var estimator = new PackTtkEstimator();
        var now = DateTime.UtcNow;
        estimator.Sample(hpFourSecondsAgo, now.AddSeconds(-4));
        estimator.Sample(hpNow, now);
        return estimator;
    }

    [Fact]
    public void DyingPack_HoldsTrickAttack()
    {
        // 100k -> 10k over 4s: pack dead in about 0.4s.
        var (module, context, scheduler) = Setup(FedEstimator(100_000, 10_000), currentPackHp: 10_000);

        module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.TrickAttack);
        Assert.Contains("pack TTK", context.Debug.BuffState);
    }

    [Fact]
    public void HealthyPack_FiresTrickAttack()
    {
        var (module, context, scheduler) = Setup(FedEstimator(100_000, 99_000), currentPackHp: 99_000);

        module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.TrickAttack);
    }

    [Fact]
    public void FreshPull_NoEstimate_FiresTrickAttack()
    {
        // No samples yet, so the estimator returns null.
        var (module, context, scheduler) = Setup(new PackTtkEstimator(), currentPackHp: 500_000);

        module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.TrickAttack);
    }

    [Fact]
    public void ThresholdZero_DisablesTheHold()
    {
        var (module, context, scheduler) = Setup(FedEstimator(100_000, 10_000), currentPackHp: 10_000, ttkThreshold: 0);

        module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.TrickAttack);
    }

    [Fact]
    public void TrickMinPackTtk_DefaultsToSixSeconds()
    {
        Assert.Equal(6, new Daedalus.Configuration().Ninja.TrickMinPackTtkSeconds);
    }

    [Fact]
    public void DyingTarget_HeldEvenWithoutTtkEstimate()
    {
        // A boss not damaged for a while gives no rate estimate; the target-HP floor still holds.
        var (module, context, scheduler) = Setup(new PackTtkEstimator(), currentPackHp: 500_000);
        SetTargetHp(context, currentHp: 1_500, maxHp: 600_000);

        module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.TrickAttack);
        Assert.Contains("HP", context.Debug.BuffState);
    }

    [Fact]
    public void HealthyTarget_HpFloorDoesNotHold()
    {
        var (module, context, scheduler) = Setup(new PackTtkEstimator(), currentPackHp: 500_000);
        SetTargetHp(context, currentHp: 300_000, maxHp: 600_000);

        module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == HermesAbilities.TrickAttack);
    }

    private static void SetTargetHp(
        Daedalus.Rotation.HermesCore.Context.IHermesContext context, uint currentHp, uint maxHp)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(4242UL);
        enemy.Setup(x => x.CurrentHp).Returns(currentHp);
        enemy.Setup(x => x.MaxHp).Returns(maxHp);
        var targeting = Mock.Get(context.TargetingService);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
    }
}

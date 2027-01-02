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
/// Umbral Ice does not regenerate MP passively: casting an ice spell refills it. The fire transition
/// gate is 9600 MP, as in RSR.
/// </summary>
public class DamageModuleIceMpRefillTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void IcePhase_HeartsFullLowMp_QueuesBlizzardIvRefill()
    {
        // UI3, 3 hearts carried over, MP emptied by Despair.
        var (context, scheduler) = Setup(currentMp: 1600);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard4);
    }

    [Fact]
    public void IcePhase_HeartsFullLowMp_NeverLeavesGcdQueueEmpty()
    {
        var (context, scheduler) = Setup(currentMp: 1600);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.NotEmpty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void IcePhase_HeartsFullJustBelowThreshold_RefillsInsteadOfWaiting()
    {
        var (context, scheduler) = Setup(currentMp: 9500);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard4);
    }

    [Fact]
    public void IcePhase_HeartsFullMpAtThreshold_TransitionsToFire()
    {
        var (context, scheduler) = Setup(currentMp: 9600);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(),
            c => c.Behavior == HecateAbilities.Fire3 || c.Behavior == HecateAbilities.Fire);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard4);
    }

    [Fact]
    public void IcePhase_BelowBlizzardIvLevel_LowMp_RefillsWithBlizzard()
    {
        // Below Lv58 there is no Blizzard IV; Blizzard I's refill scales with Umbral Ice stacks.
        var (context, scheduler) = Setup(currentMp: 1600, level: 50, umbralHearts: 0);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == HecateAbilities.Blizzard);
    }

    private static (Daedalus.Rotation.HecateCore.Context.IHecateContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler) Setup(
        int currentMp, byte level = 100, int umbralHearts = 3)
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

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = HecateTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: level,
            inUmbralIce: true,
            umbralIceStacks: 3,
            elementStacks: 3,
            elementTimer: 10f,
            isEnochianActive: true,
            umbralHearts: umbralHearts,
            currentMp: currentMp,
            mpPercent: currentMp / 10000f,
            hasThunderhead: false,
            hasThunderDoT: true,
            thunderDoTRemaining: 30f);

        return (context, scheduler);
    }
}

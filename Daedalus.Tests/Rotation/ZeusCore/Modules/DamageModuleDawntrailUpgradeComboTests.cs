using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.ZeusCore.Abilities;
using Daedalus.Rotation.ZeusCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ZeusCore.Modules;

/// <summary>
/// At Lv96 Disembowel becomes Spiral Blow (36955) and Vorpal Thrust becomes Lance Barrage (36954);
/// the combo state reports the executed id.
/// </summary>
public class DamageModuleDawntrailUpgradeComboTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void ComputeComboStep_SpiralBlow_IsStep2()
    {
        Assert.Equal(2, Daedalus.Rotation.Zeus.ComputeComboStep(DRGActions.SpiralBlow.ActionId, 20f));
    }

    [Fact]
    public void ComputeComboStep_LanceBarrage_IsStep2()
    {
        Assert.Equal(2, Daedalus.Rotation.Zeus.ComputeComboStep(DRGActions.LanceBarrage.ActionId, 20f));
    }

    [Fact]
    public void Lv100_AfterSpiralBlow_PushesChaoticSpring_NotStarter()
    {
        var (context, scheduler) = Setup(level: 100, lastComboAction: DRGActions.SpiralBlow.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == ZeusAbilities.DisembowelFinisher);
    }

    [Fact]
    public void Lv100_AfterLanceBarrage_PushesHeavensThrust()
    {
        var (context, scheduler) = Setup(level: 100, lastComboAction: DRGActions.LanceBarrage.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == ZeusAbilities.VorpalFinisher);
    }

    [Fact]
    public void Lv90_BaseIds_StillMapToStep2()
    {
        Assert.Equal(2, Daedalus.Rotation.Zeus.ComputeComboStep(DRGActions.Disembowel.ActionId, 20f));
        Assert.Equal(2, Daedalus.Rotation.Zeus.ComputeComboStep(DRGActions.VorpalThrust.ActionId, 20f));
    }

    private static (Daedalus.Rotation.ZeusCore.Context.IZeusContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler) Setup(
        byte level,
        uint lastComboAction)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(777UL);
        enemy.Setup(x => x.CurrentHp).Returns(100000u);
        enemy.Setup(x => x.MaxHp).Returns(100000u);
        enemy.Setup(x => x.Position).Returns(new System.Numerics.Vector3(2f, 0f, 0f));
        enemy.Setup(x => x.HitboxRadius).Returns(0.5f);

        var targeting = MockBuilders.CreateMockTargetingService(countEnemiesInRange: 1);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);

        var actionService = MockBuilders.CreateMockActionService();

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = ZeusTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: level,
            lastComboAction: lastComboAction,
            comboTimeRemaining: 20f,
            isAtFlank: true,
            isAtRear: true,
            hasPowerSurge: true,
            powerSurgeRemaining: 25f);

        return (context, scheduler);
    }
}

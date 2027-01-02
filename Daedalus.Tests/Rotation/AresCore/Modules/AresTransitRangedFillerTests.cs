using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.AresCore.Abilities;
using Daedalus.Rotation.AresCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AresCore.Modules;

/// <summary>
/// In wall-to-wall transit AutoDuty drops the hard target and damage targeting is paused; the filler fires the ranged
/// GCD at FindNearbyEnemy, which returns only in-combat enemies. All four tanks share it; WAR stands in for them.
/// </summary>
public class AresTransitRangedFillerTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void TransitFiller_PushesTomahawk_WhenDamageTargetingPaused()
    {
        var targeting = PausedTargetingWithChasingEnemy(out _);
        var scheduler = SchedulerFactory.CreateForTest();
        var context = AresTestContext.CreateMock(targetingService: targeting);

        _module.CollectCandidates(context, scheduler, isMoving: true);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == AresAbilities.Tomahawk);
    }

    [Fact]
    public void TransitFiller_Respects_ConfigToggle()
    {
        var targeting = PausedTargetingWithChasingEnemy(out _);
        var scheduler = SchedulerFactory.CreateForTest();
        var context = AresTestContext.CreateMock(targetingService: targeting);
        context.Configuration.Tank.TransitRangedFiller = false;

        _module.CollectCandidates(context, scheduler, isMoving: true);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == AresAbilities.Tomahawk);
    }

    [Fact]
    public void TransitFiller_NothingPushed_WhenNoChasingEnemy()
    {
        // Paused and nothing in combat nearby.
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(true);
        targeting.Setup(x => x.FindNearbyEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);

        var scheduler = SchedulerFactory.CreateForTest();
        var context = AresTestContext.CreateMock(targetingService: targeting);

        _module.CollectCandidates(context, scheduler, isMoving: true);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void TransitFiller_AlsoFires_WhenNothingInEngageRange()
    {
        // Not paused, but FindEnemyForAction and FindEnemy(20y) both come up empty: the filler still runs.
        var chasing = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.FindNearbyEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(chasing.Object);

        var scheduler = SchedulerFactory.CreateForTest();
        var context = AresTestContext.CreateMock(targetingService: targeting);

        _module.CollectCandidates(context, scheduler, isMoving: true);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == AresAbilities.Tomahawk);
    }

    [Fact]
    public void StickyTargetBeyondMelee_DemotedToRangedFiller_NotComboGcds()
    {
        // A sticky target 15.6 y away takes the out-of-melee branch (ranged GCD), never the melee combo.
        var farEnemy = CreateMockEnemy();
        farEnemy.Setup(x => x.Position).Returns(new System.Numerics.Vector3(16f, 0f, 0f));
        farEnemy.Setup(x => x.HitboxRadius).Returns(0.5f);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(farEnemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(farEnemy.Object);

        var scheduler = SchedulerFactory.CreateForTest();
        var context = AresTestContext.CreateMock(targetingService: targeting);

        _module.CollectCandidates(context, scheduler, isMoving: true);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == AresAbilities.Tomahawk);
        Assert.DoesNotContain(gcd, c => c.Behavior == AresAbilities.HeavySwing);
    }

    private static Mock<ITargetingService> PausedTargetingWithChasingEnemy(out Mock<IBattleNpc> enemy)
    {
        enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(true);
        var captured = enemy.Object;
        targeting.Setup(x => x.FindNearbyEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(captured);
        return targeting;
    }

    private static Mock<IBattleNpc> CreateMockEnemy(ulong objectId = 99999UL)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(objectId);
        mock.Setup(x => x.CurrentHp).Returns(10000u);
        mock.Setup(x => x.MaxHp).Returns(10000u);
        return mock;
    }
}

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

/// <summary>Out of melee reach the next GCD is Piercing Talon, so Life Surge waits.</summary>
public class BuffModuleLifeSurgeTests
{
    private readonly BuffModule _module = new();

    [Fact]
    public void InMeleeReach_AfterVorpal_PushesLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 2f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void OutOfMeleeReach_AfterVorpal_HoldsLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 15f);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void NoTarget_HoldsLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, hasTarget: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void AlreadyActive_NotPushedAgain()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, hasLifeSurge: true);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void NotAfterHighPotencySetup_HeldEvenInReach()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, lastComboAction: 0);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    // Below Full Thrust (Lv26) the chain after Vorpal Thrust restarts on True Thrust.

    [Fact]
    public void Lv20_AfterVorpal_NoFullThrust_HoldsLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, level: 20);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Theory]
    [InlineData(26)]
    [InlineData(30)]
    public void FullThrustLevel_AfterVorpal_PushesLifeSurge(byte level)
    {
        var (context, scheduler) = Setup(targetDistance: 2f, level: level);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void FullThrustNotLearned_AfterVorpal_HoldsLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, level: 50,
            notLearned: DRGActions.FullThrust.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void AfterSonicThrust_CoerthanTormentNotLearned_HoldsLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, level: 80,
            lastComboAction: DRGActions.SonicThrust.ActionId, notLearned: DRGActions.CoerthanTorment.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    [Fact]
    public void AfterSonicThrust_CoerthanTormentLearned_PushesLifeSurge()
    {
        var (context, scheduler) = Setup(targetDistance: 2f, level: 80,
            lastComboAction: DRGActions.SonicThrust.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == ZeusAbilities.LifeSurge);
    }

    private static (Daedalus.Rotation.ZeusCore.Context.IZeusContext context,
        Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler) Setup(
        float targetDistance,
        bool hasTarget = true,
        bool hasLifeSurge = false,
        uint? lastComboAction = null,
        byte level = 50,
        uint? notLearned = null)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(777UL);
        enemy.Setup(x => x.CurrentHp).Returns(100000u);
        enemy.Setup(x => x.MaxHp).Returns(100000u);
        enemy.Setup(x => x.Position).Returns(new System.Numerics.Vector3(targetDistance, 0f, 0f));
        enemy.Setup(x => x.HitboxRadius).Returns(0.5f);

        var targeting = MockBuilders.CreateMockTargetingService(countEnemiesInRange: 1);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(hasTarget ? enemy.Object : null);

        var actionService = MockBuilders.CreateMockActionService();
        if (notLearned is uint id)
            actionService.Setup(x => x.IsActionLearned(id)).Returns(false);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = ZeusTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: level,
            lastComboAction: lastComboAction ?? DRGActions.VorpalThrust.ActionId,
            comboTimeRemaining: 20f,
            hasLifeSurge: hasLifeSurge);

        return (context, scheduler);
    }
}

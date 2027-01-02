using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.KratosCore.Abilities;
using Daedalus.Rotation.KratosCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.KratosCore;

// Under automation the opener stays queued at a passive hard target beyond melee (dispatch
// range-gates it). Monk has no positionals since Dawntrail, so nothing holds the opener.
[Collection("ExternalCombatOverrideState")]
public class KratosAutomationEngageTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void OutOfMelee_AutomationOverride_KeepsOpenerQueuedAtHardTarget()
    {
        var mark = new Mock<IBattleNpc>();
        mark.Setup(x => x.GameObjectId).Returns(7777UL);
        mark.Setup(x => x.IsDead).Returns(false);
        mark.Setup(x => x.CurrentHp).Returns(50000u);
        mark.Setup(x => x.MaxHp).Returns(50000u);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null); // beyond Bootshine range
        targeting.Setup(x => x.FindNearbyEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null); // the engaged/hostile scan cannot see a passive mark
        targeting.Setup(x => x.GetUserEnemyTarget()).Returns(mark.Object);

        var config = KratosTestContext.CreateDefaultMonkConfiguration();
        var context = KratosTestContext.Create(
            config: config, targetingService: targeting, level: 10, inCombat: true);
        var scheduler = SchedulerFactory.CreateForTest(config: config);

        config.ExternalCombatOverride = true; // process-wide static, always restore
        try
        {
            _module.CollectCandidates(context, scheduler, isMoving: false);
        }
        finally
        {
            config.ExternalCombatOverride = false;
        }

        Assert.Contains(scheduler.InspectGcdQueue(),
            c => c.Behavior == KratosAbilities.Bootshine && c.TargetId == 7777UL);
    }

    [Fact]
    public void OutOfMelee_NoOverride_PushesNothingAtPassiveMobs()
    {
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.FindNearbyEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.GetUserEnemyTarget()).Returns((IBattleNpc?)null);

        var context = KratosTestContext.Create(targetingService: targeting, level: 10, inCombat: true);
        var scheduler = SchedulerFactory.CreateForTest();

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void Opener_WrongSide_EnforcePositionalsOn_NeverHeld()
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(4242UL);
        enemy.Setup(x => x.CurrentHp).Returns(50000u);
        enemy.Setup(x => x.MaxHp).Returns(50000u);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);

        var config = KratosTestContext.CreateDefaultMonkConfiguration();
        config.Monk.EnforcePositionals = true;
        config.Monk.AllowPositionalLoss = false;

        var context = KratosTestContext.Create(
            config: config, targetingService: targeting, level: 10, inCombat: true,
            isAtRear: false, isAtFlank: false, currentForm: Daedalus.Rotation.KratosCore.Context.MonkForm.None);
        var scheduler = SchedulerFactory.CreateForTest(config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == KratosAbilities.Bootshine);
    }
}

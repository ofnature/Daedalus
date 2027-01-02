using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.TerpsichoreCore.Abilities;
using Daedalus.Rotation.TerpsichoreCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;

namespace Daedalus.Tests.Rotation.TerpsichoreCore.Modules;

/// <summary>Once Windmill has fired, Bladeshower follows whatever the enemy count.</summary>
public class TerpsichoreAoeComboLockInTests
{
    private static IReadOnlyList<AbilityCandidate> Collect(uint lastComboAction)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(99999UL);
        enemy.Setup(x => x.CurrentHp).Returns(10000u);
        enemy.Setup(x => x.MaxHp).Returns(10000u);
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, 1);

        var actions = MockBuilders.CreateMockActionService();
        var context = TerpsichoreTestContext.Create(actionService: actions, targetingService: targeting,
            comboStep: 1, lastComboAction: lastComboAction, comboTimeRemaining: 20f);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectGcdQueue();
    }

    [Fact]
    public void AfterWindmill_SingleEnemy_FinishesWithBladeshower()
    {
        Assert.Contains(Collect(DNCActions.Windmill.ActionId), c => c.Behavior == TerpsichoreAbilities.Bladeshower);
    }

    [Fact]
    public void AfterCascade_SingleEnemy_ContinuesWithFountain()
    {
        var gcd = Collect(DNCActions.Cascade.ActionId);
        Assert.Contains(gcd, c => c.Behavior == TerpsichoreAbilities.Fountain);
        Assert.DoesNotContain(gcd, c => c.Behavior == TerpsichoreAbilities.Bladeshower);
    }
}

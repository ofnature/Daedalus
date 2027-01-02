using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.AresCore.Abilities;
using Daedalus.Rotation.AresCore.Modules;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;

namespace Daedalus.Tests.Rotation.AresCore.Modules;

/// <summary>Once Overpower has fired, Mythril Tempest follows whatever the enemy count.</summary>
public class AresAoeComboLockInTests
{
    private static IReadOnlyList<AbilityCandidate> Collect(int enemyCount, int comboStep, uint lastComboAction, byte level = 100)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(99999UL);
        enemy.Setup(x => x.CurrentHp).Returns(10000u);
        enemy.Setup(x => x.MaxHp).Returns(10000u);
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, enemyCount);

        var config = AresTestContext.CreateDefaultWarriorConfiguration();
        config.Tank.EnableAoEDamage = true;
        config.Tank.WarriorAoEMinTargetsOverride = 3;

        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = AresTestContext.CreateMock(
            config: config, targetingService: targeting, level: level,
            comboStep: comboStep, lastComboAction: lastComboAction, enemyCount: enemyCount);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectGcdQueue();
    }

    [Fact]
    public void AfterOverpower_PackDropsToOne_FinishesWithMythrilTempest()
    {
        var gcd = Collect(enemyCount: 1, comboStep: 1, lastComboAction: WARActions.Overpower.ActionId);
        Assert.Contains(gcd, c => c.Behavior == AresAbilities.MythrilTempest);
        Assert.DoesNotContain(gcd, c => c.Behavior == AresAbilities.Maim);
    }

    [Fact]
    public void AfterOverpower_PackStillUp_FinishesWithMythrilTempest()
    {
        var gcd = Collect(enemyCount: 4, comboStep: 1, lastComboAction: WARActions.Overpower.ActionId);
        Assert.Contains(gcd, c => c.Behavior == AresAbilities.MythrilTempest);
    }

    [Fact]
    public void NoCombo_SingleTarget_StartsHeavySwing()
    {
        var gcd = Collect(enemyCount: 1, comboStep: 0, lastComboAction: 0);
        Assert.Contains(gcd, c => c.Behavior == AresAbilities.HeavySwing);
        Assert.DoesNotContain(gcd, c => c.Behavior == AresAbilities.Overpower);
    }

    [Fact]
    public void AfterHeavySwing_SingleTarget_ContinuesWithMaim()
    {
        var gcd = Collect(enemyCount: 1, comboStep: 1, lastComboAction: WARActions.HeavySwing.ActionId);
        Assert.Contains(gcd, c => c.Behavior == AresAbilities.Maim);
    }

    [Fact]
    public void AfterOverpower_BelowMythrilTempest_SingleEnemy_ReturnsToSingleTarget()
    {
        var gcd = Collect(enemyCount: 1, comboStep: 1, lastComboAction: WARActions.Overpower.ActionId, level: 30);
        Assert.Contains(gcd, c => c.Behavior == AresAbilities.HeavySwing);
        Assert.DoesNotContain(gcd, c => c.Behavior == AresAbilities.Overpower);
    }
}

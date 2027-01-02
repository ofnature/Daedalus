using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.ZeusCore.Abilities;
using Daedalus.Rotation.ZeusCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;

namespace Daedalus.Tests.Rotation.ZeusCore.Modules;

/// <summary>Once Doom Spike has fired, Sonic Thrust and Coerthan Torment follow whatever the enemy count.</summary>
public class ZeusAoeComboLockInTests
{
    private static IReadOnlyList<AbilityCandidate> Collect(int comboStep, uint lastComboAction, byte level = 100)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(99999UL);
        enemy.Setup(x => x.CurrentHp).Returns(10000u);
        enemy.Setup(x => x.MaxHp).Returns(10000u);
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, 1);

        var actions = MockBuilders.CreateMockActionService();
        var context = ZeusTestContext.Create(level: level, actionService: actions, targetingService: targeting,
            comboStep: comboStep, lastComboAction: lastComboAction, comboTimeRemaining: 20f);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectGcdQueue();
    }

    [Fact]
    public void AfterDoomSpike_SingleEnemy_ContinuesWithSonicThrust()
    {
        var gcd = Collect(1, DRGActions.DoomSpike.ActionId);
        Assert.Contains(gcd, c => c.Behavior == ZeusAbilities.SonicThrust);
        Assert.DoesNotContain(gcd, c => c.Behavior == ZeusAbilities.VorpalThrust);
    }

    [Fact]
    public void AfterSonicThrust_SingleEnemy_FinishesWithCoerthanTorment()
    {
        Assert.Contains(Collect(2, DRGActions.SonicThrust.ActionId), c => c.Behavior == ZeusAbilities.CoerthanTorment);
    }

    [Fact]
    public void AfterTrueThrust_SingleEnemy_StaysSingleTarget()
    {
        var gcd = Collect(1, DRGActions.TrueThrust.ActionId);
        Assert.DoesNotContain(gcd, c => c.Behavior == ZeusAbilities.SonicThrust);
    }

    [Theory]
    [InlineData((byte)50, 1)]
    [InlineData((byte)65, 2)]
    public void NextStepNotLearned_SingleEnemy_ReturnsToSingleTarget(byte level, int comboStep)
    {
        var last = comboStep == 1 ? DRGActions.DoomSpike.ActionId : DRGActions.SonicThrust.ActionId;
        var gcd = Collect(comboStep, last, level);
        Assert.Contains(gcd, c => c.Behavior == ZeusAbilities.TrueThrust);
        Assert.DoesNotContain(gcd, c => c.Behavior == ZeusAbilities.DoomSpike);
    }
}

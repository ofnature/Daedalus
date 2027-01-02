using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.EchidnaCore.Abilities;
using Daedalus.Rotation.EchidnaCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;

namespace Daedalus.Tests.Rotation.EchidnaCore.Modules;

/// <summary>Once Steel or Reaving Maw has fired, the AoE chain is finished whatever the enemy count.</summary>
public class EchidnaAoeComboLockInTests
{
    private static IReadOnlyList<AbilityCandidate> Collect(int comboStep, uint lastComboAction,
        byte level = 100, bool aoeEnabled = true)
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
        var config = EchidnaTestContext.CreateDefaultViperConfiguration();
        config.Viper.EnableAoERotation = aoeEnabled;
        var context = EchidnaTestContext.Create(config: config, level: level, actionService: actions, targetingService: targeting,
            comboStep: comboStep, lastComboAction: lastComboAction);
        var scheduler = SchedulerFactory.CreateForTest(actionService: actions);

        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectGcdQueue();
    }

    [Fact]
    public void AfterSteelMaw_SingleEnemy_ContinuesWithHuntersBite()
    {
        Assert.Contains(Collect(1, VPRActions.SteelMaw.ActionId), c => c.Behavior == EchidnaAbilities.HuntersBite);
    }

    [Fact]
    public void AfterReavingMaw_SingleEnemy_ContinuesWithSwiftskinsBite()
    {
        Assert.Contains(Collect(1, VPRActions.ReavingMaw.ActionId), c => c.Behavior == EchidnaAbilities.SwiftskinsBite);
    }

    [Fact]
    public void AfterHuntersBite_SingleEnemy_FinishesWithJaggedMaw()
    {
        Assert.Contains(Collect(2, VPRActions.HuntersBite.ActionId), c => c.Behavior == EchidnaAbilities.JaggedMaw);
    }

    [Fact]
    public void AfterSwiftskinsBite_SingleEnemy_FinishesWithBloodiedMaw()
    {
        Assert.Contains(Collect(2, VPRActions.SwiftskinsBite.ActionId), c => c.Behavior == EchidnaAbilities.BloodiedMaw);
    }

    [Fact]
    public void AfterSteelFangs_SingleEnemy_StaysSingleTarget()
    {
        var gcd = Collect(1, VPRActions.SteelFangs.ActionId);
        Assert.DoesNotContain(gcd, c => c.Behavior == EchidnaAbilities.HuntersBite);
        Assert.DoesNotContain(gcd, c => c.Behavior == EchidnaAbilities.SwiftskinsBite);
    }

    [Theory]
    [InlineData((byte)15, true)]
    [InlineData((byte)100, false)]
    public void AfterSteelMaw_NoUsableFinisher_SingleEnemy_ReturnsToSingleTarget(byte level, bool aoeEnabled)
    {
        var gcd = Collect(1, VPRActions.SteelMaw.ActionId, level, aoeEnabled);
        Assert.Contains(gcd, c => c.Behavior == EchidnaAbilities.SteelFangs || c.Behavior == EchidnaAbilities.ReavingFangs);
        Assert.DoesNotContain(gcd, c => c.Behavior == EchidnaAbilities.HuntersBite);
    }
}

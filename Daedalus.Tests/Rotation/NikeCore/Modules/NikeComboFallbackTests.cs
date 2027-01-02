using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.NikeCore.Abilities;
using Daedalus.Rotation.NikeCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.NikeCore.Modules;

// Combo finisher at priority 6, starter fallback at priority 7.
public class NikeComboFallbackTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void StCombo_QueuesGekkoAt6AndHakazeAt7_WhenAfterJinpu()
    {
        var enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, 1);

        var config = NikeTestContext.CreateDefaultSamuraiConfiguration();
        config.Samurai.EnableAoERotation = true;
        config.Samurai.AoEMinTargets = 3;

        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = NikeTestContext.Create(
            config: config,
            targetingService: targeting,
            level: 90,
            comboStep: 2,
            lastComboAction: SAMActions.Jinpu.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Gekko && c.Priority == 6);
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Hakaze && c.Priority == 7);
    }

    [Fact]
    public void AoECombo_QueuesMangetsuAt6AndFukoAt7_WhenAfterFuko()
    {
        var enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, 3);

        var config = NikeTestContext.CreateDefaultSamuraiConfiguration();
        config.Samurai.EnableAoERotation = true;
        config.Samurai.AoEMinTargets = 3;

        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = NikeTestContext.Create(
            config: config,
            targetingService: targeting,
            level: 100,
            comboStep: 1,
            lastComboAction: SAMActions.Fuko.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Mangetsu && c.Priority == 6);
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Fuko && c.Priority == 7);
    }

    [Fact]
    public void AoECombo_QueuesMangetsuFinisher_WhenComboStepStaleButFukoJustFired()
    {
        // The gauge combo step can lag to 0 right after Fuko; WasLastGcd(Fuko) must still queue the finisher.
        var gcd = CollectWithStaleComboAfterLastGcd(SAMActions.Fuko.ActionId, packCount: 3);
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Mangetsu && c.Priority == 6);
    }

    [Fact]
    public void StCombo_QueuesStep2_WhenComboStepStaleAndOgcdWeavedAfterStarter()
    {
        // A weaved Shinten overwrites LastAction while the last GCD is still Gyofu, so detection keys off
        // WasLastGcd.
        var gcd = CollectWithStaleComboAfterLastGcd(SAMActions.Gyofu.ActionId, packCount: 1);
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Jinpu && c.Priority == 6);
    }

    [Fact]
    public void StCombo_QueuesGekkoFinisher_WhenComboStepStaleButJinpuJustFired()
    {
        var gcd = CollectWithStaleComboAfterLastGcd(SAMActions.Jinpu.ActionId, packCount: 1);
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Gekko && c.Priority == 6);
    }

    [Fact]
    public void StCombo_QueuesKashaFinisher_WhenComboStepStaleButShifuJustFired()
    {
        var gcd = CollectWithStaleComboAfterLastGcd(SAMActions.Shifu.ActionId, packCount: 1);
        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Kasha && c.Priority == 6);
    }

    [Fact]
    public void StCombo_SuppressesJinpuRePush_WhenJinpuJustFired()
    {
        // The Gekko finisher and a Jinpu re-push would both sit at priority 6.
        var gcd = CollectWithStaleComboAfterLastGcd(SAMActions.Jinpu.ActionId, packCount: 1);
        Assert.DoesNotContain(gcd, c => c.Behavior == NikeAbilities.Jinpu);
    }

    [Fact]
    public void StCombo_BreaksJinpuLock_WhenGaugeStuckAtStep1ButJinpuJustFired()
    {
        // The gauge can stay at step 1 / Gyofu while Jinpu has already fired.
        var enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, 1);

        var config = NikeTestContext.CreateDefaultSamuraiConfiguration();
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.WasLastGcd(SAMActions.Jinpu.ActionId)).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = NikeTestContext.Create(
            config: config,
            actionService: actionService,
            targetingService: targeting,
            level: 100,
            comboStep: 1,
            lastComboAction: SAMActions.Gyofu.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);
        var gcd = scheduler.InspectGcdQueue();

        Assert.Contains(gcd, c => c.Behavior == NikeAbilities.Gekko && c.Priority == 6);
        Assert.DoesNotContain(gcd, c => c.Behavior == NikeAbilities.Jinpu);
    }

    // Gauge combo state reads step 0 while lastGcdId was the last dispatched GCD.
    private System.Collections.Generic.IReadOnlyList<Daedalus.Rotation.Common.Scheduling.AbilityCandidate>
        CollectWithStaleComboAfterLastGcd(uint lastGcdId, int packCount)
    {
        var enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, packCount);

        var config = NikeTestContext.CreateDefaultSamuraiConfiguration();
        config.Samurai.EnableAoERotation = true;
        config.Samurai.AoEMinTargets = 3;

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.WasLastGcd(lastGcdId)).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = NikeTestContext.Create(
            config: config,
            actionService: actionService,
            targetingService: targeting,
            level: 100,
            comboStep: 0,
            lastComboAction: 0);

        _module.CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectGcdQueue();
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

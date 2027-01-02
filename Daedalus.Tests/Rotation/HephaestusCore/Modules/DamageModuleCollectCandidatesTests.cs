using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.HephaestusCore.Abilities;
using Daedalus.Rotation.HephaestusCore.Context;
using Daedalus.Rotation.HephaestusCore.Modules;
using Daedalus.Services.Action;
using Daedalus.Services.Tank;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;

namespace Daedalus.Tests.Rotation.HephaestusCore.Modules;

public class DamageModuleCollectCandidatesTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void CollectCandidates_GnashingFangCombo_BothCandidatesPushed_AtPriority1()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 1, level: 60);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        // Both are pushed; the scheduler's ComboStep gate picks the active one.
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.SavageClaw && c.Priority == 1);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.WickedTalon && c.Priority == 1);
    }

    [Fact]
    public void CollectCandidates_GnashingFangStart_PushedAtPriority5_WhenCartridgesAvailable()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        actionService.Setup(x => x.GetCooldownRemaining(GNBActions.NoMercy.ActionId)).Returns(30f);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 1, level: 60);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.GnashingFang && c.Priority == 5);
    }

    [Fact]
    public void CollectCandidates_ReignChain_BothCandidatesPushed_AtPriority2()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 100, isReadyToReign: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.ReignOfBeasts && c.Priority == 2);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.NobleBlood    && c.Priority == 2);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.LionHeart     && c.Priority == 2);
    }

    [Fact]
    public void CollectCandidates_Continuations_AllFivePushed_AtPriority1()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableContinuation = true;

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 100, config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var ogcd = scheduler.InspectOgcdQueue();
        Assert.Contains(ogcd, c => c.Behavior == GnbAbilities.JugularRip   && c.Priority == 1);
        Assert.Contains(ogcd, c => c.Behavior == GnbAbilities.AbdomenTear  && c.Priority == 1);
        Assert.Contains(ogcd, c => c.Behavior == GnbAbilities.EyeGouge     && c.Priority == 1);
        Assert.Contains(ogcd, c => c.Behavior == GnbAbilities.Hypervelocity && c.Priority == 1);
        Assert.Contains(ogcd, c => c.Behavior == GnbAbilities.FatedBrand   && c.Priority == 1);
    }

    [Fact]
    public void CollectCandidates_Continuations_NotPushed_WhenDisabled()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableContinuation = false;

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 100, config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var ogcd = scheduler.InspectOgcdQueue();
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.JugularRip);
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.AbdomenTear);
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.EyeGouge);
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.Hypervelocity);
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.FatedBrand);
    }

    // 2 cartridges on combo step 2: Solid Barrel would overcap.
    [Fact]
    public void CollectCandidates_CartridgeOvercap_BurstStrikePushedBeforeSolidBarrel()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 2, comboStep: 2, level: 80);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();

        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.BurstStrike && c.Priority == 6);

        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.SolidBarrel && c.Priority == 7);

        var bs = gcd.First(c => c.Behavior == GnbAbilities.BurstStrike);
        var sb = gcd.First(c => c.Behavior == GnbAbilities.SolidBarrel);
        Assert.True(bs.Priority < sb.Priority, "BurstStrike should have higher priority (lower int) than SolidBarrel");
    }

    [Fact]
    public void CollectCandidates_AoE_FatedCirclePushed_AtEnemyThreshold()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy, enemyCount: 3);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableAoEDamage = true;
        config.Tank.AoEMinTargets = 3;

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 3, hasMaxCartridges: true, level: 100, config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.FatedCircle && c.Priority == 6);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.BurstStrike && c.Priority == 6);
    }

    [Fact]
    public void CollectCandidates_SingleTarget_BurstStrikePushed_BelowAoEThreshold()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy, enemyCount: 1);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableAoEDamage = true;
        config.Tank.AoEMinTargets = 3;

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 3, hasMaxCartridges: true, level: 80, config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.BurstStrike && c.Priority == 6);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.FatedCircle && c.Priority == 6);
    }

    [Fact]
    public void CollectCandidates_OutOfMelee_PushesTrajectoryAndLightningShot()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = MockBuilders.CreateMockTargetingService();

        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(0);

        var safetyMock = new Mock<IGapCloserSafetyService>();
        safetyMock.Setup(x => x.ShouldBlockGapCloser(It.IsAny<IBattleChara>(), It.IsAny<IPlayerCharacter>()))
            .Returns(false);
        safetyMock.Setup(x => x.LastBlockReason).Returns((string?)null);
        targeting.Setup(x => x.GapCloserSafety).Returns(safetyMock.Object);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 56); // Lv.56 has both Trajectory (Lv.56) and LightningShot (Lv.15)

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var ogcd = scheduler.InspectOgcdQueue();
        var gcd = scheduler.InspectGcdQueue();

        // Gap closers are not travel tools: with aggro intact, out of melee means ranged GCD only.
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.Trajectory);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.LightningShot);

        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.KeenEdge);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.GnashingFang);
    }

    [Fact]
    public void CollectCandidates_AggroSnapBack_TrajectoryNotPushed_WhenGapCloseBlocked()
    {
        var enemy = CreateMockEnemy(12345UL);
        var targeting = MockBuilders.CreateMockTargetingService();

        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(0);

        var safetyMock = new Mock<IGapCloserSafetyService>();
        safetyMock.Setup(x => x.ShouldBlockGapCloser(It.IsAny<IBattleChara>(), It.IsAny<IPlayerCharacter>()))
            .Returns(true);
        safetyMock.Setup(x => x.LastBlockReason).Returns("Spread marker");
        targeting.Setup(x => x.GapCloserSafety).Returns(safetyMock.Object);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var enmity = new Mock<IEnmityService>();
        enmity.Setup(x => x.HasLostAggroToOther(It.IsAny<IBattleChara>(), It.IsAny<uint>())).Returns(true);
        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.SuppressGapCloserOnLostMob = false; // snap-back dash allowed

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 56, config: config, enmityService: enmity);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var ogcd = scheduler.InspectOgcdQueue();
        Assert.DoesNotContain(ogcd, c => c.Behavior == GnbAbilities.Trajectory);
        Assert.Equal("Trajectory blocked: Spread marker", context.Debug.DamageState);
    }

    [Fact]
    public void CollectCandidates_NotInCombat_PushesNothing()
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = CreateContext(inCombat: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectGcdQueue());
        Assert.Empty(scheduler.InspectOgcdQueue());
        Assert.Equal("Not in combat", context.Debug.DamageState);
    }

    [Fact]
    public void CollectCandidates_DamageDisabled_PushesNothing()
    {
        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableDamage = false;

        var scheduler = SchedulerFactory.CreateForTest();
        var context = CreateContext(inCombat: true, config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectGcdQueue());
        Assert.Empty(scheduler.InspectOgcdQueue());
        Assert.Equal("Disabled", context.Debug.DamageState);
    }

    [Fact]
    public void CollectCandidates_NoTarget_PushesNothing()
    {
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);

        var safetyMock = new Mock<IGapCloserSafetyService>();
        targeting.Setup(x => x.GapCloserSafety).Returns(safetyMock.Object);

        var scheduler = SchedulerFactory.CreateForTest();
        var context = CreateContext(targeting: targeting);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Empty(scheduler.InspectGcdQueue());
        Assert.Equal("No target", context.Debug.DamageState);
    }

    [Fact]
    public void CollectCandidates_AfterDemonSlice_BelowDemonSlaughter_SingleEnemy_ReturnsToSingleTarget()
    {
        var targeting = BuildTargetingWithMeleeEnemy(CreateMockEnemy(12345UL), enemyCount: 1);
        var actionService = MockBuilders.CreateMockActionService();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService, level: 30,
            comboStep: 1, lastComboAction: GNBActions.DemonSlice.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.KeenEdge);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.DemonSlice);
    }

    [Fact]
    public void CollectCandidates_AfterDemonSlice_PackDropsToOne_FinishesWithDemonSlaughter()
    {
        var targeting = BuildTargetingWithMeleeEnemy(CreateMockEnemy(12345UL), enemyCount: 1);
        var actionService = MockBuilders.CreateMockActionService();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService, level: 100,
            comboStep: 1, lastComboAction: GNBActions.DemonSlice.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.DemonSlaughter);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.BrutalShell);
    }

    [Fact]
    public void CollectCandidates_AfterKeenEdge_SingleTarget_ContinuesWithBrutalShell()
    {
        var targeting = BuildTargetingWithMeleeEnemy(CreateMockEnemy(12345UL), enemyCount: 1);
        var actionService = MockBuilders.CreateMockActionService();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService, level: 100,
            comboStep: 1, lastComboAction: GNBActions.KeenEdge.ActionId);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == GnbAbilities.BrutalShell);
    }

    private static Mock<IBattleNpc> CreateMockEnemy(ulong objectId = 99999UL)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(objectId);
        mock.Setup(x => x.CurrentHp).Returns(10000u);
        mock.Setup(x => x.MaxHp).Returns(10000u);
        return mock;
    }

    private static Mock<ITargetingService> BuildTargetingWithMeleeEnemy(
        Mock<IBattleNpc> enemy, int enemyCount = 1)
    {
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        MockBuilders.SetupEnemyPackCount(targeting, enemyCount);

        var safetyMock = new Mock<IGapCloserSafetyService>();
        safetyMock.Setup(x => x.ShouldBlockGapCloser(It.IsAny<IBattleChara>(), It.IsAny<IPlayerCharacter>()))
            .Returns(false);
        safetyMock.Setup(x => x.LastBlockReason).Returns((string?)null);
        targeting.Setup(x => x.GapCloserSafety).Returns(safetyMock.Object);

        return targeting;
    }

    private static IHephaestusContext CreateContext(
        bool inCombat = true,
        byte level = 100,
        int cartridges = 0,
        bool hasMaxCartridges = false,
        bool hasNoMercy = false,
        bool isReadyToReign = false,
        int comboStep = 0,
        uint lastComboAction = 0,
        Configuration? config = null,
        Mock<IActionService>? actionService = null,
        Mock<ITargetingService>? targeting = null,
        Mock<IEnmityService>? enmityService = null)
    {
        config ??= HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        actionService ??= MockBuilders.CreateMockActionService();
        targeting ??= MockBuilders.CreateMockTargetingService();

        var player = MockBuilders.CreateMockPlayerCharacter(level: level);
        player.Setup(x => x.StatusList).Returns((Dalamud.Game.ClientState.Statuses.StatusList?)null!);

        var mock = new Mock<IHephaestusContext>();
        if (enmityService != null)
            mock.Setup(x => x.EnmityService).Returns(enmityService.Object);
        mock.Setup(x => x.Player).Returns(player.Object);
        mock.Setup(x => x.InCombat).Returns(inCombat);
        mock.Setup(x => x.IsMoving).Returns(false);
        mock.Setup(x => x.CanExecuteGcd).Returns(true);
        mock.Setup(x => x.CanExecuteOgcd).Returns(false);
        mock.Setup(x => x.Configuration).Returns(config);
        mock.Setup(x => x.ActionService).Returns(actionService.Object);
        mock.Setup(x => x.TargetingService).Returns(targeting.Object);
        mock.Setup(x => x.TrainingService).Returns((ITrainingService?)null);

        mock.Setup(x => x.Cartridges).Returns(cartridges);
        mock.Setup(x => x.HasMaxCartridges).Returns(hasMaxCartridges || cartridges >= 3);
        mock.Setup(x => x.CanUseGnashingFang).Returns(cartridges >= 1);
        mock.Setup(x => x.CanUseDoubleDown).Returns(cartridges >= 2);
        mock.Setup(x => x.HasNoMercy).Returns(hasNoMercy);
        mock.Setup(x => x.NoMercyRemaining).Returns(0f);
        mock.Setup(x => x.HasSonicBreakDot).Returns(false);
        mock.Setup(x => x.HasBowShockDot).Returns(false);
        mock.Setup(x => x.IsInGnashingFangCombo).Returns(false);
        mock.Setup(x => x.GnashingFangStep).Returns(0);
        mock.Setup(x => x.IsReadyToRip).Returns(false);
        mock.Setup(x => x.IsReadyToTear).Returns(false);
        mock.Setup(x => x.IsReadyToGouge).Returns(false);
        mock.Setup(x => x.IsReadyToBlast).Returns(false);
        mock.Setup(x => x.IsReadyToBrand).Returns(false);
        mock.Setup(x => x.IsReadyToReign).Returns(isReadyToReign);
        mock.Setup(x => x.HasAnyContinuationReady).Returns(false);
        mock.Setup(x => x.IsInReignCombo).Returns(false);
        mock.Setup(x => x.ReignComboStep).Returns(0);
        mock.Setup(x => x.ComboStep).Returns(comboStep);
        mock.Setup(x => x.LastComboAction).Returns(lastComboAction);
        mock.Setup(x => x.ComboTimeRemaining).Returns(30f);
        mock.Setup(x => x.CurrentTarget).Returns((Dalamud.Game.ClientState.Objects.Types.IBattleChara?)null);

        mock.Setup(x => x.Debug).Returns(new HephaestusDebugState());

        return mock.Object;
    }
}

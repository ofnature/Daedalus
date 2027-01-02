using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.HephaestusCore.Abilities;
using Daedalus.Rotation.HephaestusCore.Context;
using Daedalus.Rotation.HephaestusCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.HephaestusCore;

public class GnbSchedulerRegressionTests
{
    private readonly DamageModule _module = new();

    // The Continuation weave consumes ReadyToRip before the next GCD, so the combo steps
    // must be gated on AmmoComboStep, not on the buff.
    [Fact]
    public void Regression_GnashingFangCombo_BothStepsPushed_Regardless_Of_Continuation_Weave()
    {
        var enemy = CreateMockEnemy(11111UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 1, level: 60,
            isReadyToRip: false, isReadyToTear: false, isReadyToGouge: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.SavageClaw && c.Priority == 1);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.WickedTalon && c.Priority == 1);

        Assert.NotNull(GnbAbilities.SavageClaw.ComboStep);
        Assert.NotNull(GnbAbilities.WickedTalon.ComboStep);
    }

    // GetAdjustedActionId(ReignOfBeasts) keeps returning ReignOfBeasts mid-chain, so Noble Blood
    // and Lion Heart are tracked through AmmoComboStep 3 and 4.
    [Fact]
    public void Regression_ReignChain_AllThreeStepsPushed_AtPriority2()
    {
        var enemy = CreateMockEnemy(22222UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        // isReadyToReign=false simulates mid-chain.
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 100, isReadyToReign: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.ReignOfBeasts && c.Priority == 2);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.NobleBlood    && c.Priority == 2);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.LionHeart     && c.Priority == 2);

        Assert.NotNull(GnbAbilities.NobleBlood.ComboStep);
        Assert.NotNull(GnbAbilities.LionHeart.ComboStep);
    }

    // Gnashing Fang is held only when No Mercy is under 8s away.
    [Fact]
    public void Regression_GnashingFang_NotHeld_When_NoMercyCooldown_Exceeds_30s()
    {
        var enemy = CreateMockEnemy(33333UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        actionService.Setup(x => x.GetCooldownRemaining(GNBActions.NoMercy.ActionId)).Returns(35f);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 1, level: 60,
            hasNoMercy: false, hasMaxCartridges: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.GnashingFang && c.Priority == 5);
    }

    [Fact]
    public void Regression_FatedBrand_PushedAsContinuation_AtLevel96Plus()
    {
        var enemy = CreateMockEnemy(44444UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableContinuation = true;

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 0, level: 96, config: config);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var ogcd = scheduler.InspectOgcdQueue();
        Assert.Contains(ogcd, c => c.Behavior == GnbAbilities.FatedBrand && c.Priority == 1);

        Assert.Equal(GNBActions.StatusIds.ReadyToBrand, GnbAbilities.FatedBrand.ProcBuff);
    }

    [Fact]
    public void Regression_CartridgeOvercap_BurstStrike_OutprioritizesSolidBarrel_AtTwoCartridges()
    {
        var enemy = CreateMockEnemy(55555UL);
        var targeting = BuildTargetingWithMeleeEnemy(enemy);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        // 2 cartridges on combo step 2: Solid Barrel would overcap.
        var context = CreateContext(targeting: targeting, actionService: actionService,
            cartridges: 2, comboStep: 2, level: 80);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.BurstStrike && c.Priority == 6);
        Assert.Contains(gcd, c => c.Behavior == GnbAbilities.SolidBarrel  && c.Priority == 7);

        var burstStrike = gcd.First(c => c.Behavior == GnbAbilities.BurstStrike);
        var solidBarrel = gcd.First(c => c.Behavior == GnbAbilities.SolidBarrel);
        Assert.True(burstStrike.Priority < solidBarrel.Priority,
            "BurstStrike (overcap prevention) must outrank SolidBarrel so cartridges are spent before the finisher generates another");
    }

    [Fact]
    public void Regression_EnableDamageFalse_NoDamageGcdsPushed()
    {
        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        config.Tank.EnableDamage = false;

        var scheduler = SchedulerFactory.CreateForTest();
        var context = CreateContext(inCombat: true, config: config,
            cartridges: 3, level: 100);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        var gcd = scheduler.InspectGcdQueue();
        var ogcd = scheduler.InspectOgcdQueue();

        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.GnashingFang);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.SavageClaw);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.WickedTalon);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.BurstStrike);
        Assert.DoesNotContain(gcd, c => c.Behavior == GnbAbilities.ReignOfBeasts);

        Assert.Equal("Disabled", context.Debug.DamageState);
    }

    [Fact]
    public void Regression_EnableContinuationFalse_NoContinuationOgcdsPushed()
    {
        var enemy = CreateMockEnemy(77777UL);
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

    // UseAction rejects replacement action ids and returns false, so Noble Blood and Lion Heart
    // must dispatch through the Reign of Beasts base id.
    [Fact]
    public void Regression_ReignChainSteps_UseReplacementBaseId_EqualToReignOfBeasts()
    {
        Assert.Equal(GNBActions.ReignOfBeasts.ActionId, GnbAbilities.NobleBlood.ReplacementBaseId);
        Assert.Equal(GNBActions.ReignOfBeasts.ActionId, GnbAbilities.LionHeart.ReplacementBaseId);

        Assert.Null(GnbAbilities.ReignOfBeasts.ReplacementBaseId);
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
        targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemyCount);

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
        bool isReadyToRip = false,
        bool isReadyToTear = false,
        bool isReadyToGouge = false,
        int comboStep = 0,
        uint lastComboAction = 0,
        Configuration? config = null,
        Mock<IActionService>? actionService = null,
        Mock<ITargetingService>? targeting = null)
    {
        config ??= HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        actionService ??= MockBuilders.CreateMockActionService();
        targeting ??= MockBuilders.CreateMockTargetingService();

        var player = MockBuilders.CreateMockPlayerCharacter(level: level);
        player.Setup(x => x.StatusList).Returns((Dalamud.Game.ClientState.Statuses.StatusList?)null!);

        var mock = new Mock<IHephaestusContext>();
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
        mock.Setup(x => x.IsReadyToRip).Returns(isReadyToRip);
        mock.Setup(x => x.IsReadyToTear).Returns(isReadyToTear);
        mock.Setup(x => x.IsReadyToGouge).Returns(isReadyToGouge);
        mock.Setup(x => x.IsReadyToBlast).Returns(false);
        mock.Setup(x => x.IsReadyToBrand).Returns(false);
        mock.Setup(x => x.IsReadyToReign).Returns(isReadyToReign);
        mock.Setup(x => x.HasAnyContinuationReady).Returns(false);
        mock.Setup(x => x.IsInReignCombo).Returns(false);
        mock.Setup(x => x.ReignComboStep).Returns(0);
        mock.Setup(x => x.ComboStep).Returns(comboStep);
        mock.Setup(x => x.LastComboAction).Returns(lastComboAction);
        mock.Setup(x => x.ComboTimeRemaining).Returns(30f);
        mock.Setup(x => x.CurrentTarget).Returns((IBattleChara?)null);

        mock.Setup(x => x.Debug).Returns(new HephaestusDebugState());

        return mock.Object;
    }
}

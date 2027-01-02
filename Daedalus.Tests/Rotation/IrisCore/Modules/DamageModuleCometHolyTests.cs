using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Rotation.IrisCore.Abilities;
using Daedalus.Rotation.IrisCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Daedalus.Tests.Rotation.IrisCore;
using Xunit;

namespace Daedalus.Tests.Rotation.IrisCore.Modules;

// Black paint is paint stacks plus the Monochrome Tones status, not a gauge flag:
// Holy = paint > 0 and no Monochrome, Comet = paint > 0 with Monochrome.
public class DamageModuleCometHolyTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void Comet_Pushed_WhenBlackPaintAvailable()
    {
        var scheduler = Collect(whitePaint: 5, hasBlackPaint: true, hasMonochromeTones: true);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == IrisAbilities.CometInBlack);
    }

    [Fact]
    public void Holy_NotPushed_WhileMonochromeTonesUp()
    {
        // The button is morphed to Comet, so the raw Holy id is rejected.
        var scheduler = Collect(whitePaint: 5, hasBlackPaint: true, hasMonochromeTones: true);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == IrisAbilities.HolyInWhite);
    }

    [Fact]
    public void Holy_Pushed_WithPooledPaintAndNoMonochrome()
    {
        var scheduler = Collect(whitePaint: 5, hasBlackPaint: false, hasMonochromeTones: false, paletteGauge: 100);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == IrisAbilities.HolyInWhite);
    }

    [Fact]
    public void Comet_NotPushed_WithoutBlackPaint()
    {
        var scheduler = Collect(whitePaint: 5, hasBlackPaint: false, hasMonochromeTones: false);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == IrisAbilities.CometInBlack);
    }

    private Daedalus.Rotation.Common.Scheduling.RotationScheduler Collect(
        int whitePaint,
        bool hasBlackPaint,
        bool hasMonochromeTones,
        int paletteGauge = 100)
    {
        var enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);

        var actionService = MockBuilders.CreateMockActionService();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = IrisTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: 100,
            inCombat: true,
            paletteGauge: paletteGauge,
            whitePaint: whitePaint,
            hasWhitePaint: whitePaint > 0,
            hasBlackPaint: hasBlackPaint,
            hasMonochromeTones: hasMonochromeTones);

        _module.CollectCandidates(context, scheduler, isMoving: false);
        return scheduler;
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

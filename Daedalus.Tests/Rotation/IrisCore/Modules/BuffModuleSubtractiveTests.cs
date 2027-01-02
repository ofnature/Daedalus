using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.IrisCore.Abilities;
using Daedalus.Rotation.IrisCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Daedalus.Tests.Rotation.IrisCore;
using Xunit;

namespace Daedalus.Tests.Rotation.IrisCore.Modules;

// Subtractive Palette is usable at PaletteGauge >= 50 or with Subtractive Spectrum (as in RSR).
// Black paint only exists after the press, so no hold may wait on it.
public class BuffModuleSubtractiveTests
{
    private readonly BuffModule _module = new();

    [Fact]
    public void SubtractivePalette_Pushed_WhenSpectrumUp_EvenAtLowGauge()
    {
        // Spectrum (from Starry Muse) makes the press free.
        var scheduler = Collect(paletteGauge: 25, hasSubtractiveSpectrum: true);
        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == IrisAbilities.SubtractivePalette);
    }

    [Fact]
    public void SubtractivePalette_Pushed_At75GaugeOutsideBurst()
    {
        var scheduler = Collect(paletteGauge: 75);
        Assert.Contains(scheduler.InspectOgcdQueue(), c => c.Behavior == IrisAbilities.SubtractivePalette);
    }

    [Fact]
    public void SubtractivePalette_NotPushed_WhileMonochromeTonesUp()
    {
        // The game disallows the press until Comet in Black spends the black paint.
        var scheduler = Collect(paletteGauge: 100, hasMonochromeTones: true);
        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == IrisAbilities.SubtractivePalette);
    }

    [Fact]
    public void SubtractivePalette_Held_BelowPoolThresholdOutsideBurst_WithoutSpectrum()
    {
        // 50-74 gauge outside burst without Spectrum pools for the burst window.
        var scheduler = Collect(paletteGauge: 60);
        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == IrisAbilities.SubtractivePalette);
    }

    [Fact]
    public void SubtractivePalette_NotPushed_WhenStacksAlreadyActive()
    {
        var scheduler = Collect(paletteGauge: 100, hasSubtractivePalette: true);
        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == IrisAbilities.SubtractivePalette);
    }

    private Daedalus.Rotation.Common.Scheduling.RotationScheduler Collect(
        int paletteGauge,
        bool hasSubtractiveSpectrum = false,
        bool hasMonochromeTones = false,
        bool hasSubtractivePalette = false)
    {
        var enemy = CreateMockEnemy();
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);

        var actionService = MockBuilders.CreateMockActionService();
        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);
        var context = IrisTestContext.Create(
            actionService: actionService,
            targetingService: targeting,
            level: 100,
            inCombat: true,
            canExecuteOgcd: true,
            paletteGauge: paletteGauge,
            canUseSubtractivePalette: paletteGauge >= 50 || hasSubtractiveSpectrum,
            subtractivePaletteReady: !hasSubtractivePalette,
            hasSubtractiveSpectrum: hasSubtractiveSpectrum,
            hasMonochromeTones: hasMonochromeTones,
            hasSubtractivePalette: hasSubtractivePalette);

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

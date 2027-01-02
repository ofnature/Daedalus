using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.AresCore.Abilities;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.HephaestusCore.Abilities;
using Daedalus.Data;
using Daedalus.Rotation.NyxCore.Abilities;
using Daedalus.Rotation.ThemisCore.Abilities;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.AresCore;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Daedalus.Tests.Rotation.HephaestusCore;
using Daedalus.Tests.Rotation.NyxCore;
using Daedalus.Tests.Rotation.ThemisCore;
using Moq;

namespace Daedalus.Tests.Rotation.Common;

/// <summary>Low Blow is learned at 12 and Interject at 18; below 18 a tank interrupts with Low Blow.</summary>
public class TankInterruptLevelGateTests
{
    private static Mock<IBattleNpc> CastingEnemy()
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.EntityId).Returns(0x40000001u);
        enemy.Setup(x => x.GameObjectId).Returns(0x40000001ul);
        enemy.Setup(x => x.IsCasting).Returns(true);
        enemy.Setup(x => x.IsCastInterruptible).Returns(true);
        enemy.Setup(x => x.TotalCastTime).Returns(3f);
        enemy.Setup(x => x.CurrentCastTime).Returns(1.5f);
        return enemy;
    }

    private static Mock<ITargetingService> TargetingReturning(IBattleNpc enemy)
    {
        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy);
        return targeting;
    }

    private static List<AbilityBehavior> Queued(RotationScheduler scheduler)
        => scheduler.InspectOgcdQueue().Select(c => c.Behavior).ToList();

    private static List<AbilityBehavior> CollectAres(byte level)
    {
        var config = AresTestContext.CreateDefaultWarriorConfiguration();
        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = AresTestContext.CreateMock(config: config, level: level, canExecuteOgcd: true);
        Mock.Get(context).Setup(x => x.CurrentTarget).Returns(CastingEnemy().Object);
        new Daedalus.Rotation.AresCore.Modules.MitigationModule().CollectCandidates(context, scheduler, isMoving: false);
        return Queued(scheduler);
    }

    private static List<AbilityBehavior> CollectNyx(byte level)
    {
        var config = NyxTestContext.CreateDefaultDarkKnightConfiguration();
        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = NyxTestContext.Create(
            config: config, level: level, canExecuteOgcd: true,
            targetingService: TargetingReturning(CastingEnemy().Object));
        new Daedalus.Rotation.NyxCore.Modules.MitigationModule().CollectCandidates(context, scheduler, isMoving: false);
        return Queued(scheduler);
    }

    private static List<AbilityBehavior> CollectThemis(byte level)
    {
        var config = ThemisTestContext.CreateDefaultPaladinConfiguration();
        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = ThemisTestContext.Create(
            config: config, level: level, canExecuteOgcd: true,
            targetingService: TargetingReturning(CastingEnemy().Object));
        new Daedalus.Rotation.ThemisCore.Modules.MitigationModule().CollectCandidates(context, scheduler, isMoving: false);
        return Queued(scheduler);
    }

    private static List<AbilityBehavior> CollectGnb(byte level, bool interjectReady)
    {
        var config = HephaestusTestContext.CreateDefaultGunbreakerConfiguration();
        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var actions = MockBuilders.CreateMockActionService(
            isActionReady: id => interjectReady || id != RoleActions.Interject.ActionId, canExecuteOgcd: true);
        var context = HephaestusTestContext.Create(
            config: config, level: level, canExecuteOgcd: true, actionService: actions,
            targetingService: TargetingReturning(CastingEnemy().Object));
        new Daedalus.Rotation.HephaestusCore.Modules.MitigationModule().CollectCandidates(context, scheduler, isMoving: false);
        return Queued(scheduler);
    }

    [Fact]
    public void Gunbreaker_InterjectReady_UsesInterject()
    {
        Assert.Contains(GnbAbilities.Interject, CollectGnb(level: 100, interjectReady: true));
    }

    [Fact]
    public void Gunbreaker_InterjectOnCooldown_FallsBackToLowBlow()
    {
        var queued = CollectGnb(level: 100, interjectReady: false);
        Assert.Contains(GnbAbilities.LowBlow, queued);
        Assert.DoesNotContain(GnbAbilities.Interject, queued);
    }

    [Fact]
    public void Warrior_BelowInterjectLevel_UsesLowBlow()
    {
        var queued = CollectAres(level: 15);
        Assert.Contains(AresAbilities.LowBlow, queued);
        Assert.DoesNotContain(AresAbilities.Interject, queued);
    }

    [Fact]
    public void Warrior_AtInterjectLevel_UsesInterject()
    {
        Assert.Contains(AresAbilities.Interject, CollectAres(level: 100));
    }

    [Fact]
    public void DarkKnight_BelowInterjectLevel_UsesLowBlow()
    {
        var queued = CollectNyx(level: 15);
        Assert.Contains(NyxAbilities.LowBlow, queued);
        Assert.DoesNotContain(NyxAbilities.Interject, queued);
    }

    [Fact]
    public void DarkKnight_WithoutPartyCoordination_UsesInterject()
    {
        Assert.Contains(NyxAbilities.Interject, CollectNyx(level: 100));
    }

    [Fact]
    public void Paladin_BelowInterjectLevel_UsesLowBlow()
    {
        var queued = CollectThemis(level: 15);
        Assert.Contains(ThemisAbilities.LowBlow, queued);
        Assert.DoesNotContain(ThemisAbilities.Interject, queued);
    }

    [Fact]
    public void Paladin_AtInterjectLevel_UsesInterject()
    {
        Assert.Contains(ThemisAbilities.Interject, CollectThemis(level: 100));
    }

    [Fact]
    public void Warrior_BelowLowBlowLevel_DoesNotInterrupt()
    {
        var queued = CollectAres(level: 10);
        Assert.DoesNotContain(AresAbilities.LowBlow, queued);
        Assert.DoesNotContain(AresAbilities.Interject, queued);
    }
}

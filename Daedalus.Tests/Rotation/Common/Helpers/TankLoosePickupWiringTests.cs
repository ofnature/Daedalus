using System;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.AresCore.Abilities;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Rotation.HephaestusCore.Abilities;
using Daedalus.Rotation.NyxCore.Abilities;
using Daedalus.Rotation.ThemisCore.Abilities;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.AresCore;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Daedalus.Tests.Rotation.HephaestusCore;
using Daedalus.Tests.Rotation.NyxCore;
using Daedalus.Tests.Rotation.ThemisCore;
using Xunit;
using AresDamage = Daedalus.Rotation.AresCore.Modules.DamageModule;
using HephaestusDamage = Daedalus.Rotation.HephaestusCore.Modules.DamageModule;
using NyxDamage = Daedalus.Rotation.NyxCore.Modules.DamageModule;
using ThemisDamage = Daedalus.Rotation.ThemisCore.Modules.DamageModule;

namespace Daedalus.Tests.Rotation.Common.Helpers;

/// <summary>
/// Each tank's damage module asks for a loose mob on every pass and throws its own ranged GCD at it.
/// The old ranged tag fired only while moving, inside a duty and between combos, so a tank standing in
/// melee never used it — which is exactly where it stood when the mob came onto the healers.
/// </summary>
public sealed class TankLoosePickupWiringTests
{
    private const ulong MeleeId = 111UL;
    private const ulong LooseId = 222UL;

    private static IBattleNpc Mob(ulong id)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(id);
        mock.Setup(x => x.CurrentHp).Returns(10000u);
        mock.Setup(x => x.MaxHp).Returns(10000u);
        return mock.Object;
    }

    /// <summary>A melee target under the tank, and one mob loose on an ally.</summary>
    private static Mock<ITargetingService> Targeting(bool loose = true, bool paused = false, bool chasing = false)
    {
        var melee = Mob(MeleeId);
        var targeting = MockBuilders.CreateMockTargetingService(countEnemiesInRange: 1);
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(paused);
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(melee);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(melee);
        targeting.Setup(x => x.FindNearbyEnemy(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(chasing ? melee : null);
        targeting.Setup(x => x.FindLooseEnemyOnAlly(
                It.IsAny<float>(), It.IsAny<IPlayerCharacter>(), It.IsAny<Func<ulong, bool>?>()))
            .Returns(loose ? Mob(LooseId) : null);
        return targeting;
    }

    private static RotationScheduler Warrior(Mock<ITargetingService> targeting, bool inCombat = true,
        uint lastComboAction = 0, int comboStep = 0)
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = AresTestContext.CreateMock(
            inCombat: inCombat, comboStep: comboStep, lastComboAction: lastComboAction, targetingService: targeting);
        new AresDamage().CollectCandidates(context, scheduler, isMoving: false);
        return scheduler;
    }

    private static void AssertThrownFirst(RotationScheduler scheduler, AbilityBehavior rangedGcd)
    {
        var queue = scheduler.InspectGcdQueue();
        var pickup = Assert.Single(queue, c => c.Behavior == rangedGcd);
        Assert.Equal(LooseId, pickup.TargetId);
        Assert.All(queue.Where(c => c.Behavior != rangedGcd), c => Assert.True(c.Priority > pickup.Priority));
    }

    /// <summary>THE regression: standing still, in melee on its own target, the tank still throws.</summary>
    [Fact]
    public void Warrior_StandingInMelee_ThrowsTomahawkAtTheLooseMob_AheadOfItsRotation()
    {
        var scheduler = Warrior(Targeting());

        AssertThrownFirst(scheduler, AresAbilities.Tomahawk);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior != AresAbilities.Tomahawk);
    }

    [Fact]
    public void Warrior_MidCombo_StillThrows()
    {
        var scheduler = Warrior(Targeting(), lastComboAction: WARActions.HeavySwing.ActionId, comboStep: 1);

        AssertThrownFirst(scheduler, AresAbilities.Tomahawk);
    }

    [Fact]
    public void Warrior_WithNoHardTarget_StillThrows()
    {
        var scheduler = Warrior(Targeting(paused: true));

        AssertThrownFirst(scheduler, AresAbilities.Tomahawk);
    }

    /// <summary>The scheduler keeps one candidate per action, so the pickup has to be queued before the transit filler.</summary>
    [Fact]
    public void Warrior_TheLooseMob_BeatsTheChasingPack_ToTheOneTomahawk()
    {
        var scheduler = Warrior(Targeting(paused: true, chasing: true));

        AssertThrownFirst(scheduler, AresAbilities.Tomahawk);
    }

    [Fact]
    public void Warrior_NothingLoose_RotationIsUntouched()
    {
        var scheduler = Warrior(Targeting(loose: false));

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == AresAbilities.Tomahawk);
        Assert.NotEmpty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void Warrior_OutOfCombat_ThrowsNothing()
    {
        var scheduler = Warrior(Targeting(), inCombat: false);

        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void Paladin_ThrowsShieldLob()
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = ThemisTestContext.Create(targetingService: Targeting());

        new ThemisDamage().CollectCandidates(context, scheduler, isMoving: false);

        AssertThrownFirst(scheduler, ThemisAbilities.ShieldLob);
    }

    [Fact]
    public void DarkKnight_ThrowsUnmend()
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = NyxTestContext.Create(targetingService: Targeting());

        new NyxDamage().CollectCandidates(context, scheduler, isMoving: false);

        AssertThrownFirst(scheduler, NyxAbilities.Unmend);
    }

    [Fact]
    public void Gunbreaker_ThrowsLightningShot()
    {
        var scheduler = SchedulerFactory.CreateForTest();
        var context = HephaestusTestContext.Create(targetingService: Targeting());

        new HephaestusDamage().CollectCandidates(context, scheduler, isMoving: false);

        AssertThrownFirst(scheduler, GnbAbilities.LightningShot);
    }
}

using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;
using Daedalus.Rotation.ProteusCore.Helpers;
using Daedalus.Rotation.ProteusCore.Modules;
using Daedalus.Services.Action;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ProteusCore;

[Collection("BluStaticState")] // BluMimicryCommand is static, so serialize with the wave-2 suite
public class ProteusTests
{
    [Theory]
    [InlineData(JobRegistry.Paladin, BluRole.Tank, true)]
    [InlineData(JobRegistry.WhiteMage, BluRole.Healer, true)]
    [InlineData(JobRegistry.Samurai, BluRole.Dps, true)]
    [InlineData(JobRegistry.Paladin, BluRole.Dps, false)]
    [InlineData(JobRegistry.WhiteMage, BluRole.Tank, false)]
    [InlineData(0u, BluRole.Dps, false)] // unresolved job never matches
    public void MimicryScan_MatchesRole(uint jobId, BluRole role, bool expected)
    {
        Assert.Equal(expected, MimicryScanHelper.MatchesRole(jobId, role));
    }

    [Fact]
    public void Spellbook_Has124UniqueSpells()
    {
        Assert.Equal(124, BLUSpellbook.All.Length);
        Assert.Equal(124, BLUSpellbook.All.Select(e => e.Number).Distinct().Count());
        Assert.Equal(124, BLUSpellbook.All.Select(e => e.ActionId).Distinct().Count());
        Assert.All(BLUSpellbook.All, e => Assert.False(string.IsNullOrWhiteSpace(e.SourceName)));
    }

    [Fact]
    public void Spellbook_SourceKinds_MatchGameSheets()
    {
        // From AozActionTransient: 1 unlock spell, 13 Whalaqee Totem quest rewards, the rest duties and open world.
        Assert.Equal(1, BLUSpellbook.All.Count(e => e.Source == BLUSpellSource.JobUnlock));
        Assert.Equal(13, BLUSpellbook.All.Count(e => e.Source == BLUSpellSource.WhalaqeeTotem));
        Assert.Equal(124, BLUSpellbook.All.Count(e =>
            e.Source is BLUSpellSource.JobUnlock or BLUSpellSource.WhalaqeeTotem
                     or BLUSpellSource.Duty or BLUSpellSource.OpenWorld));
    }

    [Fact]
    public void Spellbook_KitIdsAgree_WithActionDefinitions()
    {
        // The rotation kit's ids must match the sheet-generated spellbook.
        var byName = BLUSpellbook.All.ToDictionary(e => e.Name, e => e.ActionId);
        Assert.Equal(byName["Sonic Boom"], BLUActions.SonicBoom.ActionId);
        Assert.Equal(byName["Mighty Guard"], BLUActions.MightyGuard.ActionId);
        Assert.Equal(byName["Diamondback"], BLUActions.Diamondback.ActionId);
        Assert.Equal(byName["White Wind"], BLUActions.WhiteWind.ActionId);
        Assert.Equal(byName["Aetheric Mimicry"], BLUActions.AethericMimicry.ActionId);
        Assert.Equal(byName["Goblin Punch"], BLUActions.GoblinPunch.ActionId);
    }

    [Fact]
    public void BuffModule_TankRole_PushesMightyGuard_WhenStanceMissing()
    {
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: false);
        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MightyGuard);
    }

    [Fact]
    public void BuffModule_DpsRole_DropsMightyGuard_WhenStanceStuckOn()
    {
        // Mighty Guard cuts damage dealt by 40%, so leaving the tank role toggles it off.
        var (context, scheduler) = Harness(role: BluRole.Dps, hasMightyGuard: true);
        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);
        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MightyGuard);
    }

    [Fact]
    public void BuffModule_TankRole_StanceActive_NoRedundantPush()
    {
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true);
        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);
        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MightyGuard);
    }

    [Fact]
    public void DamageModule_TankRole_PushesGoblinPunchFiller()
    {
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true);
        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        var gcd = scheduler.InspectGcdQueue();
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.GoblinPunch);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom);
    }

    [Fact]
    public void DamageModule_DpsRole_NoGoblinPunch_SonicBoomFiller()
    {
        var (context, scheduler) = Harness(role: BluRole.Dps, hasMightyGuard: false);
        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        var gcd = scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.GoblinPunch);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SonicBoom);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.WaterCannon);
    }

    [Fact]
    public void DamageModule_Diamondback_LocksEverything()
    {
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true, hasDiamondback: true);
        new DamageModule().CollectCandidates(context, scheduler, isMoving: false);
        Assert.Empty(scheduler.InspectGcdQueue());
    }

    [Fact]
    public void BuffModule_MimicryNotSlotted_NoPush_NoBlacklistChurn()
    {
        // An unslotted Mimicry never lands, so its grace window would blacklist a valid target.
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true);
        Mock.Get(context).Setup(x => x.HasCorrectMimicry).Returns(false);
        Mock.Get(context).Setup(x => x.IsSpellUsable(BLUActions.AethericMimicry.ActionId)).Returns(false);

        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.AethericMimicry);
        Assert.Equal("Mimicry not slotted", context.Debug.MimicryState);
    }

    [Fact]
    public void BuffModule_NeverCastsMimicryInsideDuty()
    {
        // Mimicry cannot be taken inside an instance. With no Condition service the harness reads as in-duty.
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true);
        Mock.Get(context).Setup(x => x.HasCorrectMimicry).Returns(false);

        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.AethericMimicry);
        Assert.Contains("BEFORE queuing", context.Debug.MimicryState);
    }

    [Fact]
    public void BuffModule_MightyGuardNotSlotted_NoPush()
    {
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: false);
        Mock.Get(context).Setup(x => x.IsSpellUsable(BLUActions.MightyGuard.ActionId)).Returns(false);

        new BuffModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MightyGuard);
    }

    [Fact]
    public void HealingModule_WhiteWindNotSlotted_NoPush()
    {
        var (context, scheduler) = Harness(role: BluRole.Healer, hasMightyGuard: false);
        Mock.Get(context).Setup(x => x.PartyHealthMetrics).Returns((0.5f, 0.4f, 3));
        Mock.Get(context).Setup(x => x.IsSpellUsable(BLUActions.WhiteWind.ActionId)).Returns(false);

        new HealingModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WhiteWind);
        Assert.Equal("White Wind not slotted", context.Debug.HealingState);
    }

    [Fact]
    public void HealingModule_WhiteWindSlotted_PushesOnHurtParty()
    {
        var (context, scheduler) = Harness(role: BluRole.Healer, hasMightyGuard: false);
        Mock.Get(context).Setup(x => x.PartyHealthMetrics).Returns((0.5f, 0.4f, 3));

        new HealingModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.WhiteWind);
    }

    [Fact]
    public void MitigationModule_DiamondbackNotSlotted_ReportsInsteadOfPushing()
    {
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true);
        Mock.Get(context).Setup(x => x.IsSpellUsable(BLUActions.Diamondback.ActionId)).Returns(false);

        new MitigationModule().CollectCandidates(context, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Diamondback);
        Assert.Equal("Diamondback not slotted", context.Debug.MitigationState);
    }

    [Fact]
    public void MitigationModule_HoldsDiamondbackWhileMoving()
    {
        // Diamondback is a 2s cast.
        var (context, scheduler) = Harness(role: BluRole.Tank, hasMightyGuard: true);

        new MitigationModule().CollectCandidates(context, scheduler, isMoving: true);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Diamondback);
        Assert.Equal("Diamondback (waiting: moving)", context.Debug.MitigationState);
    }

    private static (IProteusContext context, Daedalus.Rotation.Common.Scheduling.RotationScheduler scheduler)
        Harness(BluRole role, bool hasMightyGuard, bool hasDiamondback = false)
    {
        var config = new Configuration();
        config.BlueMage.Role = role;

        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(4242UL);
        enemy.Setup(x => x.CurrentHp).Returns(100000u);
        enemy.Setup(x => x.MaxHp).Returns(100000u);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        targeting.Setup(x => x.FindEnemyNeedingDot(
                It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);
        targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(1);

        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionLearned(It.IsAny<uint>())).Returns(true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);

        var player = MockBuilders.CreateMockPlayerCharacter(level: 80, currentHp: 100000, maxHp: 100000);

        var mock = new Mock<IProteusContext>();
        mock.Setup(x => x.Player).Returns(player.Object);
        mock.Setup(x => x.InCombat).Returns(true);
        mock.Setup(x => x.IsMoving).Returns(false);
        mock.Setup(x => x.Configuration).Returns(config);
        mock.Setup(x => x.ActionService).Returns(actionService.Object);
        mock.Setup(x => x.TargetingService).Returns(targeting.Object);
        mock.Setup(x => x.Role).Returns(role);
        mock.Setup(x => x.HasMightyGuard).Returns(hasMightyGuard);
        mock.Setup(x => x.HasDiamondback).Returns(hasDiamondback);
        mock.Setup(x => x.HasCorrectMimicry).Returns(true);
        mock.Setup(x => x.IsSpellUsable(It.IsAny<uint>())).Returns(true);
        mock.Setup(x => x.CurrentMp).Returns(10000);
        mock.Setup(x => x.PartyHealthMetrics).Returns((1f, 1f, 0));
        mock.Setup(x => x.Debug).Returns(new ProteusDebugState());
        mock.Setup(x => x.TrainingService).Returns((Daedalus.Services.Training.ITrainingService?)null);

        var objectTable = MockBuilders.CreateMockObjectTable();
        var partyList = MockBuilders.CreateMockPartyList(length: 0);
        mock.Setup(x => x.PartyList).Returns(partyList.Object);
        mock.Setup(x => x.PartyHelper).Returns(
            new Daedalus.Rotation.Common.Helpers.CasterPartyHelper(objectTable.Object, partyList.Object));
        mock.Setup(x => x.DebuffDetectionService).Returns(MockBuilders.CreateMockDebuffDetectionService().Object);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService, config: config);
        return (mock.Object, scheduler);
    }
}

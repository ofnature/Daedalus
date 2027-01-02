using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.ThanatosCore.Abilities;
using Daedalus.Rotation.ThanatosCore.Context;
using Daedalus.Rotation.ThanatosCore.Helpers;
using Daedalus.Rotation.ThanatosCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Party;
using Daedalus.Services.Targeting;
using Daedalus.Services.Training;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ThanatosCore.Modules;

public class DamageModuleBloodbathTests
{
    private readonly DamageModule _module = new();

    [Fact]
    public void CollectCandidates_HpBelowThreshold_PushesBloodbathAtPriority6()
    {
        var context = CreateContext(currentHp: 20000, maxHp: 50000, threshold: 0.50f, enableBloodbath: true, level: 100);
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        actionService.Setup(x => x.PlayerHasStatus(It.IsAny<uint>())).Returns(false);
        context.Setup(x => x.ActionService).Returns(actionService.Object);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);

        _module.CollectCandidates(context.Object, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectOgcdQueue(),
            c => c.Behavior == ThanatosAbilities.Bloodbath && c.Priority == 6);
    }

    [Fact]
    public void CollectCandidates_BloodbathDisabled_DoesNotPush()
    {
        var context = CreateContext(currentHp: 20000, maxHp: 50000, threshold: 0.50f, enableBloodbath: false, level: 100);
        var actionService = MockBuilders.CreateMockActionService();
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(true);
        actionService.Setup(x => x.PlayerHasStatus(It.IsAny<uint>())).Returns(false);
        context.Setup(x => x.ActionService).Returns(actionService.Object);

        var scheduler = SchedulerFactory.CreateForTest(actionService: actionService);

        _module.CollectCandidates(context.Object, scheduler, isMoving: false);

        Assert.DoesNotContain(scheduler.InspectOgcdQueue(), c => c.Behavior == ThanatosAbilities.Bloodbath);
    }

    private static Mock<IThanatosContext> CreateContext(
        uint currentHp, uint maxHp, float threshold, bool enableBloodbath, byte level)
    {
        var config = new Configuration
        {
            Enabled = true,
            EnableDamage = true,
            MeleeShared = new MeleeSharedConfig
            {
                EnableBloodbath = enableBloodbath,
                BloodbathHpThreshold = threshold,
            },
        };

        var player = MockBuilders.CreateMockPlayerCharacter(level: level, currentHp: currentHp, maxHp: maxHp);
        player.Setup(x => x.StatusList).Returns((Dalamud.Game.ClientState.Statuses.StatusList?)null!);

        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(99999UL);
        enemy.Setup(x => x.CurrentHp).Returns(10000u);
        enemy.Setup(x => x.MaxHp).Returns(10000u);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemyForAction(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<uint>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);

        var objectTable = MockBuilders.CreateMockObjectTable();
        var partyList = MockBuilders.CreateMockPartyList();
        var statusHelper = new ThanatosStatusHelper();
        var partyHelper = new Daedalus.Rotation.Common.Helpers.MeleeDpsPartyHelper(objectTable.Object, partyList.Object);
        var debug = new ThanatosDebugState();
        var actionService = MockBuilders.CreateMockActionService();

        var mock = new Mock<IThanatosContext>();
        mock.Setup(x => x.Player).Returns(player.Object);
        mock.Setup(x => x.InCombat).Returns(true);
        mock.Setup(x => x.IsMoving).Returns(false);
        mock.Setup(x => x.CanExecuteGcd).Returns(true);
        mock.Setup(x => x.CanExecuteOgcd).Returns(false);
        mock.Setup(x => x.Configuration).Returns(config);
        mock.Setup(x => x.ActionService).Returns(actionService.Object);
        mock.Setup(x => x.TargetingService).Returns(targeting.Object);
        mock.Setup(x => x.TrainingService).Returns((ITrainingService?)null);
        mock.Setup(x => x.PartyCoordinationService).Returns((IPartyCoordinationService?)null);
        mock.Setup(x => x.TimelineService).Returns((Daedalus.Timeline.ITimelineService?)null);
        mock.Setup(x => x.StatusHelper).Returns(statusHelper);
        mock.Setup(x => x.PartyHelper).Returns(partyHelper);
        mock.Setup(x => x.PartyList).Returns(partyList.Object);
        mock.Setup(x => x.ComboStep).Returns(0);
        mock.Setup(x => x.LastComboAction).Returns(0u);
        mock.Setup(x => x.ComboTimeRemaining).Returns(0f);
        mock.Setup(x => x.IsAtRear).Returns(false);
        mock.Setup(x => x.IsAtFlank).Returns(false);
        mock.Setup(x => x.TargetHasPositionalImmunity).Returns(false);
        mock.Setup(x => x.HasTrueNorth).Returns(false);
        mock.Setup(x => x.Soul).Returns(0);
        mock.Setup(x => x.Shroud).Returns(0);
        mock.Setup(x => x.LemureShroud).Returns(0);
        mock.Setup(x => x.VoidShroud).Returns(0);
        mock.Setup(x => x.IsEnshrouded).Returns(false);
        mock.Setup(x => x.EnshroudTimer).Returns(0f);
        mock.Setup(x => x.HasSoulReaver).Returns(false);
        mock.Setup(x => x.SoulReaverStacks).Returns(0);
        mock.Setup(x => x.HasEnhancedGibbet).Returns(false);
        mock.Setup(x => x.HasEnhancedGallows).Returns(false);
        mock.Setup(x => x.HasEnhancedVoidReaping).Returns(false);
        mock.Setup(x => x.HasEnhancedCrossReaping).Returns(false);
        mock.Setup(x => x.HasArcaneCircle).Returns(false);
        mock.Setup(x => x.ArcaneCircleRemaining).Returns(0f);
        mock.Setup(x => x.HasBloodsownCircle).Returns(false);
        mock.Setup(x => x.ImmortalSacrificeStacks).Returns(0);
        mock.Setup(x => x.HasSoulsow).Returns(false);
        mock.Setup(x => x.HasPerfectioParata).Returns(false);
        mock.Setup(x => x.HasOblatio).Returns(false);
        mock.Setup(x => x.HasIdealHost).Returns(false);
        mock.Setup(x => x.HasEnhancedHarpe).Returns(false);
        mock.Setup(x => x.HasDeathsDesign).Returns(false);
        mock.Setup(x => x.DeathsDesignRemaining).Returns(0f);
        mock.Setup(x => x.Debug).Returns(debug);

        return mock;
    }
}

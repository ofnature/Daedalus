using Moq;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.AsclepiusCore.Modules;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;

namespace Daedalus.Tests.Rotation.AsclepiusCore.Modules;

public class KardiaModuleDirectDispatchTests
{
    private readonly KardiaModule _module = new();

    [Fact]
    public void CollectCandidates_OocKardionAlreadyOnTank_DoesNotExecuteKardia()
    {
        var config = AsclepiusTestContext.CreateDefaultSageConfiguration();
        config.Sage.AutoKardia = true;

        var tank = MockBuilders.CreateMockBattleChara(entityId: 1u, currentHp: 100000, maxHp: 100000);
        tank.Setup(x => x.GameObjectId).Returns(0xDEAD0001ul);

        var partyHelper = new Mock<Daedalus.Rotation.ApolloCore.Helpers.IPartyHelper>();
        partyHelper.Setup(p => p.FindTankInParty(It.IsAny<Dalamud.Game.ClientState.Objects.SubKinds.IPlayerCharacter>()))
            .Returns(tank.Object);

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);

        var context = AsclepiusTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            level: 100,
            inCombat: false,
            canExecuteOgcd: true,
            hasKardiaPlaced: true,
            kardiaTargetId: tank.Object.GameObjectId);

        var scheduler = SchedulerFactory.CreateForTest(actionService);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        actionService.Verify(
            x => x.ExecuteOgcd(It.Is<ActionDefinition>(a => a.ActionId == SGEActions.Kardia.ActionId), It.IsAny<ulong>()),
            Times.Never);
        Assert.Equal("Kardion on tank (pre-pull)", context.Debug.KardiaState);
    }
}

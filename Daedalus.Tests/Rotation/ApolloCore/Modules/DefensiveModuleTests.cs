using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.ApolloCore;
using Daedalus.Rotation.ApolloCore.Context;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Rotation.ApolloCore.Modules;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Debuff;
using Daedalus.Services.Healing;
using Daedalus.Services.Prediction;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;

namespace Daedalus.Tests.Rotation.ApolloCore.Modules;

public class DefensiveModuleTests
{
    private readonly DefensiveModule _module;

    public DefensiveModuleTests()
    {
        _module = new DefensiveModule();
    }

    #region Module Properties

    [Fact]
    public void Priority_Is20()
    {
        Assert.Equal(20, _module.Priority);
    }

    [Fact]
    public void Name_IsDefensive()
    {
        Assert.Equal("Defensive", _module.Name);
    }

    #endregion

    #region Combat State Tests

    [Fact]
    public void TryExecute_NotInCombat_ReturnsFalse()
    {
        var context = CreateTestContext(inCombat: false, canExecuteOgcd: true);

        var result = _module.TryExecute(context, isMoving: false);

        Assert.False(result);
    }

    [Fact]
    public void TryExecute_CannotExecuteOgcd_ReturnsFalse()
    {
        var context = CreateTestContext(inCombat: true, canExecuteOgcd: false);

        var result = _module.TryExecute(context, isMoving: false);

        Assert.False(result);
    }

    #endregion

    #region Divine Benison Tests

    [Fact]
    public void TryExecute_DivineBenisonDisabled_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnableDivineBenison = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.8f, 0.7f, 2));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.DivineBenison.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    [Fact]
    public void TryExecute_DivineBenisonLevelTooLow_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnableDivineBenison = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.8f, 0.7f, 2));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 50,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.DivineBenison.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    #endregion

    #region Aquaveil Tests

    [Fact]
    public void TryExecute_AquaveilDisabled_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Defensive.EnableAquaveil = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.8f, 0.7f, 2));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.Aquaveil.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    [Fact]
    public void TryExecute_AquaveilLevelTooLow_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Defensive.EnableAquaveil = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.8f, 0.7f, 2));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 80,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.Aquaveil.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    #endregion

    #region Temperance Tests

    [Fact]
    public void TryExecute_TemperanceDisabled_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnableTemperance = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.5f, 0.3f, 4)); // Low HP to trigger

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.Temperance.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    [Fact]
    public void TryExecute_TemperanceLevelTooLow_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnableTemperance = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.5f, 0.3f, 4)); // Low HP to trigger

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 70,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.Temperance.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    #endregion

    #region Liturgy of the Bell Tests

    [Fact]
    public void TryExecute_LiturgyDisabled_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Defensive.EnableLiturgyOfTheBell = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(false);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.5f, 0.3f, 3)); // Multiple injured

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteGroundTargetedOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.LiturgyOfTheBell.ActionId),
            It.IsAny<Vector3>()), Times.Never);
    }

    [Fact]
    public void TryExecute_LiturgyNotEnoughInjured_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Defensive.EnableLiturgyOfTheBell = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(a => a.IsActionReady(WHMActions.LiturgyOfTheBell.ActionId))
            .Returns(true);

        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.9f, 0.8f, 1)); // Only 1 injured, need >= 2

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteGroundTargetedOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.LiturgyOfTheBell.ActionId),
            It.IsAny<Vector3>()), Times.Never);
    }

    #endregion

    #region Plenary Indulgence Tests

    [Fact]
    public void TryExecute_PlenaryDisabled_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnablePlenaryIndulgence = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        actionService.Setup(x => x.IsActionReady(It.IsAny<uint>())).Returns(false);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.6f, 0.4f, 3));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.PlenaryIndulgence.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    [Fact]
    public void TryExecute_PlenaryLevelTooLow_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnablePlenaryIndulgence = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.6f, 0.4f, 3));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 60,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.PlenaryIndulgence.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    #endregion

    #region Divine Caress Tests

    [Fact]
    public void TryExecute_DivineCaressDisabled_DoesNotExecute()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = true;
        config.Defensive.EnableDivineCaress = false;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.8f, 0.7f, 2));

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 100,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad => ad.ActionId == WHMActions.DivineCaress.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    #endregion

    #region Healing Master Toggle Tests

    [Fact]
    public void TryExecute_HealingDisabled_DoesNotExecuteDefensives()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableHealing = false;
        config.Defensive.EnableTemperance = true;
        config.Defensive.EnableDivineBenison = true;
        config.Defensive.EnablePlenaryIndulgence = true;

        var actionService = MockBuilders.CreateMockActionService(canExecuteOgcd: true);
        var partyHelper = new Mock<IPartyHelper>();
        partyHelper.Setup(p => p.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((0.5f, 0.3f, 4)); // Low HP to trigger

        var context = CreateTestContext(
            config: config,
            actionService: actionService,
            partyHelper: partyHelper,
            level: 90,
            inCombat: true,
            canExecuteOgcd: true);

        _module.TryExecute(context, isMoving: false);

        actionService.Verify(a => a.ExecuteOgcd(
            It.Is<ActionDefinition>(ad =>
                ad.ActionId == WHMActions.Temperance.ActionId ||
                ad.ActionId == WHMActions.DivineBenison.ActionId ||
                ad.ActionId == WHMActions.PlenaryIndulgence.ActionId ||
                ad.ActionId == WHMActions.DivineCaress.ActionId),
            It.IsAny<ulong>()), Times.Never);
    }

    #endregion

    #region Helper Methods

    private static ApolloContext CreateTestContext(
        Configuration? config = null,
        Mock<IPartyHelper>? partyHelper = null,
        Mock<IActionService>? actionService = null,
        byte level = 90,
        uint currentHp = 50000,
        uint maxHp = 50000,
        uint currentMp = 10000,
        bool inCombat = false,
        bool canExecuteGcd = true,
        bool canExecuteOgcd = false)
    {
        return ApolloTestContext.Create(
            config: config,
            partyHelper: partyHelper,
            actionService: actionService,
            level: level,
            currentHp: currentHp,
            maxHp: maxHp,
            currentMp: currentMp,
            inCombat: inCombat,
            canExecuteGcd: canExecuteGcd,
            canExecuteOgcd: canExecuteOgcd);
    }

    #endregion
}

using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.AstraeaCore.Helpers;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Rotation.AstraeaCore.Helpers;

/// <summary>
/// DPS card targeting reads ClassJob.RowId, a Lumina RowRef that cannot be mocked, so it is not covered
/// here. A Trust NPC is a plain IBattleChara mock; a player is an IPlayerCharacter mock (only players expose MP).
/// </summary>
public sealed class AstraeaCardTargetingTests
{
    private static AstraeaPartyHelper Helper(IEnumerable<IBattleChara> members, Configuration config) =>
        new TestableAstraeaPartyHelper(members, config);

    private static Configuration Config() => AstraeaTestContext.CreateDefaultAstrologianConfiguration();

    private static IPlayerCharacter Caster()
    {
        // Entity 1 is the caster, kept out of the members list.
        var m = MockBuilders.CreateMockPlayerCharacter(level: 100);
        m.Setup(x => x.EntityId).Returns(1u);
        m.Setup(x => x.GameObjectId).Returns(1ul);
        return m.Object;
    }

    [Fact]
    public void HealingCard_LandsOnInjuredTrustNpc()
    {
        var caster = Caster();
        var healthy = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 49000, maxHp: 50000).Object; // 98%
        var injuredNpc = MockBuilders.CreateMockBattleChara(entityId: 3, currentHp: 25000, maxHp: 50000).Object; // 50%
        var helper = Helper(new[] { healthy, injuredNpc }, Config());

        var target = helper.FindHealingCardTarget(caster, 0.80f, ASTActions.TheArrowStatusId);

        Assert.Same(injuredNpc, target);
    }

    [Fact]
    public void HealingCard_LandsOnInjuredPlayer()
    {
        var caster = Caster();
        var healthyNpc = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 49000, maxHp: 50000).Object;
        var injuredPlayerMock = MockBuilders.CreateMockPlayerCharacter(level: 100, currentHp: 20000, maxHp: 50000); // 40%
        injuredPlayerMock.Setup(x => x.EntityId).Returns(4u);
        injuredPlayerMock.Setup(x => x.GameObjectId).Returns(4ul);
        var injuredPlayer = injuredPlayerMock.Object;
        var helper = Helper(new IBattleChara[] { healthyNpc, injuredPlayer }, Config());

        var target = helper.FindHealingCardTarget(caster, 0.80f, ASTActions.TheEwerStatusId);

        Assert.Same(injuredPlayer, target);
    }

    [Fact]
    public void HealingCard_AllHealthy_ReturnsNull()
    {
        var caster = Caster();
        var a = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 50000, maxHp: 50000).Object;
        var b = MockBuilders.CreateMockBattleChara(entityId: 3, currentHp: 49000, maxHp: 50000).Object;
        var helper = Helper(new[] { a, b }, Config());

        Assert.Null(helper.FindHealingCardTarget(caster, 0.80f, ASTActions.TheArrowStatusId));
    }

    [Fact]
    public void BoleCard_NoTank_LandsOnInjuredAlly()
    {
        // No tank resolvable: no ClassJob, no stance, no aggro.
        var caster = Caster();
        var healthy = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 49000, maxHp: 50000).Object;
        var injured = MockBuilders.CreateMockBattleChara(entityId: 3, currentHp: 30000, maxHp: 50000).Object; // 60%
        var helper = Helper(new[] { healthy, injured }, Config());

        var target = helper.FindBoleTarget(caster, 0.80f);

        Assert.Same(injured, target);
    }

    [Fact]
    public void SpireCard_LandsOnLowMpPlayer()
    {
        var caster = Caster();
        var healthy = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 50000, maxHp: 50000).Object;
        var lowMpMock = MockBuilders.CreateMockPlayerCharacter(level: 100, currentMp: 3000, maxMp: 10000); // 30% MP, full HP
        lowMpMock.Setup(x => x.EntityId).Returns(5u);
        lowMpMock.Setup(x => x.GameObjectId).Returns(5ul);
        var lowMpPlayer = lowMpMock.Object;
        var helper = Helper(new IBattleChara[] { healthy, lowMpPlayer }, Config());

        var target = helper.FindSpireTarget(caster, 0.80f);

        Assert.Same(lowMpPlayer, target);
    }

    [Fact]
    public void SpireCard_TrustNpcNoMp_FallsBackToInjuredHp()
    {
        var caster = Caster();
        var healthy = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 49000, maxHp: 50000).Object;
        var injuredNpc = MockBuilders.CreateMockBattleChara(entityId: 3, currentHp: 20000, maxHp: 50000).Object; // 40%
        var helper = Helper(new[] { healthy, injuredNpc }, Config());

        var target = helper.FindSpireTarget(caster, 0.80f);

        Assert.Same(injuredNpc, target);
    }

    [Fact]
    public void ResolveCardTarget_RoutesSupportCardsToInjuredAlly()
    {
        var caster = Caster();
        var config = Config();
        var healthy = MockBuilders.CreateMockBattleChara(entityId: 2, currentHp: 49000, maxHp: 50000).Object;
        var injuredNpc = MockBuilders.CreateMockBattleChara(entityId: 3, currentHp: 25000, maxHp: 50000).Object;
        var helper = Helper(new[] { healthy, injuredNpc }, config);

        Assert.Same(injuredNpc, helper.ResolveCardTarget(caster, ASTActions.TheArrow, config.Astrologian));
        Assert.Same(injuredNpc, helper.ResolveCardTarget(caster, ASTActions.TheEwer, config.Astrologian));
        Assert.Same(injuredNpc, helper.ResolveCardTarget(caster, ASTActions.TheBole, config.Astrologian));
        Assert.Same(injuredNpc, helper.ResolveCardTarget(caster, ASTActions.TheSpire, config.Astrologian));
    }
}

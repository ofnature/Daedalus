using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Text.SeStringHandling;
using Moq;
using Daedalus.Tests.Mocks;

namespace Daedalus.Tests.Rotation.ApolloCore.Helpers;

public class PartyHelperTests
{
    #region Tank Job ID Documentation Tests

    [Fact]
    public void TankJobIds_Documentation()
    {
        var tankJobIds = new (uint Id, string Name)[]
        {
            (19, "Paladin"),
            (21, "Warrior"),
            (32, "Dark Knight"),
            (37, "Gunbreaker"),
            (1, "Gladiator"),  // Base class
            (3, "Marauder")    // Base class
        };

        Assert.Equal(6, tankJobIds.Length);

        var ids = tankJobIds.Select(x => x.Id).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
    }

    [Fact]
    public void NonTankJobIds_Documentation()
    {
        var nonTankJobIds = new (uint Id, string Name)[]
        {
            (24, "White Mage"),
            (28, "Scholar"),
            (33, "Astrologian"),
            (40, "Sage"),

            (20, "Monk"),
            (22, "Dragoon"),
            (30, "Ninja"),
            (34, "Samurai"),
            (39, "Reaper"),
            (41, "Viper"),

            (23, "Bard"),
            (31, "Machinist"),
            (38, "Dancer"),

            (25, "Black Mage"),
            (27, "Summoner"),
            (35, "Red Mage"),
            (42, "Pictomancer"),
        };

        var tankIds = new uint[] { 19, 21, 32, 37, 1, 3 };
        foreach (var (id, name) in nonTankJobIds)
        {
            Assert.DoesNotContain(id, tankIds);
        }
    }

    #endregion

    #region CountPartyMembersNeedingAoEHeal Tests

    private static Mock<IBattleChara> CreateMemberAtFullHp(uint entityId)
    {
        var mock = MockBuilders.CreateMockBattleChara(
            entityId: entityId,
            currentHp: 100000,
            maxHp: 100000,
            isDead: false,
            position: Vector3.Zero);
        mock.Setup(x => x.Name).Returns(new SeString());
        return mock;
    }

    private static Mock<IBattleChara> CreateMemberAtHpPercent(uint entityId, float hpPercent, bool isDead = false)
    {
        uint maxHp = 100000;
        uint currentHp = (uint)(maxHp * hpPercent);
        var mock = MockBuilders.CreateMockBattleChara(
            entityId: entityId,
            currentHp: currentHp,
            maxHp: maxHp,
            isDead: isDead,
            position: Vector3.Zero);
        mock.Setup(x => x.Name).Returns(new SeString());
        return mock;
    }

    private static Mock<IBattleChara> CreateMemberFarAway(uint entityId, float hpPercent)
    {
        uint maxHp = 100000;
        uint currentHp = (uint)(maxHp * hpPercent);
        // 100 y away, outside Medica's 20 y radius
        var mock = MockBuilders.CreateMockBattleChara(
            entityId: entityId,
            currentHp: currentHp,
            maxHp: maxHp,
            isDead: false,
            position: new Vector3(0f, 0f, 100f));
        mock.Setup(x => x.Name).Returns(new SeString());
        return mock;
    }

    private static Mock<IPlayerCharacter> CreatePlayer()
    {
        return MockBuilders.CreateMockPlayerCharacter(
            level: 100,
            currentHp: 50000,
            maxHp: 50000,
            position: Vector3.Zero);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_AllAtFullHp_ReturnsZero()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        var members = new List<IBattleChara>
        {
            CreateMemberAtFullHp(1u).Object,
            CreateMemberAtFullHp(2u).Object,
            CreateMemberAtFullHp(3u).Object,
            CreateMemberAtFullHp(4u).Object,
        };

        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, anyHaveRegen, allTargets, averageMissingHp) =
            helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(0, count);
        Assert.False(anyHaveRegen);
        Assert.Equal(0, averageMissingHp);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_SomeInjuredInFourMan_ReturnsCorrectCount()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        var members = new List<IBattleChara>
        {
            CreateMemberAtHpPercent(1u, 1.00f).Object,
            CreateMemberAtHpPercent(2u, 0.90f).Object,
            CreateMemberAtHpPercent(3u, 0.80f).Object,  // counted
            CreateMemberAtHpPercent(4u, 0.70f).Object,  // counted
        };

        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, _, _, _) = helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(2, count);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_EightManRaid_ThreeMembersBelow85Pct_ReturnsThree()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        var members = new List<IBattleChara>
        {
            CreateMemberAtHpPercent(1u, 1.00f).Object,
            CreateMemberAtHpPercent(2u, 0.95f).Object,
            CreateMemberAtHpPercent(3u, 0.90f).Object,
            CreateMemberAtHpPercent(4u, 0.88f).Object,
            CreateMemberAtHpPercent(5u, 0.80f).Object,  // counted
            CreateMemberAtHpPercent(6u, 0.75f).Object,  // counted
            CreateMemberAtHpPercent(7u, 0.72f).Object,  // counted
            CreateMemberAtHpPercent(8u, 1.00f).Object,
        };

        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, _, _, _) = helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(3, count);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_DeadMembersExcluded()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        var members = new List<IBattleChara>
        {
            CreateMemberAtHpPercent(1u, 1.00f).Object,
            CreateMemberAtHpPercent(2u, 0.70f).Object,           // counted
            CreateMemberAtHpPercent(3u, 0.70f, isDead: true).Object,
            CreateMemberAtHpPercent(4u, 0.90f).Object,
        };

        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, _, _, _) = helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(1, count);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_MembersOutOfRange_NotCounted()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        var members = new List<IBattleChara>
        {
            CreateMemberAtHpPercent(1u, 0.70f).Object,    // counted
            CreateMemberFarAway(2u, 0.70f).Object,
        };

        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, _, _, _) = helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(1, count);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_ExactlyAtThreshold_NotCounted()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        var members = new List<IBattleChara>
        {
            CreateMemberAtHpPercent(1u, 0.85f).Object,
        };

        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, _, _, _) = helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(0, count);
    }

    [Fact]
    public void CountPartyMembersNeedingAoEHeal_JustBelowThreshold_IsCounted()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        config.Healing.AoEHealHpThreshold = 0.85f;

        // Integer HP avoids float rounding: 84999/100000 = 0.84999
        var mock = MockBuilders.CreateMockBattleChara(
            entityId: 1u,
            currentHp: 84999,
            maxHp: 100000,
            isDead: false,
            position: Vector3.Zero);
        mock.Setup(x => x.Name).Returns(new SeString());

        var members = new List<IBattleChara> { mock.Object };
        var helper = new TestableApolloPartyHelper(members, config);
        var player = CreatePlayer().Object;

        var (count, _, _, _) = helper.CountPartyMembersNeedingAoEHeal(player, healAmount: 0);

        Assert.Equal(1, count);
    }

    #endregion
}

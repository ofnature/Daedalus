using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

public sealed class EnemyEngagementPolicyTests
{
    private const ulong Me = 7UL;
    private const ulong PartyMate = 100UL;
    private const ulong AllianceMate = 200UL;
    private const ulong Stranger = 300UL;
    private const ulong TrustAlly = 400UL;
    private const ulong PartyPet = 500UL;
    private const ulong StrangerPet = 600UL;
    private const uint PartyMateEntity = 1100;
    private const uint StrangerEntity = 1300;

    private readonly Dictionary<ulong, IGameObject> _byId = new();
    private readonly Dictionary<uint, IGameObject> _byEntity = new();

    public EnemyEngagementPolicyTests()
    {
        Add(Player(PartyMate, PartyMateEntity, StatusFlags.PartyMember));
        Add(Player(AllianceMate, 1200, StatusFlags.AllianceMember));
        Add(Player(Stranger, StrangerEntity, StatusFlags.None));
        Add(TrustNpc(TrustAlly));
        Add(Pet(PartyPet, ownerEntity: PartyMateEntity));
        Add(Pet(StrangerPet, ownerEntity: StrangerEntity));
    }

    // The local player is left out of the table on purpose: our own id must resolve without a lookup.
    private Func<ulong, bool> OurSide(bool includeAlliance = false)
        => EnemyEngagementPolicy.OurSideResolver(
            Me, includeAlliance, id => _byId.GetValueOrDefault(id), e => _byEntity.GetValueOrDefault(e));

    [Fact]
    public void AStrangersFight_IsNotOurFight()
    {
        var enemy = Enemy(target: Stranger, wounded: true);
        Assert.False(Include(enemy));
        Assert.False(EnemyEngagementPolicy.IsEnemyInTheFight(enemy.Object, OurSide()));
    }

    [Fact]
    public void WoundedButFightingNobody_IsNotOurFight()
        => Assert.False(Include(Enemy(target: 0, wounded: true)));

    [Fact]
    public void AStrangersPet_DoesNotMakeItOurs()
        => Assert.False(Include(Enemy(target: StrangerPet)));

    [Theory]
    [InlineData(Me)]
    [InlineData(PartyMate)]
    [InlineData(TrustAlly)]      // Trust content: allies are NPCs and the party list is empty
    [InlineData(PartyPet)]       // a carbuncle, fairy or chocobo is fighting for its owner
    public void AMobFightingOurSide_IsOurs(ulong target)
    {
        var enemy = Enemy(target: target);
        Assert.True(Include(enemy));
        Assert.True(EnemyEngagementPolicy.IsEnemyInTheFight(enemy.Object, OurSide()));
    }

    [Fact]
    public void ItsOwnCombatFlag_AlwaysCounts()
        => Assert.True(Include(Enemy(target: 0, inCombat: true), playerInCombat: false));

    [Fact]
    public void TheHardTargetIsAlwaysHonoured()
        => Assert.True(Include(Enemy(target: 0, id: 42), currentTargetId: 42, playerInCombat: false));

    [Fact]
    public void AMobFightingTheAlliance_CountsOnlyWhenTheSettingIsOn()
    {
        var enemy = Enemy(target: AllianceMate);
        Assert.False(Include(enemy, includeAlliance: false));
        Assert.True(Include(enemy, includeAlliance: true));
    }

    [Fact]
    public void TheSettingNeverAdmitsAStrangersFight()
        => Assert.False(Include(Enemy(target: Stranger, wounded: true), includeAlliance: true));

    [Fact]
    public void TheSettingIsReadFromConfigAndDefaultsOff()
    {
        var config = MockBuilders.CreateDefaultConfiguration();
        Assert.False(EnemyEngagementPolicy.IncludesAlliance(config));

        config.Targeting.IncludeHostilesWithoutPersonalCombatFlag = true;
        Assert.True(EnemyEngagementPolicy.IncludesAlliance(config));
    }

    [Fact]
    public void NothingIsAdmittedOnSideAloneWhileWeAreNotFighting()
        => Assert.False(Include(Enemy(target: AllianceMate), playerInCombat: false, includeAlliance: true));

    [Theory]
    [InlineData(Me, false, true)]
    [InlineData(PartyMate, false, true)]
    [InlineData(AllianceMate, false, false)]
    [InlineData(AllianceMate, true, true)]
    [InlineData(Stranger, true, false)]
    [InlineData(TrustAlly, false, true)]
    [InlineData(PartyPet, false, true)]
    [InlineData(StrangerPet, true, false)]
    [InlineData(999UL, true, false)]         // not in the object table at all
    public void OurSideIs(ulong id, bool includeAlliance, bool expected)
        => Assert.Equal(expected, OurSide(includeAlliance)(id));

    // Both encodings of "no target" (0 and 0xE0000000) must never match.
    [Theory]
    [InlineData(0UL)]
    [InlineData(0xE0000000UL)]
    public void NoTarget_IsNeverFightingOurSide(ulong target)
        => Assert.False(EnemyEngagementPolicy.IsFightingOurSide(Enemy(target: target).Object, _ => true));

    [Fact]
    public void AFightingTankStillPutsUsInCombat()
    {
        var player = new Mock<IPlayerCharacter>();
        player.Setup(x => x.EntityId).Returns(100u);
        player.Setup(x => x.StatusFlags).Returns(StatusFlags.None);

        var tank = new Mock<IBattleChara>();
        tank.Setup(x => x.EntityId).Returns(200u);
        tank.Setup(x => x.IsDead).Returns(false);
        tank.Setup(x => x.StatusFlags).Returns(StatusFlags.InCombat);

        var member = new Mock<IPartyMember>();
        member.Setup(x => x.EntityId).Returns(200u);
        var partyList = new Mock<IPartyList>();
        partyList.Setup(x => x.Length).Returns(2);
        partyList.Setup(x => x.GetEnumerator()).Returns(() => new List<IPartyMember> { member.Object }.GetEnumerator());
        var objectTable = new Mock<IObjectTable>();
        objectTable.Setup(x => x.SearchByEntityId(200u)).Returns(tank.Object);

        var config = MockBuilders.CreateDefaultConfiguration();
        config.EnableOnPartyInCombat = true;

        Assert.True(EnemyEngagementPolicy.IsPlayerEffectivelyInCombat(
            player.Object, config, partyList.Object, objectTable.Object));
    }

    private bool OnAStranger(ulong target)
        => EnemyEngagementPolicy.IsFightingStranger(
            Enemy(target: target, inCombat: true).Object, OurSide(), id => _byId.GetValueOrDefault(id));

    // The mob has a combat flag like ours do; only its target tells them apart.
    [Fact]
    public void AMobOnAStrangerPlayer_IsAStrangersMob()
        => Assert.True(OnAStranger(Stranger));

    [Theory]
    [InlineData(PartyMate)]
    [InlineData(PartyPet)]
    [InlineData(TrustAlly)]
    [InlineData(Me)]
    public void AMobOnOurSide_IsNotAStrangersMob(ulong target)
        => Assert.False(OnAStranger(target));

    [Theory]
    [InlineData(0UL)]
    [InlineData(0xE0000000UL)]
    public void AMobWithNoTarget_IsNotAStrangersMob(ulong target)
        => Assert.False(OnAStranger(target));

    // Only players count as strangers; an unresolved id is not assumed to be one.
    [Theory]
    [InlineData(StrangerPet)]
    [InlineData(999UL)]
    public void AMobOnSomethingThatIsNotAPlayer_IsNotAStrangersMob(ulong target)
        => Assert.False(OnAStranger(target));

    [Fact]
    public void AMobOnAnAllianceMember_IsAStrangersMobOnlyWithoutTheAllianceSetting()
    {
        var enemy = Enemy(target: AllianceMate, inCombat: true).Object;
        Assert.True(EnemyEngagementPolicy.IsFightingStranger(
            enemy, OurSide(includeAlliance: false), id => _byId.GetValueOrDefault(id)));
        Assert.False(EnemyEngagementPolicy.IsFightingStranger(
            enemy, OurSide(includeAlliance: true), id => _byId.GetValueOrDefault(id)));
    }

    private const ulong CoTank = 700UL;

    private bool Loose(ulong target)
        => EnemyEngagementPolicy.IsLooseOnAlly(Enemy(target: target).Object, Me, OurSide(), id => id == CoTank);

    [Fact]
    public void AMobOnAPartyMember_IsLoose()
        => Assert.True(Loose(PartyMate));

    [Fact]
    public void AMobOnAPartyMembersPet_IsLoose()
        => Assert.True(Loose(PartyPet));

    [Fact]
    public void AMobOnUs_IsNotLoose()
        => Assert.False(Loose(Me));

    [Fact]
    public void AMobOnACoTank_IsNotLoose()
    {
        Add(Player(CoTank, 1700, StatusFlags.PartyMember));
        Assert.False(Loose(CoTank));
    }

    [Fact]
    public void AMobOnAStranger_IsNotLoose()
        => Assert.False(Loose(Stranger));

    [Theory]
    [InlineData(0UL)]
    [InlineData(0xE0000000UL)]
    public void AMobWithNoTarget_IsNotLoose(ulong target)
        => Assert.False(Loose(target));

    private bool Include(Mock<IBattleNpc> enemy, ulong currentTargetId = 0, bool playerInCombat = true,
        bool includeAlliance = false)
        => EnemyEngagementPolicy.ShouldIncludeEnemyForTargeting(
            enemy.Object, currentTargetId, playerInCombat, OurSide(includeAlliance));

    private void Add(IGameObject obj)
    {
        _byId[obj.GameObjectId] = obj;
        _byEntity[obj.EntityId] = obj;
    }

    private static Mock<IBattleNpc> Enemy(ulong target, bool inCombat = false, bool wounded = false, ulong id = 900)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(id);
        mock.Setup(x => x.TargetObjectId).Returns(target);
        mock.Setup(x => x.CurrentHp).Returns(wounded ? 400u : 1000u);
        mock.Setup(x => x.MaxHp).Returns(1000u);
        mock.Setup(x => x.StatusFlags).Returns(inCombat ? StatusFlags.InCombat | StatusFlags.Hostile : StatusFlags.Hostile);
        return mock;
    }

    private static IGameObject Player(ulong id, uint entity, StatusFlags flags)
    {
        var mock = new Mock<IPlayerCharacter>();
        mock.Setup(x => x.GameObjectId).Returns(id);
        mock.Setup(x => x.EntityId).Returns(entity);
        mock.Setup(x => x.ObjectKind).Returns(ObjectKind.Pc);
        mock.Setup(x => x.StatusFlags).Returns(flags);
        return mock.Object;
    }

    private static IGameObject TrustNpc(ulong id)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(id);
        mock.Setup(x => x.EntityId).Returns(1400u);
        mock.Setup(x => x.ObjectKind).Returns(ObjectKind.BattleNpc);
        mock.Setup(x => x.SubKind).Returns((byte)9);   // NpcPartyMember
        mock.Setup(x => x.CurrentHp).Returns(1000u);
        mock.Setup(x => x.MaxHp).Returns(1000u);
        return mock.Object;
    }

    private static IGameObject Pet(ulong id, uint ownerEntity)
    {
        var mock = new Mock<IBattleNpc>();
        mock.Setup(x => x.GameObjectId).Returns(id);
        mock.Setup(x => x.EntityId).Returns((uint)(id + 10000));
        mock.Setup(x => x.ObjectKind).Returns(ObjectKind.BattleNpc);
        mock.Setup(x => x.SubKind).Returns((byte)2);   // Pet
        mock.Setup(x => x.OwnerId).Returns(ownerEntity);
        mock.Setup(x => x.CurrentHp).Returns(1000u);
        mock.Setup(x => x.MaxHp).Returns(1000u);
        return mock.Object;
    }
}

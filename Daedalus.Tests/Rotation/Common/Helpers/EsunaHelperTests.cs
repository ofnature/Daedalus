using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Debuff;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Rotation.Common.Helpers;

/// <summary>
/// Mocks default to Vector3.Zero, which is within Esuna's 30y range.
/// </summary>
public class EsunaHelperTests
{
    private static readonly float EsunaRange = RoleActions.Esuna.Range; // 30f

    [Fact]
    public void Empty_Party_Returns_Null()
    {
        var player = MockBuilders.CreateMockPlayerCharacter().Object;
        var debuffService = MockBuilders.CreateMockDebuffDetectionService().Object;

        var (target, statusId, priority) = EsunaHelper.FindBestTarget(
            player, new List<IBattleChara>(), debuffService);

        Assert.Null(target);
        Assert.Equal(0u, statusId);
        Assert.Equal(DebuffPriority.None, priority);
    }

    [Fact]
    public void Dead_Member_Skipped()
    {
        var player = MockBuilders.CreateMockPlayerCharacter().Object;
        var member = MockBuilders.CreateMockBattleChara(isDead: true).Object;
        var debuffService = MockBuilders.CreateMockDebuffDetectionService().Object;

        var (target, statusId, priority) = EsunaHelper.FindBestTarget(
            player, new[] { member }, debuffService);

        Assert.Null(target);
        Assert.Equal(0u, statusId);
        Assert.Equal(DebuffPriority.None, priority);
    }

    [Fact]
    public void Returns_Member_With_Cleansable_Debuff()
    {
        var player = MockBuilders.CreateMockPlayerCharacter().Object;
        var member = MockBuilders.CreateMockBattleChara(isDead: false).Object;

        const uint debuffStatusId = 910u; // Doom (Lethal tier)
        var debuffService = MockBuilders.CreateMockDebuffDetectionService(
            target => (debuffStatusId, DebuffPriority.Lethal, 5f)).Object;

        var (target, statusId, priority) = EsunaHelper.FindBestTarget(
            player, new[] { member }, debuffService);

        Assert.Same(member, target);
        Assert.Equal(debuffStatusId, statusId);
        Assert.Equal(DebuffPriority.Lethal, priority);
    }

    [Fact]
    public void Highest_Priority_Wins_Over_Lower()
    {
        var player = MockBuilders.CreateMockPlayerCharacter().Object;

        var memberA = MockBuilders.CreateMockBattleChara(entityId: 2u, isDead: false).Object;
        var memberB = MockBuilders.CreateMockBattleChara(entityId: 3u, isDead: false).Object;

        const uint lethalId = 910u;
        const uint lowId = 13u; // Bind (Low tier)

        var debuffServiceMock = MockBuilders.CreateMockDebuffDetectionService();
        debuffServiceMock
            .Setup(d => d.FindHighestPriorityDebuff(memberA))
            .Returns((lethalId, DebuffPriority.Lethal, 5f));
        debuffServiceMock
            .Setup(d => d.FindHighestPriorityDebuff(memberB))
            .Returns((lowId, DebuffPriority.Low, 8f));

        var (target, statusId, priority) = EsunaHelper.FindBestTarget(
            player, new[] { memberA, memberB }, debuffServiceMock.Object);

        Assert.Same(memberA, target);
        Assert.Equal(lethalId, statusId);
        Assert.Equal(DebuffPriority.Lethal, priority);
    }

    [Fact]
    public void Out_Of_Range_Member_Skipped()
    {
        var player = MockBuilders.CreateMockPlayerCharacter(position: Vector3.Zero).Object;
        var member = MockBuilders.CreateMockBattleChara(
            isDead: false,
            position: new Vector3(EsunaRange + 1f, 0f, 0f)).Object;

        const uint debuffStatusId = 17u; // Paralysis (Medium tier)
        var debuffService = MockBuilders.CreateMockDebuffDetectionService(
            _ => (debuffStatusId, DebuffPriority.Medium, 4f)).Object;

        var (target, statusId, priority) = EsunaHelper.FindBestTarget(
            player, new[] { member }, debuffService);

        Assert.Null(target);
        Assert.Equal(0u, statusId);
        Assert.Equal(DebuffPriority.None, priority);
    }
}

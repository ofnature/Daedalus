using Moq;
using Daedalus.Data;
using Daedalus.Services.Action;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Rotation.ThemisCore;

/// <summary>Proc actions have no recast, so readiness comes from button replacement, not IsActionReady.</summary>
public class ThemisProcGateTests
{
    private static Mock<IActionService> WithAdjust(uint baseId, uint adjustedId)
    {
        var mock = MockBuilders.CreateMockActionService();
        mock.Setup(x => x.GetAdjustedActionId(baseId)).Returns(adjustedId);
        return mock;
    }

    [Fact]
    public void HasBladeOfHonor_True_WhenImperatorReplacedByBladeOfHonor()
    {
        var svc = WithAdjust(PLDActions.Imperator.ActionId, PLDActions.BladeOfHonor.ActionId);
        var ctx = ThemisTestContext.Create(actionService: svc, level: 100);
        Assert.True(ctx.HasBladeOfHonor);
    }

    [Fact]
    public void HasBladeOfHonor_False_WhenProcInactive()
    {
        // Default identity mapping: Imperator stays Imperator => no proc.
        var ctx = ThemisTestContext.Create(level: 100);
        Assert.False(ctx.HasBladeOfHonor);
    }

    [Theory]
    [InlineData(25748u, 2)] // Confiteor -> Blade of Faith
    [InlineData(25749u, 3)] // Confiteor -> Blade of Truth
    [InlineData(25750u, 4)] // Confiteor -> Blade of Valor
    public void ConfiteorStep_FollowsButtonReplacement(uint adjustedConfiteorId, int expectedStep)
    {
        var svc = WithAdjust(PLDActions.Confiteor.ActionId, adjustedConfiteorId);
        var ctx = ThemisTestContext.Create(actionService: svc, level: 100);
        Assert.Equal(expectedStep, ctx.ConfiteorStep);
    }

    [Fact]
    public void ConfiteorStep_Zero_WhenNotInChain()
    {
        // Identity mapping + no Requiescat buff => not in chain.
        var ctx = ThemisTestContext.Create(level: 100);
        Assert.Equal(0, ctx.ConfiteorStep);
    }
}

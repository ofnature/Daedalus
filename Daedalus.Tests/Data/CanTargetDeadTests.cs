using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Data;

/// <summary>The scheduler's dead-target gate must let raises through.</summary>
public sealed class CanTargetDeadTests
{
    [Fact]
    public void EveryHealerRaise_MayTargetTheDead()
    {
        Assert.True(RoleActions.Raise.CanTargetDead);
        Assert.True(RoleActions.Egeiro.CanTargetDead);
        Assert.True(RoleActions.Ascend.CanTargetDead);
        Assert.True(RoleActions.Resurrection.CanTargetDead);
        Assert.True(RDMActions.Verraise.CanTargetDead);
    }

    [Fact]
    public void OrdinaryActions_KeepTheDeadTargetGate()
    {
        Assert.False(RoleActions.Esuna.CanTargetDead);
        Assert.False(RoleActions.Swiftcast.CanTargetDead);
    }
}

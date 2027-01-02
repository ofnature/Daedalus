using Daedalus.Data;
using Daedalus.Rotation.NyxCore.Abilities;
using Xunit;

namespace Daedalus.Tests.Rotation.NyxCore.Modules;

// The Delirium combo and Impalement replace Bloodspiller / Quietus on the button, so they need
// ReplacementBaseId and AdjustedActionProbe or the chain stalls after step 1.
public sealed class NyxDeliriumComboTests
{
    public static System.Collections.Generic.IEnumerable<object[]> StSteps()
    {
        yield return new object[] { NyxAbilities.ScarletDelirium };
        yield return new object[] { NyxAbilities.Comeuppance };
        yield return new object[] { NyxAbilities.Torcleaver };
    }

    [Theory]
    [MemberData(nameof(StSteps))]
    public void StComboSteps_RouteThroughBloodspillerSlot(Daedalus.Rotation.Common.Scheduling.AbilityBehavior step)
    {
        Assert.Equal(DRKActions.Bloodspiller.ActionId, step.ReplacementBaseId);
        Assert.Equal(DRKActions.Bloodspiller.ActionId, step.AdjustedActionProbe);
    }

    [Fact]
    public void Impalement_RoutesThroughQuietusSlot()
    {
        Assert.Equal(DRKActions.Quietus.ActionId, NyxAbilities.Impalement.ReplacementBaseId);
        Assert.Equal(DRKActions.Quietus.ActionId, NyxAbilities.Impalement.AdjustedActionProbe);
    }
}

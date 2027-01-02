using Moq;
using Daedalus.Data;
using Daedalus.Rotation.NikeCore.Abilities;
using Daedalus.Services.Action;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Rotation.NikeCore;

public class NikeProcGateTests
{
    private static Mock<IActionService> WithAdjust(uint baseId, uint adjustedId)
    {
        var mock = MockBuilders.CreateMockActionService();
        mock.Setup(x => x.GetAdjustedActionId(baseId)).Returns(adjustedId);
        return mock;
    }

    [Fact]
    public void KaeshiNamikiriReady_True_WhenOgiNamikiriReplacedByKaeshiNamikiri()
    {
        var svc = WithAdjust(SAMActions.OgiNamikiri.ActionId, SAMActions.KaeshiNamikiri.ActionId);
        Assert.True(SAMActions.IsKaeshiNamikiriReady(svc.Object));
    }

    [Fact]
    public void TsubameGaeshiActionReady_True_WhenSlotReplacedByKaeshiSetsugekka()
    {
        var svc = WithAdjust(SAMActions.TsubameGaeshi.ActionId, SAMActions.KaeshiSetsugekka.ActionId);
        Assert.True(SAMActions.IsTsubameGaeshiActionReady(svc.Object));
        Assert.True(SAMActions.IsKaeshiSetsugekkaReady(svc.Object));
    }

    [Fact]
    public void GetTsubameKaeshiAction_ReturnsKaeshiGoken_WhenSlotIsGoken()
    {
        var svc = WithAdjust(SAMActions.TsubameGaeshi.ActionId, SAMActions.KaeshiGoken.ActionId);
        var action = SAMActions.GetTsubameKaeshiAction(svc.Object);
        Assert.NotNull(action);
        Assert.Equal(SAMActions.KaeshiGoken.ActionId, action!.ActionId);
    }

    [Fact]
    public void IaijutsuSlotProbes_MatchExpectedReplacements()
    {
        var svc = MockBuilders.CreateMockActionService();
        svc.Setup(x => x.GetAdjustedActionId(SAMActions.Iaijutsu.ActionId))
            .Returns(SAMActions.MidareSetsugekka.ActionId);
        Assert.True(SAMActions.IsMidareSetsugekkaReady(svc.Object));
        Assert.False(SAMActions.IsHiganbanaReady(svc.Object));
    }

    [Fact]
    public void SlotProbes_False_WhenProcInactive()
    {
        var svc = WithAdjust(SAMActions.OgiNamikiri.ActionId, SAMActions.OgiNamikiri.ActionId);
        Assert.False(SAMActions.IsKaeshiNamikiriReady(svc.Object));
        Assert.False(SAMActions.IsTsubameGaeshiActionReady(svc.Object));
    }

    // The module already gates Kaeshi follow-ups; a scheduler ProcBuff gate as well races the
    // 1-2 frame stale status window and drops the Kaeshi.
    [Fact]
    public void KaeshiFollowups_DoNotCarryRedundantProcBuffGate()
    {
        Assert.Null(NikeAbilities.KaeshiNamikiri.ProcBuff);
        Assert.Null(NikeAbilities.KaeshiSetsugekka.ProcBuff);
        Assert.Null(NikeAbilities.KaeshiGoken.ProcBuff);
        Assert.Null(NikeAbilities.KaeshiHiganbana.ProcBuff);
        Assert.Null(NikeAbilities.TendoKaeshiSetsugekka.ProcBuff);
        Assert.Null(NikeAbilities.TendoKaeshiGoken.ProcBuff);
    }
}

using Daedalus.Data;
using Daedalus.Rotation;
using Daedalus.Services.Positional;
using Xunit;

namespace Daedalus.Tests.Rotation.EchidnaCore;

/// <summary>
/// Live positionals: Flanksting/Flanksbane flank, Hindsting/Hindsbane rear, Hunter's Coil flank, Swiftskin's
/// Coil rear. The twinblade chain outranks the finisher step, as in TryPushTwinbladeCombo.
/// </summary>
public class EchidnaNextPositionalTests
{
    [Theory]
    [InlineData(VPRActions.DreadCombo.DreadwindyReady)]
    [InlineData(VPRActions.DreadCombo.HunterCoilReady)]
    public void CoilChain_AnticipatesFlank_ForHuntersCoil(VPRActions.DreadCombo state)
    {
        Assert.Equal(PositionalType.Flank,
            Echidna.ComputeNextPositional(state, lastComboAction: 0, hasRearVenom: false, hasFlankVenom: false));
    }

    [Fact]
    public void CoilChain_AnticipatesRear_ForSwiftskinsCoil()
    {
        Assert.Equal(PositionalType.Rear,
            Echidna.ComputeNextPositional(VPRActions.DreadCombo.SwiftskinCoilReady, 0, false, false));
    }

    [Fact]
    public void CoilChain_OutranksVenomStep()
    {
        // Mid-coil with a rear venom banked: the coil's flank wins.
        Assert.Equal(PositionalType.Flank,
            Echidna.ComputeNextPositional(VPRActions.DreadCombo.HunterCoilReady, 34608, hasRearVenom: true, hasFlankVenom: false));
    }

    [Fact]
    public void FinisherStep_VenomDecidesArc()
    {
        // After Hunter's/Swiftskin's Sting (34608/34609) the banked venom picks the finisher arc.
        Assert.Equal(PositionalType.Rear,
            Echidna.ComputeNextPositional(VPRActions.DreadCombo.None, 34608, hasRearVenom: true, hasFlankVenom: false));
        Assert.Equal(PositionalType.Flank,
            Echidna.ComputeNextPositional(VPRActions.DreadCombo.None, 34609, hasRearVenom: false, hasFlankVenom: true));
    }

    [Fact]
    public void FinisherStep_NoVenom_DefaultsFlank()
    {
        Assert.Equal(PositionalType.Flank,
            Echidna.ComputeNextPositional(VPRActions.DreadCombo.None, 34608, false, false));
    }

    [Fact]
    public void OtherComboSteps_NoAnticipation()
    {
        Assert.Null(Echidna.ComputeNextPositional(VPRActions.DreadCombo.None, 0, false, false));
        Assert.Null(Echidna.ComputeNextPositional(VPRActions.DreadCombo.None, 34606, true, true)); // Steel Fangs
    }
}

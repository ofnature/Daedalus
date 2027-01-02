using Daedalus.Rotation.Phantom;
using Daedalus.Services.Occult;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// The three Necromancer nukes share one 40s recast: whichever dispatches first is the only one that fires.
public sealed class NecromancerNukeOrderTests
{
    private const uint DeepFreeze = PhantomBandRules.DeepFreezeId;
    private const uint HellWind = PhantomBandRules.HellWindId;
    private const uint ChaosDrive = PhantomBandRules.ChaosDriveId;

    [Fact]
    public void WindWeak_LeadsWithHellWind()
        => Assert.Equal(HellWind, PhantomBandRules.NecromancerNukeOrder(OccultElement.Wind)[0]);

    [Fact]
    public void IceWeak_LeadsWithDeepFreeze()
        => Assert.Equal(DeepFreeze, PhantomBandRules.NecromancerNukeOrder(OccultElement.Ice)[0]);

    [Fact]
    public void LightningWeak_LeadsWithChaosDrive()
        => Assert.Equal(ChaosDrive, PhantomBandRules.NecromancerNukeOrder(OccultElement.Lightning)[0]);

    // Fire has no nuke in this kit.
    [Fact]
    public void FireWeak_FallsBackToTheEarliestUnlock()
        => Assert.Equal(DeepFreeze, PhantomBandRules.NecromancerNukeOrder(OccultElement.Fire)[0]);

    // Deep Freeze unlocks first (Lv2; Hell Wind is Lv3).
    [Fact]
    public void UnknownWeakness_LeadsWithTheEarliestUnlock()
        => Assert.Equal(DeepFreeze, PhantomBandRules.NecromancerNukeOrder(null)[0]);

    // Elements are a bitmask and the shipped table has combined values. Every weakness gives the same
    // bonus, so among matches the earliest unlock wins.
    [Fact]
    public void WeakToIceAndWind_LeadsWithTheOneUnlockedFirst()
        => Assert.Equal(DeepFreeze, PhantomBandRules.NecromancerNukeOrder(OccultElement.Ice | OccultElement.Wind)[0]);

    [Fact]
    public void WeakToWindAndLightning_LeadsWithHellWind()
        => Assert.Equal(HellWind, PhantomBandRules.NecromancerNukeOrder(OccultElement.Wind | OccultElement.Lightning)[0]);

    // All three are always pushed, so a refusal on the leader never means zero damage.
    [Theory]
    [InlineData(null)]
    [InlineData(OccultElement.Wind)]
    [InlineData(OccultElement.Ice)]
    [InlineData(OccultElement.Lightning)]
    public void AllThreeAreAlwaysOffered(OccultElement? weakness)
    {
        var order = PhantomBandRules.NecromancerNukeOrder(weakness);
        Assert.Equal(3, order.Length);
        Assert.Contains(DeepFreeze, order);
        Assert.Contains(HellWind, order);
        Assert.Contains(ChaosDrive, order);
    }
}

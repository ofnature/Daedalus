using System.Linq;
using Daedalus.Data;
using Daedalus.Rotation.Phantom;
using Xunit;

namespace Daedalus.Tests.Data;

/// <summary>
/// Phantom Blue Mage learns its actions from enemies: catalog levels are the trait tiers that make each
/// learnable, and the duty-bar slot gate shows which are known.
/// </summary>
public sealed class PhantomBlueMageTests
{
    private static PhantomActionDef Action(uint id)
        => PhantomActions.All.Single(a => a.ActionId == id);

    [Theory]
    [InlineData(49085u, "Occult Aero")]
    [InlineData(49086u, "Occult Missile")]
    [InlineData(49087u, "Occult Aqua Breath")]
    [InlineData(49088u, "Occult Mighty Guard")]
    [InlineData(49089u, "Occult Aero II")]
    [InlineData(49090u, "Occult White Wind")]
    [InlineData(49091u, "Occult Aero III")]
    public void Catalog_CarriesTheWholeKit(uint id, string name)
    {
        var action = Action(id);

        Assert.Equal(name, action.Name);
        Assert.Equal(PhantomJob.PhantomBlueMage, action.Job);
    }

    // The block sits immediately before Red Mage's.
    [Fact]
    public void Catalog_DoesNotOverlapRedMage()
    {
        var blue = PhantomActions.All.Where(a => a.Job == PhantomJob.PhantomBlueMage).Select(a => a.ActionId).ToList();
        var red = PhantomActions.All.Where(a => a.Job == PhantomJob.PhantomRedMage).Select(a => a.ActionId).ToList();

        Assert.Empty(blue.Intersect(red));
        Assert.True(blue.Max() < red.Min(), "Blue Mage occupies 49085-49091, Red Mage 49092+");
    }

    // Every Aero grade is pushed best-first and the duty-bar gate picks the one known.
    [Fact]
    public void AeroGrades_ListEveryGradeBestFirst()
    {
        Assert.Equal(
            new[] { PhantomBandRules.OccultAeroIIIId, PhantomBandRules.OccultAeroIIId, PhantomBandRules.OccultAeroId },
            PhantomBandRules.AeroGradesDescending);
    }

    [Fact]
    public void AeroGrades_CatalogTiersDescendWithTheOrder()
    {
        var tiers = PhantomBandRules.AeroGradesDescending.Select(id => Action(id).RequiredLevel).ToList();

        Assert.Equal(tiers.OrderByDescending(t => t), tiers);
    }

    // White Wind heals the party for the caster's current HP.
    [Fact]
    public void WhiteWind_FullHpCasterWithDyingParty_Fires()
    {
        Assert.True(PhantomBandRules.ShouldWhiteWind(partyAvgHpPct: 0.35f, selfHpPct: 1.0f, inCombat: true));
    }

    [Fact]
    public void WhiteWind_HealthyParty_Holds()
    {
        Assert.False(PhantomBandRules.ShouldWhiteWind(partyAvgHpPct: 0.95f, selfHpPct: 1.0f, inCombat: true));
    }

    // At near-zero self HP the heal is near zero, not worth the 150 s recast.
    [Fact]
    public void WhiteWind_CasterBelowFloor_Holds()
    {
        Assert.False(PhantomBandRules.ShouldWhiteWind(partyAvgHpPct: 0.35f, selfHpPct: 0.10f, inCombat: true));
    }

    [Fact]
    public void WhiteWind_OutOfCombat_Holds()
    {
        Assert.False(PhantomBandRules.ShouldWhiteWind(partyAvgHpPct: 0.35f, selfHpPct: 1.0f, inCombat: false));
    }
}

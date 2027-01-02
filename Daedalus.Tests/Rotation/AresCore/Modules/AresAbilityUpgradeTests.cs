using System.Linq;
using Daedalus.Data;
using Daedalus.Rotation.AresCore.Abilities;
using Xunit;

namespace Daedalus.Tests.Rotation.AresCore.Modules;

/// <summary>
/// Ares defensive behaviors carry their level upgrades, so the scheduler dispatches the level's id: the base id's
/// quest-unlock gate rejects it once upgraded (Vengeance 44 at Lv92+).
/// </summary>
public sealed class AresAbilityUpgradeTests
{
    [Fact]
    public void Vengeance_UpgradesToDamnationAt92()
    {
        var ups = AresAbilities.Vengeance.LevelReplacements;
        Assert.NotNull(ups);
        Assert.Contains(ups!, u => u.Level == 92 && u.Replacement.ActionId == WARActions.Damnation.ActionId);
    }

    [Fact]
    public void RawIntuition_UpgradesToBloodwhettingAt82()
    {
        var ups = AresAbilities.RawIntuition.LevelReplacements;
        Assert.NotNull(ups);
        Assert.Contains(ups!, u => u.Level == 82 && u.Replacement.ActionId == WARActions.Bloodwhetting.ActionId);
    }
}

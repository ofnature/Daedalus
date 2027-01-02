using System;
using Daedalus.Services.Occult;
using Xunit;

namespace Daedalus.Tests.Services.Occult;

/// <summary>
/// The Forbidden Folios Pages exist to cast an action: targetable, attackable-flagged and immune to damage,
/// so both of the table's "is this a real enemy" tests wrongly say yes.
/// </summary>
public sealed class InvulnerableMechanicTests
{
    private static OccultWeaknessEntry Page(uint nameId, OccultElement elements = OccultElement.None) => new()
    {
        NameId = nameId,
        Name = "Page 16",
        TerritoryId = 1346,
        CriticalEncounter = "Forbidden Folios",
        MaxHp = 74_755_100,
        // The game reports these as both targetable and attackable.
        EverTargetable = true,
        EverAttackable = true,
        Elements = elements,
        Sightings = 317,
        LastSeenUtc = new DateTime(2026, 9, 8, 1, 9, 10, DateTimeKind.Utc).ToString("O"),
    };

    [Theory]
    [InlineData(14521u)]  // Page 16
    [InlineData(14522u)]  // Page 8
    [InlineData(14528u)]  // Page 512
    [InlineData(3915u)]   // Page 64
    public void AllFourPages_AreDropped(uint nameId)
        => Assert.False(ElementalWeaknessLog.IsWorthKeeping(Page(nameId)));

    /// <summary>The untargetable rule requires never-targetable and these are targetable, so the id list is needed.</summary>
    [Fact]
    public void TheUntargetableRule_DoesNotCatchThem()
        => Assert.False(ElementalWeaknessLog.IsMechanicObject(Page(14521)));

    /// <summary>A revealed element beats the hardcoded list.</summary>
    [Fact]
    public void ARevealedElement_OverridesTheList()
        => Assert.True(ElementalWeaknessLog.IsWorthKeeping(Page(14521, OccultElement.Wind)));

    /// <summary>A real Forbidden Folios add in the same encounter must survive.</summary>
    [Fact]
    public void RealAddsInTheSameEncounter_AreKept()
    {
        var rothound = new OccultWeaknessEntry
        {
            NameId = 14915,
            Name = "Crescent Rothound",
            TerritoryId = 1346,
            CriticalEncounter = "Forbidden Folios",
            MaxHp = 772_030,
            EverTargetable = true,
            EverAttackable = true,
            Elements = OccultElement.Fire,
            Sightings = 3214,
            LastSeenUtc = new DateTime(2026, 9, 8, 1, 9, 10, DateTimeKind.Utc).ToString("O"),
        };

        Assert.True(ElementalWeaknessLog.IsWorthKeeping(rothound));
    }

    /// <summary>The list holds confirmed ids only, so it stays tiny.</summary>
    [Fact]
    public void TheListStaysShortAndConfirmed()
    {
        Assert.Equal(4, ElementalWeaknessLog.InvulnerableNameIds.Count);
        foreach (var id in ElementalWeaknessLog.InvulnerableNameIds)
            Assert.DoesNotContain(id, ElementalWeaknessLog.NonCombatNameIds);
    }
}

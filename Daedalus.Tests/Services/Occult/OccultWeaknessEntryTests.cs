using Daedalus.Services.Occult;
using Xunit;

namespace Daedalus.Tests.Services.Occult;

/// <summary>
/// The object table reports some non-enemies as hostile NPCs. The filter runs on load as well as on record,
/// because the log rewrites the local file wholesale.
/// </summary>
public class OccultWeaknessHygieneTests
{
    private static OccultWeaknessEntry Entry(
        uint nameId = 13884, string name = "Crescent Garula", uint maxHp = 634_571,
        OccultElement elements = OccultElement.None) => new()
    {
        NameId = nameId,
        Name = name,
        TerritoryId = 1252,
        MaxHp = maxHp,
        Elements = elements,
    };

    [Fact]
    public void RealTrashMob_IsKept()
    {
        Assert.True(ElementalWeaknessLog.IsWorthKeeping(Entry()));
    }

    [Theory]
    [InlineData(541u, "Striking Dummy")]
    [InlineData(7248u, "Happy Bunny")]
    [InlineData(7958u, "Hidden Trap")]
    [InlineData(13967u, "Trap")]
    public void NonCombatObjects_AreDropped(uint nameId, string name)
    {
        Assert.True(ElementalWeaknessLog.NonCombatNameIds.Contains(nameId));
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(Entry(nameId, name, maxHp: 4_716_915)));
    }

    /// <summary>Boss and trash calls are relative to the zone median, so a 4.7M non-enemy in the trash bucket skews it.</summary>
    [Fact]
    public void StrikingDummy_IsDroppedEvenThoughItsHpLooksLikeAnEncounter()
    {
        var dummy = Entry(541u, "Striking Dummy", maxHp: 4_716_915);

        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(dummy.MaxHp, seenInCriticalEncounter: false, zoneMedianHp: 704_242, zoneSamples: 40));
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(dummy));
    }

    [Fact]
    public void NamelessOrUnmeasuredRows_AreDropped()
    {
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(Entry(name: "", maxHp: 7_475_510)));
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(Entry(name: "Hinkypunk", maxHp: 0)));
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(Entry(maxHp: ElementalWeaknessLog.MinCredibleMaxHp - 1)));
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(Entry(nameId: 0)));
    }

    /// <summary>Elements only appear when something reveals them (Occult Libra), so a learned element is kept.</summary>
    [Fact]
    public void ALearnedElement_SurvivesEveryQualityComplaint()
    {
        Assert.True(ElementalWeaknessLog.IsWorthKeeping(Entry(name: "", maxHp: 0, elements: OccultElement.Wind)));
        Assert.True(ElementalWeaknessLog.IsWorthKeeping(Entry(maxHp: 5, elements: OccultElement.Fire)));

        // A non-enemy is still dropped: a dummy cannot have a real weakness.
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(
            Entry(541u, "Striking Dummy", maxHp: 4_716_915, elements: OccultElement.Ice)));
    }

    [Fact]
    public void ShippedSeed_CarriesNoJunk()
    {
        var seed = LoadShippedSeed();

        Assert.NotEmpty(seed);
        Assert.All(seed, e => Assert.True(
            ElementalWeaknessLog.IsWorthKeeping(e),
            $"shipped seed row '{e.Name}' (NameId {e.NameId}, {e.MaxHp:N0} HP) would be filtered on load"));
    }

    private static System.Collections.Generic.List<OccultWeaknessEntry> LoadShippedSeed()
    {
        var asm = typeof(ElementalWeaknessLog).Assembly;
        var resource = System.Linq.Enumerable.FirstOrDefault(
            asm.GetManifestResourceNames(),
            n => n.EndsWith("OccultWeaknessSeed.json", System.StringComparison.Ordinal));
        Assert.NotNull(resource);

        using var stream = asm.GetManifestResourceStream(resource!);
        Assert.NotNull(stream);
        using var reader = new System.IO.StreamReader(stream!);
        return System.Text.Json.JsonSerializer
            .Deserialize<System.Collections.Generic.List<OccultWeaknessEntry>>(reader.ReadToEnd())!;
    }
}

// The boss line is the zone's own median enemy HP times a multiple; the absolute value only bootstraps an unseen zone.
public class OccultWeaknessClassificationTests
{
    private const uint Fallback = ElementalWeaknessLog.BossHpThresholdFallback;
    private const int Enough = ElementalWeaknessLog.MinZoneSamplesForRelative;

    [Fact]
    public void FewSamples_FallsBackToTheAbsoluteLine()
    {
        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(Fallback - 1, seenInCriticalEncounter: true, zoneMedianHp: 50_000, zoneSamples: 1));
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(Fallback, seenInCriticalEncounter: true, zoneMedianHp: 50_000, zoneSamples: 1));
    }

    [Fact]
    public void WithSamples_TheZonesOwnMedianSetsTheLine()
    {
        // Median 40k puts the line at 400k, so a 500k mob is a boss below the 1M bootstrap.
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(500_000, seenInCriticalEncounter: true, zoneMedianHp: 40_000, zoneSamples: Enough));
        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(300_000, seenInCriticalEncounter: true, zoneMedianHp: 40_000, zoneSamples: Enough));
    }

    [Fact]
    public void HighMedianZone_DoesNotPromoteEveryMobToBoss()
    {
        // Median 2M puts the line at 20M, so a 3M mob is trash there.
        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(3_000_000, seenInCriticalEncounter: false, zoneMedianHp: 2_000_000, zoneSamples: Enough));
    }

    /// <summary>A critical encounter has a boss, a FATE an elite; a big enemy with neither stamp is a field notorious.</summary>
    [Fact]
    public void EncounterType_DecidesWhetherItIsABossOrAnElite()
    {
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(5_000_000, seenInCriticalEncounter: true, zoneMedianHp: 40_000, zoneSamples: Enough));

        Assert.Equal(OccultEnemyKind.FateElite,
            ElementalWeaknessLog.Classify(5_000_000, seenInCriticalEncounter: false, zoneMedianHp: 40_000, zoneSamples: Enough,
                seenInFate: true));

        Assert.Equal(OccultEnemyKind.FieldNotorious,
            ElementalWeaknessLog.Classify(5_000_000, seenInCriticalEncounter: false, zoneMedianHp: 40_000, zoneSamples: Enough));

        // A CE stamp outranks a FATE stamp.
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(5_000_000, seenInCriticalEncounter: true, zoneMedianHp: 40_000, zoneSamples: Enough,
                seenInFate: true));
    }

    /// <summary>An encounter's named target is its elite whatever its HP (Nammu: 152,523, a fifth of trash).</summary>
    [Fact]
    public void TinyFateElite_IsStillAnElite()
    {
        Assert.Equal(OccultEnemyKind.FateElite,
            ElementalWeaknessLog.Classify(
                152_523, seenInCriticalEncounter: false, zoneMedianHp: 704_242, zoneSamples: Enough,
                seenInFate: true, isEncounterTopMember: true));
    }

    /// <summary>The target rule only promotes, so a 9M add in an 844k-median zone still reads as a boss.</summary>
    [Fact]
    public void FatEncounterAdd_StillClassifiesOnHp_KnownLimitation()
    {
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(
                9_170_210, seenInCriticalEncounter: true, zoneMedianHp: 843_584, zoneSamples: Enough,
                isEncounterTopMember: false));
    }

    [Fact]
    public void EncounterTarget_TakesItsWordFromTheEncounterType()
    {
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(
                90_098_725, seenInCriticalEncounter: true, zoneMedianHp: 704_242, zoneSamples: Enough,
                isEncounterTopMember: true));

        Assert.Equal(OccultEnemyKind.FateElite,
            ElementalWeaknessLog.Classify(
                23_840_286, seenInCriticalEncounter: false, zoneMedianHp: 704_242, zoneSamples: Enough,
                seenInFate: true, isEncounterTopMember: true));
    }

    /// <summary>Enemies with no encounter still fall back to the zone-relative HP line.</summary>
    [Fact]
    public void FieldEnemies_StillUseTheHpLine()
    {
        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(700_000, seenInCriticalEncounter: false, zoneMedianHp: 704_242, zoneSamples: Enough));
        Assert.Equal(OccultEnemyKind.FieldNotorious,
            ElementalWeaknessLog.Classify(33_104_646, seenInCriticalEncounter: false, zoneMedianHp: 704_242, zoneSamples: Enough));
    }

    /// <summary>Mechanic objects can carry encounter-sized HP (the Forbidden Folios Pages are 74M each).</summary>
    [Fact]
    public void UntargetableMechanicObject_OutranksItsHpPool()
    {
        Assert.Equal(OccultEnemyKind.MechanicObject,
            ElementalWeaknessLog.Classify(74_755_100, seenInCriticalEncounter: true, zoneMedianHp: 840_000, zoneSamples: Enough,
                isMechanicObject: true));
    }

    /// <summary>
    /// EverAttackable must never gate classification: the probe is range-limited while the log scans the
    /// whole object table, so most attacked rows read false.
    /// </summary>
    [Fact]
    public void NeverAttackable_DoesNotMakeSomethingANonEnemy()
    {
        var nammu = new OccultWeaknessEntry
        {
            NameId = 1, Name = "Nammu", TerritoryId = 1252, MaxHp = 152_523,
            Sightings = 738, EverTargetable = true, EverAttackable = false,
        };

        Assert.False(ElementalWeaknessLog.IsNotAnEnemy(nammu));
        Assert.False(ElementalWeaknessLog.IsMechanicObject(nammu));
    }

    /// <summary>Friendlies (the escort pot) are targetable, so they are dropped by the NonCombatNameIds list.</summary>
    [Fact]
    public void Friendlies_AreNotAutoDetected_TheyAreListed()
    {
        var pot = new OccultWeaknessEntry
        {
            NameId = 13742, Name = "Persistent Pot", TerritoryId = 1252, MaxHp = 188_300,
            Sightings = 500, EverTargetable = true, EverAttackable = false,
        };

        Assert.False(ElementalWeaknessLog.IsMechanicObject(pot), "targetable — the rule cannot see it");
        Assert.True(ElementalWeaknessLog.NonCombatNameIds.Contains(13742u), "so it is listed by hand");
        Assert.False(ElementalWeaknessLog.IsWorthKeeping(pot), "and the list is what drops it");
    }

    [Fact]
    public void MechanicObjectVerdict_NeedsEvidence_AndYieldsToBothTargetabilityAndAWeakness()
    {
        OccultWeaknessEntry E(int sightings, bool targetable, OccultElement el = OccultElement.None,
            System.DateTime? lastSeen = null) => new()
        {
            NameId = 1, Name = "Page 512", TerritoryId = 1346, MaxHp = 74_755_100,
            Sightings = sightings, EverTargetable = targetable, Elements = el,
            // The verdict needs the row seen since targetability was recorded; an absent flag is unknown.
            LastSeenUtc = (lastSeen ?? new System.DateTime(2026, 8, 14, 0, 0, 0, System.DateTimeKind.Utc))
                .ToString("O"),
        };
        var enough = ElementalWeaknessLog.MinSightingsForTargetabilityVerdict;

        Assert.True(ElementalWeaknessLog.IsMechanicObject(E(enough, targetable: false)));

        // Last seen before the flag existed: EverTargetable is false only because nothing wrote it.
        Assert.False(ElementalWeaknessLog.IsMechanicObject(
            E(enough * 100, targetable: false,
              lastSeen: ElementalWeaknessLog.TargetabilityTrackedSinceUtc.AddDays(-1))));

        // Too few sightings.
        Assert.False(ElementalWeaknessLog.IsMechanicObject(E(enough - 1, targetable: false)));

        // Targetable even once means a real enemy; bosses go untargetable between phases.
        Assert.False(ElementalWeaknessLog.IsMechanicObject(E(enough, targetable: true)));

        // A revealed weakness proves it was hit, whatever the flag said.
        Assert.False(ElementalWeaknessLog.IsMechanicObject(E(enough, targetable: false, OccultElement.Ice)));
    }

    [Fact]
    public void CriticalEncounterAdds_StayTrash()
    {
        // Adds carry the CE flag too; HP tells them apart.
        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(60_000, seenInCriticalEncounter: true, zoneMedianHp: 40_000, zoneSamples: Enough));
    }

    [Fact]
    public void ZeroMedian_NeverDividesTheZoneByNothing()
    {
        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(500_000, seenInCriticalEncounter: false, zoneMedianHp: 0, zoneSamples: Enough));
    }

    [Fact]
    public void RealFieldScale_DarkArtistryBoss_ClassifiesFromTrashSizedMedian()
    {
        // CEs are unsynced (sized for 72 players), so the Dark Artistry boss carries ~450M HP
        // against a 1.2M line from a 120k median.
        Assert.Equal(OccultEnemyKind.CriticalEncounterBoss,
            ElementalWeaknessLog.Classify(450_000_000, seenInCriticalEncounter: true, zoneMedianHp: 120_000, zoneSamples: Enough));

        Assert.Equal(OccultEnemyKind.Trash,
            ElementalWeaknessLog.Classify(1_100_000, seenInCriticalEncounter: false, zoneMedianHp: 120_000, zoneSamples: Enough));
    }

    [Fact]
    public void RescaleFraction_TreatsACollapsedPoolAsAPatch_NotAMidFightReading()
    {
        // A boss that reappears at a fraction of its recorded HP has been rescaled by a patch.
        const uint prePatch = 450_000_000;
        var postPatch = (uint)(prePatch * ElementalWeaknessLog.RescaleDetectionFraction) - 1;
        Assert.True(postPatch <= prePatch * ElementalWeaknessLog.RescaleDetectionFraction);

        // A mid-fight reading (boss at 60% HP) is not a rescale.
        var midFight = (uint)(prePatch * 0.6f);
        Assert.False(midFight <= prePatch * ElementalWeaknessLog.RescaleDetectionFraction);
    }

    [Fact]
    public void GarbageMaxHp_IsNeverCredible()
    {
        // A transient spawn-time read can report a boss at 44 HP.
        Assert.False(ElementalWeaknessLog.IsCredibleMaxHp(44));
        Assert.False(ElementalWeaknessLog.IsCredibleMaxHp(0));
        Assert.True(ElementalWeaknessLog.IsCredibleMaxHp(ElementalWeaknessLog.MinCredibleMaxHp));
        Assert.True(ElementalWeaknessLog.IsCredibleMaxHp(216_049_771));
    }

    [Fact]
    public void GarbageReading_NeverLooksLikeARescale()
    {
        Assert.False(ElementalWeaknessLog.LooksLikeRescale(stored: 216_049_771, observed: 44));
    }

    [Fact]
    public void GenuineCollapse_StillLooksLikeARescale()
    {
        // It still needs a second agreeing sighting before it is committed (RescaleConfirmations).
        Assert.True(ElementalWeaknessLog.LooksLikeRescale(stored: 450_000_000, observed: 9_000_000));
        Assert.True(ElementalWeaknessLog.RescaleConfirmations >= 2);
    }

    [Fact]
    public void MidFightReading_IsNotARescale()
    {
        Assert.False(ElementalWeaknessLog.LooksLikeRescale(stored: 216_000_000, observed: 130_000_000));
    }

    [Fact]
    public void CriticalEncounterGroup_KeepsAddsAndDropsBystanders()
    {
        // North Horn tiers: field mobs 780-850k (the zone median), encounter adds 4-7M, bosses 126-216M.
        const uint median = 800_000;
        const int enough = ElementalWeaknessLog.MinZoneSamplesForRelative;

        Assert.True(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 4_086_110, median, enough)); // Abductor's Plume
        Assert.True(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 6_967_100, median, enough)); // Alabaster Golem
        Assert.True(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 216_049_771, median, enough)); // Alabaster Blade

        // Bystanders, merely visible while the CE ran.
        Assert.False(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 783_328, median, enough)); // Crescent Wraith
        Assert.False(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 843_584, median, enough)); // Crescent Arioch
        Assert.False(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 188_300, median, enough)); // Persistent Pot
    }

    [Fact]
    public void CriticalEncounterGroup_NeverAppliesToMobsNotSeenInOne()
    {
        Assert.False(ElementalWeaknessLog.IsCriticalEncounterParticipant(false, 200_000_000, 800_000, 50));
    }

    [Fact]
    public void CriticalEncounterGroup_ThinZone_KeepsTheRawSighting()
    {
        // Too little data to judge, so the raw sighting stands.
        Assert.True(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 783_328, zoneMedianHp: 800_000, zoneSamples: 1));
        Assert.True(ElementalWeaknessLog.IsCriticalEncounterParticipant(true, 783_328, zoneMedianHp: 0, zoneSamples: 99));
    }

    [Fact]
    public void Elements_AreFlags_SoAMobCanCarryMoreThanOne()
    {
        var e = new OccultWeaknessEntry { Elements = OccultElement.Ice };
        e.Elements |= OccultElement.Wind;

        Assert.True((e.Elements & OccultElement.Ice) != 0);
        Assert.True((e.Elements & OccultElement.Wind) != 0);
        Assert.False((e.Elements & OccultElement.Fire) != 0);
    }
}

using System.IO;
using System.Text.RegularExpressions;
using Daedalus.Config;
using Daedalus.Rotation.Phantom;
using Xunit;
using C = Daedalus.Rotation.Phantom.PhantomBandRules.EtherCandidate;
using P = Daedalus.Rotation.Phantom.PhantomBandRules.PotionCandidate;

namespace Daedalus.Tests.Rotation.Phantom;

// Occult Ether and Occult Potion both consume an Occult Potion item.
public sealed class PhantomChemistEtherTests
{
    private static PhantomConfig Cfg(int reserve = 1) => new() { ChemistEtherMpThreshold = 2000, ChemistPotionReserve = reserve };

    [Theory]
    [InlineData(0u, false)]
    [InlineData(1u, false)]   // exactly the reserve, kept for HP
    [InlineData(2u, true)]
    [InlineData(5u, true)]
    public void EtherLeavesTheReserveAlone(uint potions, bool expected)
        => Assert.Equal(expected, PhantomBandRules.ShouldUseEther(Cfg(reserve: 1), currentMp: 500, maxMp: 10000, potions, inCombat: true));

    [Fact]
    public void AReserveOfZeroLetsTheLastPotionGoOnMp()
        => Assert.True(PhantomBandRules.ShouldUseEther(Cfg(reserve: 0), currentMp: 500, maxMp: 10000, potionCount: 1, inCombat: true));

    // The reserve is kept for the HP potion.
    [Fact]
    public void TheHpPotionIgnoresTheReserve()
    {
        var cfg = Cfg(reserve: 3);
        cfg.ChemistPotionHpPct = 0.5f;

        Assert.True(PhantomBandRules.ShouldUsePotion(cfg, selfHpPct: 0.2f, potionCount: 1, inCombat: true));
    }

    [Fact]
    public void ANegativeReserveClampsToZero()
    {
        Assert.False(PhantomBandRules.HasPotionToSpareForEther(Cfg(reserve: -4), potionCount: 0));
        Assert.True(PhantomBandRules.HasPotionToSpareForEther(Cfg(reserve: -4), potionCount: 1));
    }

    [Fact]
    public void PicksTheLowestMpBelowTheThreshold()
    {
        C[] party =
        [
            new(1, CurrentMp: 1900, MaxMp: 10000, DistanceYalms: 0, IsDead: false),  // self
            new(2, CurrentMp: 400,  MaxMp: 10000, DistanceYalms: 12, IsDead: false),
            new(3, CurrentMp: 1200, MaxMp: 10000, DistanceYalms: 8,  IsDead: false),
        ];

        Assert.Equal(2ul, PhantomBandRules.PickEtherTarget(party, mpThreshold: 2000));
    }

    [Fact]
    public void NobodyBelowTheThresholdMeansNoTarget()
    {
        C[] party =
        [
            new(1, 5000, 10000, 0, false),
            new(2, 2000, 10000, 5, false),   // exactly the threshold is not "below"
        ];

        Assert.Null(PhantomBandRules.PickEtherTarget(party, mpThreshold: 2000));
    }

    [Fact]
    public void SkipsDeadOutOfRangeAndMpLessMembers()
    {
        C[] party =
        [
            new(1, 1500, 10000, 0,  false),
            new(2, 0,    10000, 5,  true),                                         // dead
            new(3, 100,  10000, PhantomBandRules.OccultEtherRangeYalms + 1, false), // beyond 30y
            new(4, 0,    0,     5,  false),                                        // no MP pool
        ];

        Assert.Equal(1ul, PhantomBandRules.PickEtherTarget(party, mpThreshold: 2000));
    }

    // The layer lists the player first, so self wins a tie.
    [Fact]
    public void ATieGoesToTheFirstCandidate()
    {
        C[] party = [new(1, 800, 10000, 0, false), new(2, 800, 10000, 6, false)];

        Assert.Equal(1ul, PhantomBandRules.PickEtherTarget(party, mpThreshold: 2000));
    }

    [Fact]
    public void ReachExactlyAtRangeCounts()
        => Assert.Equal(7ul, PhantomBandRules.PickEtherTarget(
            [new C(7, 100, 10000, PhantomBandRules.OccultEtherRangeYalms, false)], mpThreshold: 2000));

    [Fact]
    public void PotionPicksTheLowestHpFractionNotTheLowestRawHp()
    {
        P[] party =
        [
            new(1, CurrentHp: 9000,  MaxHp: 20000, DistanceYalms: 0,  IsDead: false),  // self, 45%
            new(2, CurrentHp: 16000, MaxHp: 40000, DistanceYalms: 10, IsDead: false),  // tank, 40%
        ];

        Assert.Equal(2ul, PhantomBandRules.PickPotionTarget(party, hpFraction: 0.5f));
    }

    [Fact]
    public void PotionFindsNobodyWhenEveryoneIsAboveTheThreshold()
        => Assert.Null(PhantomBandRules.PickPotionTarget(
            [new P(1, 8000, 10000, 0, false), new P(2, 5000, 10000, 5, false)],   // 80%, exactly 50%
            hpFraction: 0.5f));

    [Fact]
    public void PotionSkipsDeadOutOfRangeAndUnreadableMembers()
    {
        P[] party =
        [
            new(1, 4000, 10000, 0, false),                                            // self, 40%
            new(2, 0,    10000, 5, true),                                             // dead
            new(3, 100,  10000, PhantomBandRules.OccultPotionRangeYalms + 1, false),  // beyond 30y
            new(4, 0,    0,     5, false),                                            // no HP read
        ];

        Assert.Equal(1ul, PhantomBandRules.PickPotionTarget(party, hpFraction: 0.5f));
    }

    [Fact]
    public void PotionTieGoesToTheFirstCandidate()
        => Assert.Equal(1ul, PhantomBandRules.PickPotionTarget(
            [new P(1, 3000, 10000, 0, false), new P(2, 3000, 10000, 7, false)], hpFraction: 0.5f));

    // Reads PhantomActionLayer.cs to check the Settings toggles are actually used.
    [Fact]
    public void TheChemistSurvivalBlockReadsThePotionToggleButNotTheReserve()
    {
        var source = File.ReadAllText(LayerSourcePath());
        var block = Regex.Match(source, @"private void PushSurvival\((.*?)if \(job == PhantomJob\.Monk", RegexOptions.Singleline);
        Assert.True(block.Success, "Chemist survival block not found in PhantomActionLayer");

        var body = block.Groups[1].Value;
        Assert.Contains("cfg.ChemistPotionSelfOnly", body);
        Assert.Contains("FindPotionTarget", body);
        Assert.DoesNotContain("HasPotionToSpareForEther", body);
    }

    [Fact]
    public void TheChemistMpBlockReadsTheToggleAndTheReserve()
    {
        var source = File.ReadAllText(LayerSourcePath());
        var block = Regex.Match(source, @"if \(job == PhantomJob\.Chemist && inCombat\)(.*?)private static IBattleChara\? FindEtherTarget", RegexOptions.Singleline);
        Assert.True(block.Success, "Chemist MP block not found in PhantomActionLayer");

        var body = block.Groups[1].Value;
        Assert.Contains("cfg.ChemistEtherSelfOnly", body);
        Assert.Contains("HasPotionToSpareForEther", body);
        Assert.Contains("FindEtherTarget", body);
    }

    private static string LayerSourcePath()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "Daedalus", "Rotation", "Phantom", "PhantomActionLayer.cs");
    }
}

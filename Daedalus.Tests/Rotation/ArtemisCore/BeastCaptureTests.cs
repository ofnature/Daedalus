using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Daedalus.Data;
using Daedalus.Rotation.ArtemisCore.Modules;
using Daedalus.Services.Beastmaster;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

/// <summary>Compiles in Release too, so it must not reference the DEBUG-only gauge scan parser.</summary>
public sealed class BeastCaptureTests
{
    private static BeastCaptureLedger Ledger() => new(configDirectory: null);

    private static BeastCaptureEntry? Rec(
        BeastCaptureLedger l, string name, string raw,
        BeastCaptureDifficulty tier = BeastCaptureDifficulty.Unknown,
        bool? cap = null, bool? owned = null, int level = 0)
        => l.Record(name, level, tier, cap, 1, "Zone", Vector3.Zero, owned, raw);

    [Fact]
    public void AnAlreadyCapturedBeastIsStillRecorded()
    {
        var entry = Rec(Ledger(), "Ground Squirrel", "owned", cap: true, owned: true)!;

        Assert.True(entry.AlreadyCaptured);
        Assert.Equal(1, entry.Scans);
    }

    [Fact]
    public void AnOwnedRescanKeepsTheSampleThatCarriedTheDifficulty()
    {
        var ledger = Ledger();
        Rec(ledger, "Black Eft", "TIER REPLY", BeastCaptureDifficulty.Trivial, cap: true, owned: false);
        Rec(ledger, "Black Eft", "OWNED REPLY", cap: true, owned: true);

        var e = ledger.Find("Black Eft")!;
        Assert.Equal(["TIER REPLY", "OWNED REPLY"], e.RawSamples);
        Assert.Equal("OWNED REPLY", e.RawText);
        Assert.Equal(BeastCaptureDifficulty.Trivial, e.Difficulty);
    }

    // Re-parse relies on last-seen order to let the newest reply win.
    [Fact]
    public void ARepeatedReplyMovesToTheEnd()
    {
        var ledger = Ledger();
        Rec(ledger, "B", "A");
        Rec(ledger, "B", "B");
        Rec(ledger, "B", "A");

        Assert.Equal(["B", "A"], ledger.Find("B")!.RawSamples);
    }

    [Fact]
    public void RawSamplesAreCapped()
    {
        var ledger = Ledger();
        for (var i = 0; i < BeastCaptureLedger.MaxRawSamples + 5; i++)
            Rec(ledger, "B", $"reply {i}");

        var samples = ledger.Find("B")!.RawSamples;
        Assert.Equal(BeastCaptureLedger.MaxRawSamples, samples.Count);
        Assert.Equal($"reply {BeastCaptureLedger.MaxRawSamples + 4}", samples[^1]);
    }

    [Fact]
    public void ARescanThatUnderstoodNothingDoesNotDestroyKnownFields()
    {
        var ledger = Ledger();
        Rec(ledger, "Beast", "a", BeastCaptureDifficulty.Trivial, cap: true, owned: false, level: 33);
        Rec(ledger, "Beast", "b");

        var e = ledger.Find("Beast")!;
        Assert.Equal(33, e.Level);
        Assert.Equal(BeastCaptureDifficulty.Trivial, e.Difficulty);
        Assert.True(e.Capturable);
        Assert.False(e.AlreadyCaptured);
        Assert.Equal(2, e.Scans);
    }

    [Fact]
    public void OnlyPositiveEvidenceCountsAsKnownCapturable()
    {
        var ledger = Ledger();
        Rec(ledger, "Yes", "t", BeastCaptureDifficulty.Trivial, cap: true, owned: false);
        Rec(ledger, "Unparsed", "t");
        Rec(ledger, "Too Strong", "t", BeastCaptureDifficulty.LevelGated, cap: false, owned: false);
        Rec(ledger, "No Pact", "t", BeastCaptureDifficulty.Impossible, cap: false, owned: false);

        Assert.True(ledger.IsKnownCapturable("Yes"));
        Assert.False(ledger.IsKnownCapturable("Unparsed"));
        Assert.False(ledger.IsKnownCapturable("Too Strong"));
        Assert.False(ledger.IsKnownCapturable("No Pact"));
        Assert.False(ledger.IsKnownCapturable("Never Scanned"));
        Assert.False(ledger.IsKnownCapturable(null));
    }

    [Fact]
    public void AutoCaptureSkipsBeastsAlreadyInTheBestiary()
    {
        var ledger = Ledger();
        Rec(ledger, "Black Eft", "t", BeastCaptureDifficulty.Trivial, cap: true, owned: false);
        Assert.True(ledger.ShouldAutoCapture("Black Eft"));

        Rec(ledger, "Black Eft", "owned", cap: true, owned: true);
        Assert.True(ledger.IsKnownCapturable("Black Eft"));
        Assert.False(ledger.ShouldAutoCapture("Black Eft"));
    }

    [Fact]
    public void LookupIsCaseInsensitive()
    {
        var ledger = Ledger();
        Rec(ledger, "Wild Coeurl", "t", BeastCaptureDifficulty.Trivial, cap: true, owned: false);

        Assert.True(ledger.IsKnownCapturable("wild coeurl"));
        Assert.NotNull(ledger.Find("WILD COEURL"));
    }

    [Fact]
    public void ReparseLetsTheNewestReplyWin()
    {
        var ledger = Ledger();
        Rec(ledger, "B", "gated");
        Rec(ledger, "B", "easy now");

        ledger.Reparse(s => s switch
        {
            "gated" => (BeastCaptureDifficulty.LevelGated, false, false),
            "easy now" => (BeastCaptureDifficulty.Trivial, true, false),
            _ => null,
        });

        var e = ledger.Find("B")!;
        Assert.Equal(BeastCaptureDifficulty.Trivial, e.Difficulty);
        Assert.True(e.Capturable);
    }

    [Fact]
    public void UnrecognisedSamplesAreKeptAndIgnored()
    {
        var ledger = Ledger();
        Rec(ledger, "B", "mystery");

        Assert.Equal(0, ledger.Reparse(_ => null));

        var e = ledger.Find("B")!;
        Assert.Null(e.Capturable);
        Assert.Equal(["mystery"], e.RawSamples);
    }

    [Fact]
    public void ALegacyFileSeedsRawSamplesFromRawText()
    {
        var dir = Path.Combine(Path.GetTempPath(), "daedalus-bst-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "beast-captures.json"),
                """[{"Name":"Black Eft","Difficulty":0,"RawText":"legacy reply"}]""");

            var e = new BeastCaptureLedger(dir).Find("Black Eft")!;

            Assert.Equal(["legacy reply"], e.RawSamples);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private static string TempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "daedalus-bst-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        return dir;
    }

    // The running plugin overwrites direct edits to the main file, so hand data goes through the import file.
    [Fact]
    public void AnImportFileSetsLevelsAndIsAppliedOnce()
    {
        var dir = TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "beast-captures.json"),
                """[{"Name":"Black Eft","Level":0,"RawText":"r"}]""");
            File.WriteAllText(Path.Combine(dir, "beast-captures.import.json"),
                """[{"Name":"Black Eft","Level":6}]""");

            var ledger = new BeastCaptureLedger(dir);

            Assert.Equal(6, ledger.Find("Black Eft")!.Level);
            Assert.False(File.Exists(Path.Combine(dir, "beast-captures.import.json")));
            Assert.Single(Directory.GetFiles(dir, "beast-captures.import.applied-*.json"));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void AnImportCannotTouchTheFieldsThatDriveAutoCapture()
    {
        var dir = TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "beast-captures.json"),
                """[{"Name":"Mystery","Level":0,"RawText":"r"}]""");
            File.WriteAllText(Path.Combine(dir, "beast-captures.import.json"),
                """[{"Name":"Mystery","Level":9,"Capturable":true,"Difficulty":1}]""");

            var ledger = new BeastCaptureLedger(dir);
            var e = ledger.Find("Mystery")!;

            Assert.Equal(9, e.Level);
            Assert.Null(e.Capturable);
            Assert.Equal(BeastCaptureDifficulty.Unknown, e.Difficulty);
            Assert.False(ledger.ShouldAutoCapture("Mystery"));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    [Fact]
    public void AnImportDoesNotInventRowsForUnscannedBeasts()
    {
        var dir = TempDir();
        try
        {
            File.WriteAllText(Path.Combine(dir, "beast-captures.import.json"),
                """[{"Name":"Never Scanned","Level":20}]""");

            Assert.Null(new BeastCaptureLedger(dir).Find("Never Scanned"));
        }
        finally { Directory.Delete(dir, recursive: true); }
    }

    // The TTK service reports float.MaxValue for unknown.
    [Theory]
    [InlineData(float.MaxValue)]
    [InlineData(float.NaN)]
    [InlineData(CaptureModule.NoConfidentEstimateSeconds)]
    public void NoConfidentEstimateMeansNoCapture(float ttk)
    {
        var decision = CaptureModule.Decide(ttk, leadSeconds: 20f, safetyMargin: 10f);

        Assert.False(decision.Fire);
        Assert.Contains("no confident TTK", decision.Why);
    }

    [Fact]
    public void DoesNotFireWhenTheTargetWillOutliveTheDebuff()
    {
        var decision = CaptureModule.Decide(ttkSeconds: 300f, leadSeconds: 20f, safetyMargin: 10f);

        Assert.False(decision.Fire);
        Assert.Contains("expire", decision.Why);
    }

    [Fact]
    public void HoldsWhileTheKillIsStillFurtherOutThanTheLead()
    {
        var decision = CaptureModule.Decide(ttkSeconds: 90f, leadSeconds: 20f, safetyMargin: 10f);

        Assert.False(decision.Fire);
        Assert.Contains("holding", decision.Why);
    }

    [Theory]
    [InlineData(20f)]
    [InlineData(10f)]
    [InlineData(1f)]
    public void FiresOnceTheKillIsWithinTheLead(float ttk)
        => Assert.True(CaptureModule.Decide(ttk, leadSeconds: 20f, safetyMargin: 10f).Fire);

    // The lead is clamped to the 120s debuff minus the safety margin.
    [Fact]
    public void AnAbsurdLeadCannotOutrunTheDebuffWindow()
    {
        Assert.False(CaptureModule.Decide(ttkSeconds: 119f, leadSeconds: 300f, safetyMargin: 10f).Fire);
        Assert.True(CaptureModule.Decide(ttkSeconds: 109f, leadSeconds: 300f, safetyMargin: 10f).Fire);
    }

    [Fact]
    public void ABiggerSafetyMarginAppliesEarlier()
    {
        Assert.True(CaptureModule.Decide(115f, leadSeconds: 300f, safetyMargin: 0f).Fire);
        Assert.False(CaptureModule.Decide(115f, leadSeconds: 300f, safetyMargin: 30f).Fire);
    }

    [Fact]
    public void TheCaptureWindowIsTwoMinutes()
        => Assert.Equal(120f, BSTActions.CaptureWindowSeconds);

    [Fact]
    public void NoPactIsNotStored()
    {
        var l = Ledger();
        Assert.Null(Rec(l, "Kobold Priest", "No pact can be forged with this target...", BeastCaptureDifficulty.Impossible, cap: false));
        Assert.Null(l.Find("Kobold Priest"));
        Assert.Equal(0, l.Count);
        Assert.True(l.IsNoPact("Kobold Priest"));
    }

    [Fact]
    public void NoPactRemovesARowAlreadyKept()
    {
        var l = Ledger();
        Rec(l, "Odd Beast", "unrecognised reply");
        Rec(l, "Odd Beast", "No pact can be forged with this target...", BeastCaptureDifficulty.Impossible, cap: false);
        Assert.Null(l.Find("Odd Beast"));
    }

    [Fact]
    public void ReparseDropsRowsThatTurnOutToBeNoPact()
    {
        var l = Ledger();
        Rec(l, "Aurelia", "flat no");
        l.Reparse(raw => raw == "flat no" ? (BeastCaptureDifficulty.Impossible, false, false) : null);
        Assert.Null(l.Find("Aurelia"));
        Assert.True(l.IsNoPact("Aurelia"));
    }

    [Fact]
    public void LoadPrunesNoPactRowsAndRewritesTheFile()
    {
        var dir = Path.Combine(Path.GetTempPath(), "daedalus-nopact-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            File.WriteAllText(Path.Combine(dir, "beast-captures.json"),
                "[{\"Name\":\"Kobold Priest\",\"Difficulty\":6,\"Capturable\":false},"
                + "{\"Name\":\"Black Eft\",\"Difficulty\":1,\"Capturable\":true}]");

            var l = new BeastCaptureLedger(dir);
            Assert.Null(l.Find("Kobold Priest"));
            Assert.NotNull(l.Find("Black Eft"));

            l.Save();
            var saved = File.ReadAllText(Path.Combine(dir, "beast-captures.json"));
            Assert.DoesNotContain("Kobold Priest", saved);
            Assert.Contains("Black Eft", saved);
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public void ANoPactTargetReadsAsNoPactNotUnscanned()
        => Assert.Contains("no pact", CaptureModule.DescribeSkip("Kobold Priest", null, noPact: true));

    [Theory]
    [InlineData("Black Eft", 41)]
    [InlineData("black eft", 41)]
    [InlineData("Roselet", 20)]
    [InlineData("Ground Squirrel", 2)]
    [InlineData("Cave Bat", 19)]
    [InlineData("Treant Sapling", 36)]
    [InlineData("Sundrake", 35)]
    public void TheListNamesTheBeast(string enemy, int no) => Assert.Equal(no, BstCaptureMobs.BeastFor(enemy)!.BestiaryNo);

    // Left out of the list: untameables, and names the sources flag as wrong or ambiguous.
    [Theory]
    [InlineData("Kobold Priest")]
    [InlineData("Ocean Roseling")]
    [InlineData("Arbor Buzzard")]
    [InlineData("")]
    public void NotInTheList(string enemy) => Assert.Null(BstCaptureMobs.BeastFor(enemy));

    [Fact]
    public void TheDutyBossesUseTheirRealNames()
    {
        Assert.Equal(47, BstCaptureMobs.BeastFor("Wandil")?.BestiaryNo);
        Assert.Null(BstCaptureMobs.BeastFor("Ice Golem")); // a guide's species-name slip, dropped
    }

    [Fact]
    public void EveryRowIsARealBeast() =>
        Assert.All(Enumerable.Range(1, 50), no => Assert.All(BstCaptureMobs.NamesFor(no), n =>
            Assert.Equal(no, BstCaptureMobs.BeastFor(n)!.BestiaryNo)));

    private static CaptureModule.TargetCheck Check(
        string name, BeastCaptureEntry? scan = null, bool noPact = false, bool? owned = false,
        int player = 50, int target = 10)
        => CaptureModule.CheckTarget(name, scan, noPact, BstCaptureMobs.BeastFor(name),
            BstCaptureMobs.BeastFor(name) is null ? null : owned, player, target);

    [Fact]
    public void AListedBeastYouLackIsCaptured() => Assert.True(Check("Black Eft").Go);

    [Fact]
    public void AListedBeastYouOwnIsSkipped()
    {
        var c = Check("Black Eft", owned: true);
        Assert.False(c.Go);
        Assert.Contains("already in your Bestiary", c.Why);
    }

    [Fact]
    public void AnEnemyAboveYouIsSkipped()
    {
        var c = Check("Black Eft", player: 5, target: 6);
        Assert.False(c.Go);
        Assert.Contains("above you", c.Why);
    }

    [Fact]
    public void AtYourLevelIsFine() => Assert.True(Check("Black Eft", player: 6, target: 6).Go);

    [Fact]
    public void UnknownOwnershipWaits() => Assert.False(Check("Black Eft", owned: null).Go);

    [Fact]
    public void UnlistedAndUnscannedIsSkipped()
    {
        var c = Check("Some Stranger");
        Assert.False(c.Go);
        Assert.Contains("use Gauge", c.Why);
    }

    [Fact]
    public void NoPactWinsOverTheList() => Assert.False(Check("Black Eft", noPact: true).Go);

    [Fact]
    public void AScanCoversAnUnlistedEnemy()
    {
        var l = Ledger();
        var scan = Rec(l, "Odd Beast", "easy", BeastCaptureDifficulty.Easy, cap: true, owned: false);
        Assert.True(Check("Odd Beast", scan).Go);
    }

    [Fact]
    public void AnOldLevelGatedScanIsRedecidedByLevel()
    {
        var l = Ledger();
        var scan = Rec(l, "Black Eft", "not yet", BeastCaptureDifficulty.LevelGated, cap: false, owned: false);
        Assert.True(Check("Black Eft", scan, player: 10, target: 6).Go);
        Assert.False(Check("Black Eft", scan, player: 5, target: 6).Go);
    }

    [Fact]
    public void TheBestiaryBeatsAnOldScan()
    {
        var l = Ledger();
        var scan = Rec(l, "Black Eft", "no effort", BeastCaptureDifficulty.Trivial, cap: true, owned: false);
        Assert.False(Check("Black Eft", scan, owned: true).Go);
    }
}

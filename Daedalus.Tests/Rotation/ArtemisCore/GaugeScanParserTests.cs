// The parser under test is DEBUG-only, so these tests are gated the same way.
#if DEBUG
using System.Numerics;
using Daedalus.Rotation.ArtemisCore.Modules;
using Daedalus.Services.Beastmaster;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

/// <summary>The strings in <see cref="RealRepliesMeanWhatTheySay"/> are real game replies, verbatim.</summary>
public sealed class GaugeScanParserTests
{
    private const string NoEffort = "Befriending this beast should take no effort at all.";
    private const string NotYetStrong = "You are not yet strong enough to befriend this beast...";
    private const string AlreadyBefriended = "You have already befriended this beast.";
    private const string NoPact = "No pact can be forged with this target...";
    private const string Easy = "Befriending this beast should be easy.";

    [Theory]
    [InlineData(NoEffort, BeastCaptureDifficulty.Trivial, true, false)]
    [InlineData(Easy, BeastCaptureDifficulty.Easy, true, false)] // capturable; lower odds per fight
    [InlineData(NotYetStrong, BeastCaptureDifficulty.LevelGated, false, false)]
    [InlineData(AlreadyBefriended, BeastCaptureDifficulty.Unknown, true, true)]
    [InlineData(NoPact, BeastCaptureDifficulty.Impossible, false, false)]
    public void RealRepliesMeanWhatTheySay(
        string reply, BeastCaptureDifficulty tier, bool capturable, bool alreadyCaptured)
    {
        var r = GaugeScanParser.Parse(reply, "Beast");

        Assert.True(r.Recognised);
        Assert.Equal(tier, r.Difficulty);
        Assert.Equal(capturable, r.Capturable);
        Assert.Equal(alreadyCaptured, r.AlreadyCaptured);
    }

    // "Not yet strong enough" opens up as the player levels, so it is LevelGated, not Impossible.
    [Fact]
    public void NotYetStrongEnoughIsLevelGatedNotImpossible()
        => Assert.NotEqual(BeastCaptureDifficulty.Impossible, GaugeScanParser.Parse(NotYetStrong).Difficulty);

    [Theory]
    [InlineData(NoEffort)]
    [InlineData(NotYetStrong)]
    [InlineData(AlreadyBefriended)]
    [InlineData(NoPact)]
    public void EveryRealReplyIsRecognisedAsAReply(string reply)
        => Assert.True(GaugeScanParser.IsScanReply(reply));

    // Chat lines that land inside the scan window, verbatim.
    [Theory]
    [InlineData("You have left the sanctuary.")]
    [InlineData("To join, use the level sync function located in the duty list")]
    [InlineData("You are 6 or more levels above the recommended level for this FATE.")]
    [InlineData("You gain 606 (+250%) experience points.")]
    [InlineData("")]
    [InlineData(null)]
    public void ObservedChatNoiseIsNotAReply(string? line)
        => Assert.False(GaugeScanParser.IsScanReply(line));

    // "pact" is matched as a whole word so lines mentioning the action Impact are ignored.
    [Fact]
    public void PactIsMatchedAsAWholeWordNotInsideImpact()
        => Assert.False(GaugeScanParser.IsScanReply("You use Impact."));

    // Unknown wording in the known vocabulary is kept for the unparsed view but sets no fields.
    [Fact]
    public void UnfamiliarWordingIsCapturedButNotActedOn()
    {
        const string hypothetical = "Befriending this beast will require some effort.";

        Assert.True(GaugeScanParser.IsScanReply(hypothetical));

        var r = GaugeScanParser.Parse(hypothetical, "Beast");
        Assert.False(r.Recognised);
        Assert.Equal(BeastCaptureDifficulty.Unknown, r.Difficulty);
        Assert.Null(r.Capturable);
        Assert.Null(GaugeScanParser.Derive(hypothetical));
    }

    [Fact]
    public void MatchingIgnoresCase()
        => Assert.Equal(
            BeastCaptureDifficulty.Trivial,
            GaugeScanParser.Parse(NoEffort.ToUpperInvariant()).Difficulty);

    // Synthetic table: no two real phrases overlap.
    [Fact]
    public void TheLongestMatchingPhraseWins()
    {
        ScanPhrase[] table =
        [
            new("effort", BeastCaptureDifficulty.Easy, true, false),
            new("no effort at all", BeastCaptureDifficulty.Trivial, true, false),
        ];

        Assert.Equal(BeastCaptureDifficulty.Trivial, GaugeScanParser.Parse(NoEffort, "B", table).Difficulty);
    }

    // The reply never names the beast; the name comes from the target.
    [Fact]
    public void TheNameComesFromTheTargetOnly()
    {
        Assert.Equal("Black Eft", GaugeScanParser.Parse(NoEffort, "Black Eft").Name);
        Assert.Null(GaugeScanParser.Parse(NoEffort, knownName: null).Name);
    }

    // Rows logged with nothing understood are corrected from their stored raw text, without a rescan.
    [Fact]
    public void RowsLoggedAgainstTheWrongTableAreCorrectedFromTheirRawText()
    {
        var ledger = new BeastCaptureLedger(configDirectory: null);
        foreach (var (name, reply) in new[]
                 {
                     ("Black Eft", NoEffort),
                     ("Geshunpest", NotYetStrong),
                     ("Ground Squirrel", AlreadyBefriended),
                     ("Treant Sapling", AlreadyBefriended),
                 })
        {
            ledger.Record(name, 0, BeastCaptureDifficulty.Unknown, null, 148, "Central Shroud",
                Vector3.Zero, null, reply);
        }

        Assert.Equal(4, ledger.Reparse(GaugeScanParser.Derive));

        var eft = ledger.Find("Black Eft")!;
        Assert.Equal(BeastCaptureDifficulty.Trivial, eft.Difficulty);
        Assert.True(eft.Capturable);
        Assert.False(eft.AlreadyCaptured);

        Assert.Equal(BeastCaptureDifficulty.LevelGated, ledger.Find("Geshunpest")!.Difficulty);
        Assert.True(ledger.Find("Ground Squirrel")!.AlreadyCaptured);
        Assert.True(ledger.Find("Treant Sapling")!.AlreadyCaptured);

        Assert.True(ledger.ShouldAutoCapture("Black Eft"));
        Assert.False(ledger.ShouldAutoCapture("Geshunpest"));      // too strong yet
        Assert.False(ledger.ShouldAutoCapture("Ground Squirrel")); // already owned
        Assert.False(ledger.ShouldAutoCapture("Treant Sapling"));  // already owned
    }

    [Fact]
    public void ReparseIsIdempotent()
    {
        var ledger = new BeastCaptureLedger(configDirectory: null);
        ledger.Record("Black Eft", 0, BeastCaptureDifficulty.Unknown, null, 1, "Z", Vector3.Zero, null, NoEffort);

        Assert.Equal(1, ledger.Reparse(GaugeScanParser.Derive));
        Assert.Equal(0, ledger.Reparse(GaugeScanParser.Derive));
    }

    [Fact]
    public void AutoCaptureExplainsWhyItSkipsEachRealCase()
    {
        var ledger = new BeastCaptureLedger(configDirectory: null);
        ledger.Record("Geshunpest", 0, BeastCaptureDifficulty.Unknown, null, 1, "Z", Vector3.Zero, null, NotYetStrong);
        ledger.Record("Ground Squirrel", 0, BeastCaptureDifficulty.Unknown, null, 1, "Z", Vector3.Zero, null, AlreadyBefriended);
        ledger.Record("Some Humanoid", 0, BeastCaptureDifficulty.Unknown, null, 1, "Z", Vector3.Zero, null, NoPact);
        ledger.Reparse(GaugeScanParser.Derive);

        Assert.Contains("too strong", CaptureModule.DescribeSkip("Geshunpest", ledger.Find("Geshunpest")));
        Assert.Contains("already in your Bestiary", CaptureModule.DescribeSkip("Ground Squirrel", ledger.Find("Ground Squirrel")));
        Assert.Contains("no pact", CaptureModule.DescribeSkip("Some Humanoid", ledger.Find("Some Humanoid"),
            ledger.IsNoPact("Some Humanoid")));
        Assert.Contains("not scanned yet", CaptureModule.DescribeSkip("Unseen", ledger.Find("Unseen")));
    }
}
#endif

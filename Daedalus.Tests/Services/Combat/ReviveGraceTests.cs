using System;
using System.IO;
using Daedalus.Data;
using Daedalus.Services.Combat;
using Xunit;

namespace Daedalus.Tests.Services.Combat;

/// <summary>
/// Transcendent grants damage immunity for 10s until the character acts; movement does not end it. So actions
/// are held while it is up, as RSR does, and the dodge walks the character clear.
/// </summary>
public sealed class ReviveGraceTests
{
    private const double Cap = 10;
    private const double Floor = 0.5;
    private DateTime _now = new(2026, 9, 19, 12, 0, 0, DateTimeKind.Utc);
    private readonly ReviveGraceTracker _grace;

    public ReviveGraceTests() => _grace = new ReviveGraceTracker(() => _now);

    private void Advance(double seconds) => _now = _now.AddSeconds(seconds);

    /// <summary>An attack on the first frame back would end the immunity inside the AoE.</summary>
    [Fact]
    public void HoldsOnTheVeryFirstFrameBack()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Assert.True(_grace.IsActive);
    }

    /// <summary>While still in danger, held right across the immunity.</summary>
    [Theory]
    [InlineData(0.1)]
    [InlineData(2)]
    [InlineData(5)]
    [InlineData(9.5)]
    public void HeldForAsLongAsTheDangerLasts(double elapsed)
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Advance(elapsed);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);

        Assert.True(_grace.IsActive);
    }

    /// <summary>The buff going away releases the hold immediately, with no trailing delay.</summary>
    [Fact]
    public void TheBuffEndingReleasesTheHoldWithNoTrailingDelay()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Advance(3);
        _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: true, Floor, Cap);

        Assert.False(_grace.IsActive);
        Assert.Equal(0d, _grace.RemainingSeconds);
    }

    /// <summary>A manual action consumes the immunity, the buff drops, and the rotation is live on the next frame.</summary>
    [Fact]
    public void AManualActionHandsControlStraightBack()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Advance(0.5);
        _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: true, Floor, Cap);   // buff consumed by the player's action

        Assert.False(_grace.IsActive);
    }


    /// <summary>The dodge goes first, then the rotation takes over without waiting out the full immunity.</summary>
    [Fact]
    public void ReleasesAsSoonAsTheCharacterIsClear()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Advance(Floor);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);

        Assert.False(_grace.IsActive);
        Assert.Equal(0d, _grace.RemainingSeconds);
    }

    /// <summary>
    /// Not on the first frame: the engine has not seen the mechanic yet, so "nothing is steering and the
    /// ground looks fine" cannot be told apart from being clear.
    /// </summary>
    [Fact]
    public void DoesNotReleaseOnTheFirstFrameEvenIfNothingLooksWrong()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);
        Assert.True(_grace.IsActive);
    }

    [Theory]
    [InlineData(0d, true)]
    [InlineData(Floor - 0.05, true)]
    [InlineData(Floor, false)]
    [InlineData(2d, false)]
    public void TheFloorHasToPassBeforeClearCounts(double elapsed, bool stillHeld)
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);
        Advance(elapsed);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);

        Assert.Equal(stillHeld, _grace.IsActive);
    }

    /// <summary>Clear, then a second telegraph lands on the spot: hold again while the immunity lasts.</summary>
    [Fact]
    public void HoldsAgainIfDangerReturnsWhileStillImmune()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Advance(1);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);
        Assert.False(_grace.IsActive);

        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Assert.True(_grace.IsActive);
    }

    /// <summary>
    /// A missing movement plugin costs a moment, not the whole window: with nothing to ask, the caller
    /// reports clear and the hold falls back to its floor.
    /// </summary>
    [Fact]
    public void WithNoEngineToAskTheHoldIsJustTheFloor()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);
        Advance(Floor + 0.01);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, Cap);

        Assert.False(_grace.IsActive);
    }


    /// <summary>Mid-dodge is never clear, whatever the ground says; standing in a telegraph is not clear either.</summary>
    [Theory]
    [InlineData(false, false, true, true)]    // still, nothing steering, ground safe -> clear
    [InlineData(true, false, true, false)]    // moving
    [InlineData(false, true, true, false)]    // engine steering
    [InlineData(false, false, false, false)]  // standing in a telegraph
    [InlineData(true, true, false, false)]
    public void ClearMeansStillAndUnsteeredAndOnSafeGround(
        bool isMoving, bool externalSteering, bool spotSafe, bool expected)
        => Assert.Equal(expected, ReviveGraceTracker.IsClearOfDanger(isMoving, externalSteering, spotSafe));

    /// <summary>The cap is measured from the first frame the buff was seen, so it bounds the hold even if the buff outlives it.</summary>
    [Fact]
    public void TheCapBoundsTheHoldEvenIfTheBuffPersists()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 3);
        Advance(2.9);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 3);
        Assert.True(_grace.IsActive);

        Advance(0.2);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 3);
        Assert.False(_grace.IsActive);
    }

    /// <summary>
    /// Frames keep arriving while the buff is up; the deadline must stay anchored to the first one
    /// rather than sliding forward with each, or the cap would never be reached.
    /// </summary>
    [Fact]
    public void TheDeadlineIsAnchoredToTheFirstFrameNotTheLatest()
    {
        for (var i = 0; i < 40; i++)
        {
            _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 2);
            Advance(0.1);
        }

        Assert.False(_grace.IsActive);   // 4s of frames against a 2s cap
    }

    [Fact]
    public void RemainingSecondsCountsTheHoldDown()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Assert.Equal(Cap, _grace.RemainingSeconds, precision: 3);

        Advance(4);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Assert.Equal(Cap - 4, _grace.RemainingSeconds, precision: 3);
    }

    /// <summary>The expensive failure would be holding the rotation in ordinary combat.</summary>
    [Fact]
    public void NeverHoldsWithoutTheBuff()
    {
        for (var i = 0; i < 100; i++)
        {
            _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: true, Floor, Cap);
            Advance(0.1);
            Assert.False(_grace.IsActive);
        }
    }

    /// <summary>A second raise later in the fight gets its own full window, not a spent one.</summary>
    [Fact]
    public void ASecondRaiseGetsItsOwnWindow()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 2);
        Advance(5);
        _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: false, Floor, maxHoldSeconds: 2);
        Assert.False(_grace.IsActive);

        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 2);
        Assert.True(_grace.IsActive);
    }

    [Theory]
    [InlineData(0d)]
    [InlineData(-1d)]
    public void ZeroOrLessDisablesTheHold(double maxHoldSeconds)
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds);
        Assert.False(_grace.IsActive);
    }

    /// <summary>Turning it off mid-hold must release the character, not strand it.</summary>
    [Fact]
    public void TurningItOffReleasesAHoldInProgress()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, Cap);
        Assert.True(_grace.IsActive);

        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, Floor, maxHoldSeconds: 0d);
        Assert.False(_grace.IsActive);
    }

    /// <summary>BaseRotation is too game-coupled to instantiate in a test, so the wiring is checked in its source.</summary>
    [Fact]
    public void TheRotationConsultsItAndStandsDown()
    {
        var source = File.ReadAllText(BaseRotationSourcePath());

        Assert.Matches(
            @"ReviveGrace\.NoteFrame\(\s*raiseImmune,\s*IsClearOfDangerAfterRaise\(player, isMoving\),\s*Configuration\.ReviveHoldMinSeconds,\s*Configuration\.ReviveHoldSeconds,\s*raiseImmune \? RotationServices\.BossModSafety\?\.NextRaidwideInSeconds \?\? float\.MaxValue : float\.MaxValue\)",
            source);
        Assert.Matches(@"if \(ReviveGrace\.IsActive\)\s*\r?\n\s*return;", source);
    }

    /// <summary>The floor is armed where the rotation is skipped for being dead, or the first frame back leaks.</summary>
    [Fact]
    public void TheDeathGateArmsTheFloor()
    {
        var plugin = Path.Combine(Path.GetDirectoryName(BaseRotationSourcePath())!, "..", "..", "Plugin.cs");
        var source = File.ReadAllText(plugin);

        Assert.Matches(
            @"if \(localPlayer\.CurrentHp == 0\)\s*\{[^}]*ReviveGrace\.NoteDead\(configuration\.ReviveHoldMinSeconds, configuration\.ReviveHoldSeconds\);\s*return;",
            source);
    }

    private static string BaseRotationSourcePath()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "Daedalus", "Rotation", "Base", "BaseRotation.cs");
    }

    /// <summary>The death gate arms the floor, so the first frame up is held before any status has been read.</summary>
    [Fact]
    public void TheFirstFrameUpIsHeldBeforeTheBuffIsRead()
    {
        _grace.NoteDead(minHoldSeconds: 2, Cap);
        Advance(0.016);
        _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: true, minHoldSeconds: 2, Cap);

        Assert.True(_grace.IsActive);
    }

    [Theory]
    [InlineData(1.9, true)]
    [InlineData(2.1, false)]
    public void WithNoImmunityTheHoldIsJustTheFloor(double elapsed, bool stillHeld)
    {
        _grace.NoteDead(minHoldSeconds: 2, Cap);
        Advance(elapsed);
        _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: true, minHoldSeconds: 2, Cap);

        Assert.Equal(stillHeld, _grace.IsActive);
        if (!stillHeld)
            Assert.Equal("no immunity to keep", _grace.EndedBy);
    }

    /// <summary>The buff turning up a few frames after the HP is timed from standing up, not from when it was read.</summary>
    [Fact]
    public void ALateBuffIsTimedFromStandingUp()
    {
        _grace.NoteDead(minHoldSeconds: 2, Cap);
        Advance(0.3);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, minHoldSeconds: 2, Cap);
        Assert.True(_grace.IsActive);

        Advance(1.8); // 2.1s up, 1.8s since the buff was read
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, minHoldSeconds: 2, Cap);

        Assert.False(_grace.IsActive);
        Assert.Equal("standing clear", _grace.EndedBy);
    }

    /// <summary>Clear ground does not shorten the wait the player asked for.</summary>
    [Theory]
    [InlineData(3d, 2.9, true)]
    [InlineData(3d, 3.0, false)]
    [InlineData(0d, 0.0, false)]
    public void ClearDoesNotCountBeforeTheFloorTheSettingAsksFor(double floor, double elapsed, bool stillHeld)
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, floor, Cap);
        Advance(elapsed);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, floor, Cap);

        Assert.Equal(stillHeld, _grace.IsActive);
    }

    /// <summary>A floor set above the cap must not outlast it: the cap is the longest the character is ever held.</summary>
    [Fact]
    public void TheFloorIsNeverLongerThanTheCap()
    {
        _grace.NoteDead(minHoldSeconds: 8, maxHoldSeconds: 3);
        Advance(0.1);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, minHoldSeconds: 8, maxHoldSeconds: 3);
        Assert.True(_grace.IsActive);

        Advance(3);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, minHoldSeconds: 8, maxHoldSeconds: 3);
        Assert.False(_grace.IsActive);
    }

    /// <summary>The player acting during the floor spends the immunity: nothing is left to wait for.</summary>
    [Fact]
    public void ActingDuringTheFloorHandsControlBack()
    {
        _grace.NoteDead(minHoldSeconds: 2, Cap);
        Advance(0.1);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, minHoldSeconds: 2, Cap);
        Advance(0.5);
        _grace.NoteFrame(postReviveInvulnerable: false, clearOfDanger: true, minHoldSeconds: 2, Cap);

        Assert.False(_grace.IsActive);
        Assert.Equal("the immunity ending", _grace.EndedBy);
    }

    /// <summary>A death from before the rotation was switched off is not this raise's: the buff gets its own full window.</summary>
    [Fact]
    public void AnOldDeathDoesNotEatTheWindow()
    {
        _grace.NoteDead(minHoldSeconds: 2, Cap);
        Advance(60);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, minHoldSeconds: 2, Cap);

        Assert.True(_grace.IsActive);
        Assert.Equal(Cap, _grace.RemainingSeconds, precision: 3);
    }

    [Fact]
    public void TurnedOffNothingIsArmedAtTheDeathGate()
    {
        _grace.NoteDead(minHoldSeconds: 2, maxHoldSeconds: 0);

        Assert.False(_grace.IsActive);
    }

    /// <summary>
    /// Safe ground does not help against a raidwide. One the boss engine says lands inside the window is
    /// waited out under the immunity, then the fight is handed back.
    /// </summary>
    [Fact]
    public void ARaidwideDueInsideTheWindowIsWaitedOut()
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, maxHoldSeconds: 5, secondsUntilRaidwide: 3);
        Advance(2); // past the floor, standing clear, the raidwide 1s away
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, maxHoldSeconds: 5, secondsUntilRaidwide: 1);
        Assert.True(_grace.IsActive);

        Advance(1.1); // it has landed: the engine has nothing more to announce
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, maxHoldSeconds: 5);
        Assert.False(_grace.IsActive);
        Assert.Equal("standing clear", _grace.EndedBy);
    }

    /// <summary>One that lands after the cap is not waited for: the hold would end before it, for nothing.</summary>
    [Theory]
    [InlineData(2.9, true)]   // 2s in, lands at 4.9s of a 5s cap
    [InlineData(3.1, false)]  // lands at 5.1s
    [InlineData(30d, false)]
    public void OnlyARaidwideThatLandsBeforeTheCapHolds(double secondsUntilRaidwide, bool stillHeld)
    {
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, maxHoldSeconds: 5);
        Advance(2);
        _grace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: true, Floor, maxHoldSeconds: 5, secondsUntilRaidwide);

        Assert.Equal(stillHeld, _grace.IsActive);
    }

    /// <summary>
    /// Transcendent is status 418 (XIVAPI and BossMod's status enums). 2656 is a boss Stun and 3581 is
    /// P12S's Umbralstrong Soul.
    /// </summary>
    [Fact]
    public void TheRaiseMarkerIsTranscendent()
    {
        Assert.Equal([418u], FFXIVConstants.PostReviveInvulnerabilityStatusIds);

        // Downtime while the hold waits is explained downtime.
        Assert.Contains(418u, FFXIVConstants.IncapacitationStatusIds);

        // 2656 is a Stun: it stops the character acting, but there is no immunity to protect. 3581 is neither.
        Assert.Contains(2656u, FFXIVConstants.IncapacitationStatusIds);
        Assert.DoesNotContain(3581u, FFXIVConstants.IncapacitationStatusIds);
    }
}

/// <summary>
/// The production entry point is a static, so this only touches the one path that cannot leave a hold
/// armed for the test classes running alongside it. The behaviour is covered on an owned
/// <see cref="ReviveGraceTracker"/> in <see cref="ReviveGraceTests"/>.
/// </summary>
public sealed class ReviveGraceStaticTests
{
    [Fact]
    public void TheStaticEntryPointDelegatesAndHoldsNothingWhenDisabled()
    {
        ReviveGrace.NoteFrame(postReviveInvulnerable: true, clearOfDanger: false, minHoldSeconds: 2d, maxHoldSeconds: 0d);

        Assert.False(ReviveGrace.IsActive);
        Assert.Equal(0d, ReviveGrace.RemainingSeconds);
    }
}

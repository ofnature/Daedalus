using System;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>
/// A target change no Daedalus writer registered is manual, and movement holds. Static state: tests run
/// serialized in one collection and reset around each.
/// </summary>
[Collection("ManualControlGraceState")]
public class ManualControlGraceTests : IDisposable
{
    private DateTime _now = new(2026, 7, 30, 12, 0, 0, DateTimeKind.Utc);

    public ManualControlGraceTests()
    {
        ManualControlGrace.Reset();
        ManualControlGrace.UtcNow = () => _now;
    }

    public void Dispose() => ManualControlGrace.Reset();

    private void Advance(double seconds) => _now = _now.AddSeconds(seconds);

    [Fact]
    public void UnregisteredTargetChange_ArmsGrace()
    {
        ManualControlGrace.NoteFrame(0);
        ManualControlGrace.NoteFrame(1234); // user clicked something

        Assert.True(ManualControlGrace.IsActive);
    }

    [Fact]
    public void OwnWrite_DoesNotArmGrace()
    {
        ManualControlGrace.NoteFrame(0);
        ManualControlGrace.RecordOwnWrite(1234);
        ManualControlGrace.NoteFrame(1234); // our own retarget landing

        Assert.False(ManualControlGrace.IsActive);
    }

    [Fact]
    public void ClearingTarget_DoesNotArmGrace()
    {
        ManualControlGrace.RecordOwnWrite(1234);
        ManualControlGrace.NoteFrame(1234);
        ManualControlGrace.NoteFrame(0); // escape / target died — never freeze movement for this

        Assert.False(ManualControlGrace.IsActive);
    }

    [Fact]
    public void Grace_ExpiresAfterWindow()
    {
        ManualControlGrace.NoteFrame(1234);
        Assert.True(ManualControlGrace.IsActive);

        Advance(ManualControlGrace.GraceSeconds + 0.1);
        Assert.False(ManualControlGrace.IsActive);
    }

    [Fact]
    public void ExternallyRegisteredWrite_DoesNotArmGrace()
    {
        // Another plugin cannot call RecordOwnWrite, so it registers through Daedalus.Targeting.RecordExternalWrite.
        ManualControlGrace.NoteFrame(0);
        ManualControlGrace.RecordOwnWrite(4321); // arrives over IPC from the driving plugin
        ManualControlGrace.NoteFrame(4321);

        Assert.False(ManualControlGrace.IsActive);
    }

    [Fact]
    public void ExternalWriteClaimedTooEarly_StillReadsAsManual()
    {
        // Attribution is short-lived, so a click that lands after a claimed write still counts as manual.
        ManualControlGrace.RecordOwnWrite(4321);
        Advance(1.5);
        ManualControlGrace.NoteFrame(4321);

        Assert.True(ManualControlGrace.IsActive);
    }

    [Fact]
    public void StaleOwnWrite_NoLongerAttributes()
    {
        ManualControlGrace.RecordOwnWrite(1234);
        ManualControlGrace.NoteFrame(1234);
        ManualControlGrace.NoteFrame(0);
        Advance(5.0);
        ManualControlGrace.NoteFrame(1234); // user re-clicked the same mob

        Assert.True(ManualControlGrace.IsActive);
    }
}

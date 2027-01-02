using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Moq;
using Daedalus;
using Daedalus.Config;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Positional.Navigation;
using Daedalus.Timeline;
using Xunit;

namespace Daedalus.Tests.Rotation.Common.Helpers;

public sealed class CastSpotSafetyGateTests
{
    private static readonly Vector3 Here = new(10f, 0f, 20f);

    private static Mock<IRotationContext> Context(bool enableGate = true, bool enablePredictions = true)
    {
        var config = new Configuration();
        config.Timeline.EnableMechanicAwareCasting = enableGate;
        config.Timeline.EnableTimelinePredictions = enablePredictions;

        var player = new Mock<IPlayerCharacter>();
        player.SetupGet(p => p.Position).Returns(Here);

        var ctx = new Mock<IRotationContext>();
        ctx.SetupGet(c => c.Configuration).Returns(config);
        ctx.SetupGet(c => c.IsMoving).Returns(false);
        ctx.SetupGet(c => c.Player).Returns(player.Object);
        ctx.SetupGet(c => c.TimelineService).Returns((ITimelineService?)null);
        return ctx;
    }

    [Fact]
    public void UnsafeSpot_HoldsTheCast()
    {
        Func<Vector3, float, bool> engine = (_, _) => false;
        Assert.True(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine));
    }

    [Fact]
    public void SafeSpot_CastsOn()
    {
        Func<Vector3, float, bool> engine = (_, _) => true;
        Assert.False(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine));
    }

    [Fact]
    public void InstantCast_NeverAsks()
    {
        var asked = false;
        Func<Vector3, float, bool> engine = (_, _) => { asked = true; return false; };

        Assert.False(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 0f, engine));
        Assert.False(asked);
    }

    // The window is the cast time plus slack.
    [Fact]
    public void TheWindowCoversTheWholeCast()
    {
        float? asked = null;
        Func<Vector3, float, bool> engine = (_, window) => { asked = window; return true; };

        MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine);

        Assert.NotNull(asked);
        Assert.True(asked > 3f, $"asked about {asked}s for a 3s cast — the slack is missing");
    }

    [Fact]
    public void TheSpotAskedAbout_IsWhereTheCasterStands()
    {
        Vector3? asked = null;
        Func<Vector3, float, bool> engine = (pos, _) => { asked = pos; return true; };

        MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine);

        Assert.Equal(Here, asked);
    }

    // EnableTimelinePredictions covers only our own timeline data, not the engine's spot check.
    [Fact]
    public void TimelinePredictionsOff_StillRespectsTheEngine()
    {
        Func<Vector3, float, bool> engine = (_, _) => false;
        Assert.True(MechanicCastGate.ShouldBlockWith(Context(enablePredictions: false).Object, castTime: 3f, engine));
    }

    [Fact]
    public void MechanicAwareCastingOff_DoesNotAsk()
    {
        var asked = false;
        Func<Vector3, float, bool> engine = (_, _) => { asked = true; return false; };

        Assert.False(MechanicCastGate.ShouldBlockWith(Context(enableGate: false).Object, castTime: 3f, engine));
        Assert.False(asked);
    }

    [Fact]
    public void NoEngine_CastsOn()
    {
        Assert.False(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, safety: null));
    }

    [Fact]
    public void EngineThatThrows_CastsOn()
    {
        Func<Vector3, float, bool> engine = (_, _) => throw new InvalidOperationException("IPC gone");
        Assert.False(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine));
    }

    [Fact]
    public void TheHoldSaysWhy()
    {
        Func<Vector3, float, bool> engine = (_, _) => false;
        Assert.Contains("spot", MechanicCastGate.FormatBlockedStateWith(Context().Object, castTime: 3f, engine));
    }

    private static Mock<IBossModSafetyService> Engine(PositionSafety verdict)
    {
        var m = new Mock<IBossModSafetyService>();
        m.SetupGet(x => x.IsAvailable).Returns(true);
        m.Setup(x => x.QueryPositionSafety(It.IsAny<Vector3>(), It.IsAny<float>())).Returns(verdict);
        return m;
    }

    // Under Minerva the check maps onto MaxCastTime.
    [Theory]
    [InlineData(PositionSafety.Unsafe)]
    [InlineData(PositionSafety.Imminent)]
    public void MinervaSelected_MinervaDecides(PositionSafety minervaSays)
    {
        var router = new BossHandlingRouter(
            Engine(PositionSafety.Safe).Object, Engine(minervaSays).Object, () => BossHandling.Minerva);
        Func<Vector3, float, bool> engine = (pos, window) =>
            router.QueryPositionSafety(pos, window) == PositionSafety.Safe;

        Assert.True(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine));
    }

    [Fact]
    public void BossModSelected_BossModDecides()
    {
        var router = new BossHandlingRouter(
            Engine(PositionSafety.Unsafe).Object, Engine(PositionSafety.Safe).Object, () => BossHandling.BossMod);
        Func<Vector3, float, bool> engine = (pos, window) =>
            router.QueryPositionSafety(pos, window) == PositionSafety.Safe;

        Assert.True(MechanicCastGate.ShouldBlockWith(Context().Object, castTime: 3f, engine));
    }
}

/// <summary>
/// <see cref="MechanicCastGate.CastSpotSafety"/> is process-wide and seen by tests running in parallel,
/// so this only installs an engine that answers "safe".
/// </summary>
public sealed class CastSpotSafetyStaticHookTests : IDisposable
{
    public void Dispose() => MechanicCastGate.CastSpotSafety = null;

    [Fact]
    public void ThePublicEntryPointAsksTheWiredEngine()
    {
        Vector3? asked = null;
        MechanicCastGate.CastSpotSafety = (pos, _) => { asked = pos; return true; };

        var config = new Configuration();
        config.Timeline.EnableMechanicAwareCasting = true;
        config.Timeline.EnableTimelinePredictions = false;

        var where = new Vector3(1f, 2f, 3f);
        var player = new Mock<IPlayerCharacter>();
        player.SetupGet(p => p.Position).Returns(where);

        var ctx = new Mock<IRotationContext>();
        ctx.SetupGet(c => c.Configuration).Returns(config);
        ctx.SetupGet(c => c.IsMoving).Returns(false);
        ctx.SetupGet(c => c.Player).Returns(player.Object);
        ctx.SetupGet(c => c.TimelineService).Returns((ITimelineService?)null);

        Assert.False(MechanicCastGate.ShouldBlock(ctx.Object, castTime: 3f));
        Assert.Equal(where, asked);
    }
}

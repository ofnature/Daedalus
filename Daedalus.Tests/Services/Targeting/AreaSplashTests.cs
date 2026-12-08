using System.Numerics;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>
/// The area an attack hits besides its target. Caster at the origin, target 10 yalms away along +X, unless
/// a test says otherwise.
/// </summary>
public sealed class AreaSplashTests
{
    private static readonly Vector3 Caster = Vector3.Zero;
    private static readonly Vector3 Target = new(10f, 0f, 0f);

    private static Vector3 At(float x, float z) => new(x, 0f, z);

    // ── reading the game's Action sheet ─────────────────────────────────────

    [Theory]
    [InlineData((byte)2, AreaSplashKind.Circle)]
    [InlineData((byte)5, AreaSplashKind.Circle)]
    [InlineData((byte)3, AreaSplashKind.Cone)]
    [InlineData((byte)13, AreaSplashKind.Cone)]
    [InlineData((byte)4, AreaSplashKind.Line)]
    [InlineData((byte)12, AreaSplashKind.Line)]
    public void ASheetRowWithAnAreaIsRead(byte castType, AreaSplashKind expected)
    {
        var splash = AreaSplash.FromSheet(castType, effectRange: 5f, xAxisModifier: 0f);

        Assert.Equal(expected, splash.Kind);
        Assert.Equal(5f, splash.Range);
    }

    [Theory]
    [InlineData((byte)1, 0f)]   // single target
    [InlineData((byte)1, 5f)]   // single target with a stray range value
    [InlineData((byte)2, 0f)]   // an "area" with no size
    [InlineData((byte)99, 5f)]  // a shape this does not know
    public void ASingleTargetOrUnknownRowHasNoArea(byte castType, float effectRange)
        => Assert.Equal(AreaSplashKind.None, AreaSplash.FromSheet(castType, effectRange, 0f).Kind);

    [Fact]
    public void ALineTakesItsWidthFromTheSheet_OrTheDefault()
    {
        Assert.Equal(6f, AreaSplash.FromSheet(4, 25f, 6f).Width);
        Assert.Equal(AreaSplash.DefaultLineWidth, AreaSplash.FromSheet(4, 25f, 0f).Width);
    }

    // ── circle around the target (Hammer Stamp, Phlegma, Ruin IV) ───────────

    [Fact]
    public void ACircleReachesAMobBesideTheTarget()
        => Assert.True(AreaSplash.Circle(5f).Reaches(Caster, Target, At(10f, 4f), mobHitbox: 0f));

    [Fact]
    public void ACircleDoesNotReachAMobFurtherOff()
        => Assert.False(AreaSplash.Circle(5f).Reaches(Caster, Target, At(10f, 7f), mobHitbox: 0f));

    /// <summary>The game measures to the edge of the hitbox: a big mob is hit from further away.</summary>
    [Fact]
    public void ACircleReachesTheEdgeOfABigMobsHitbox()
        => Assert.True(AreaSplash.Circle(5f).Reaches(Caster, Target, At(10f, 7f), mobHitbox: 2.5f));

    /// <summary>A circle is centred on the target, not the caster: a mob at the caster's feet is safe.</summary>
    [Fact]
    public void ACircleIsMeasuredFromTheTarget_NotTheCaster()
        => Assert.False(AreaSplash.Circle(5f).Reaches(Caster, Target, At(1f, 0f), mobHitbox: 0f));

    /// <summary>Height is ignored: Pyros is all slopes, and the game's areas are flat.</summary>
    [Fact]
    public void HeightDoesNotCount()
        => Assert.True(AreaSplash.Circle(5f).Reaches(Caster, Target, new Vector3(10f, 30f, 4f), mobHitbox: 0f));

    // ── line through the target (Mog of the Ages) ───────────────────────────

    private static readonly AreaSplash Line = new(AreaSplashKind.Line, Range: 25f, Width: 4f);

    /// <summary>The 2026-12-07 case: the mob stood behind the target, and the line ran on through.</summary>
    [Fact]
    public void ALineReachesAMobBehindTheTarget()
        => Assert.True(Line.Reaches(Caster, Target, At(22f, 1f), mobHitbox: 0f));

    [Fact]
    public void ALineDoesNotReachAMobOffToTheSide()
        => Assert.False(Line.Reaches(Caster, Target, At(12f, 5f), mobHitbox: 0f));

    [Fact]
    public void ALineDoesNotReachPastItsLength()
        => Assert.False(Line.Reaches(Caster, Target, At(27f, 0f), mobHitbox: 0f));

    [Fact]
    public void ALineDoesNotReachAMobBehindTheCaster()
        => Assert.False(Line.Reaches(Caster, Target, At(-3f, 0f), mobHitbox: 0f));

    // ── cone from the caster ────────────────────────────────────────────────

    private static readonly AreaSplash Cone = new(AreaSplashKind.Cone, Range: 8f);

    [Fact]
    public void AConeReachesAMobInFront()
        => Assert.True(Cone.Reaches(Caster, Target, At(5f, 2f), mobHitbox: 0f));

    [Fact]
    public void AConeDoesNotReachAMobBehindTheCaster()
        => Assert.False(Cone.Reaches(Caster, Target, At(-5f, 0f), mobHitbox: 0f));

    [Fact]
    public void AConeDoesNotReachPastItsLength()
        => Assert.False(Cone.Reaches(Caster, Target, At(9f, 0f), mobHitbox: 0f));

    /// <summary>Standing on the aim point there is no facing to go by, so the whole ring counts.</summary>
    [Fact]
    public void WithNoDirection_AnythingInReachCounts()
        => Assert.True(Cone.Reaches(Caster, Caster, At(-5f, 0f), mobHitbox: 0f));

    [Fact]
    public void NoAreaReachesNothing()
        => Assert.False(default(AreaSplash).Reaches(Caster, Target, Target, mobHitbox: 5f));
}

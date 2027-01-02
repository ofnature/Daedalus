using System;
using Daedalus.Rotation.PrometheusCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.PrometheusCore.Helpers;

// Trash packs die fast from high HP, which an HP% hold misses; a rolling kill rate catches it.
public class PackTtkEstimatorTests
{
    private static readonly DateTime T0 = new(2026, 7, 1, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Estimate_MeltingPack_ReportsShortTtk()
    {
        // 200k HP left, losing 50k/s: about 4s to live.
        var est = new PackTtkEstimator();
        est.Sample(400_000, T0);
        est.Sample(300_000, T0.AddSeconds(2));
        est.Sample(200_000, T0.AddSeconds(4));

        var ttk = est.EstimateTtkSeconds();
        Assert.NotNull(ttk);
        Assert.InRange(ttk!.Value, 3.5f, 4.5f);
    }

    [Fact]
    public void Estimate_NullWhileSpanTooShort()
    {
        var est = new PackTtkEstimator();
        est.Sample(400_000, T0);
        est.Sample(390_000, T0.AddSeconds(0.5));
        Assert.Null(est.EstimateTtkSeconds());
    }

    [Fact]
    public void Estimate_NullOnFreshPull_WhenHpJumpsUp()
    {
        // A new pack makes total HP rise, a negative kill rate, so no estimate.
        var est = new PackTtkEstimator();
        est.Sample(50_000, T0);
        est.Sample(30_000, T0.AddSeconds(2));
        est.Sample(1_500_000, T0.AddSeconds(4)); // next pack pulled
        Assert.Null(est.EstimateTtkSeconds());
    }

    [Fact]
    public void Estimate_OldSamplesFallOutOfWindow()
    {
        // Only about the last 6s count.
        var est = new PackTtkEstimator();
        est.Sample(2_000_000, T0);                    // dropped (outside window)
        est.Sample(1_000_000, T0.AddSeconds(10));
        est.Sample(950_000, T0.AddSeconds(13));       // 50k over 3s

        var ttk = est.EstimateTtkSeconds();
        Assert.NotNull(ttk);
        Assert.InRange(ttk!.Value, 50f, 65f); // 950k / (50k/3s) is about 57s
    }

    [Fact]
    public void Reset_ClearsSamples()
    {
        var est = new PackTtkEstimator();
        est.Sample(400_000, T0);
        est.Sample(200_000, T0.AddSeconds(3));
        est.Reset();
        Assert.Null(est.EstimateTtkSeconds());
    }
}

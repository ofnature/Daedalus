using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Daedalus.Data;
using Daedalus.Rotation.Phantom;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// Only jobs in DamageBandJobs report a burst hold; for any other job the hold is silent.
public sealed class PhantomDamageBandJobsTests
{
    private static HashSet<PhantomJob> DamageBandJobs()
    {
        var field = typeof(PhantomActionLayer).GetField(
            "DamageBandJobs", BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);
        return (HashSet<PhantomJob>)field!.GetValue(null)!;
    }

    [Theory]
    [InlineData(PhantomJob.PhantomRedMage)]
    [InlineData(PhantomJob.PhantomBlackMage)]
    [InlineData(PhantomJob.PhantomWhiteMage)]
    [InlineData(PhantomJob.PhantomNinja)]
    [InlineData(PhantomJob.PhantomDragoon)]
    [InlineData(PhantomJob.PhantomSummoner)]
    public void NorthHornDamageJobs_AreReported(PhantomJob job)
    {
        Assert.Contains(job, DamageBandJobs());
    }

    [Theory]
    [InlineData(PhantomJob.Berserker)]
    [InlineData(PhantomJob.Cannoneer)]
    [InlineData(PhantomJob.Thief)]
    public void SouthHornDamageJobs_StayReported(PhantomJob job)
    {
        Assert.Contains(job, DamageBandJobs());
    }

    // Drain Touch fires before the hold.
    [Fact]
    public void Necromancer_IsDeliberatelyExcluded()
    {
        Assert.DoesNotContain(PhantomJob.Necromancer, DamageBandJobs());
    }

    // Reads the case labels of PushDamage from the source, so a job added there must be listed too.
    [Fact]
    public void EveryJobWithADamageCase_IsInTheList()
    {
        var source = ReadLayerSource();
        var body = source[source.IndexOf("private void PushDamage", StringComparison.Ordinal)..];
        body = body[..body.IndexOf("private void PushNecromancerDoomNukes", StringComparison.Ordinal)];

        var cases = Regex.Matches(body, @"case PhantomJob\.(\w+):")
            .Select(m => Enum.Parse<PhantomJob>(m.Groups[1].Value))
            .Where(j => j != PhantomJob.Necromancer)
            .Distinct()
            .ToList();

        Assert.NotEmpty(cases);
        var listed = DamageBandJobs();
        foreach (var job in cases)
            Assert.Contains(job, listed);
    }

    private static string ReadLayerSource()
    {
        var dir = AppContext.BaseDirectory;
        for (var i = 0; i < 8 && dir is not null; i++)
        {
            var candidate = System.IO.Path.Combine(dir, "Daedalus", "Rotation", "Phantom", "PhantomActionLayer.cs");
            if (System.IO.File.Exists(candidate))
                return System.IO.File.ReadAllText(candidate);
            dir = System.IO.Directory.GetParent(dir)?.FullName;
        }

        throw new InvalidOperationException("PhantomActionLayer.cs not found from " + AppContext.BaseDirectory);
    }
}

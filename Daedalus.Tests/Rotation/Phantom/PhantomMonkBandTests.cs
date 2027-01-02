using System;
using System.Linq;
using System.Text.RegularExpressions;
using Daedalus.Data;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// Shape checks against the Monk case of PushDamage in PhantomActionLayer.cs.
public sealed class PhantomMonkBandTests
{
    private const uint OccultCounter = 41596;
    private const uint PhantomKick = 41595;

    [Fact]
    public void OccultCounter_IsCatalogued_AsMonkLevelTwo()
    {
        var def = PhantomActions.All.Single(a => a.ActionId == OccultCounter);
        Assert.Equal(PhantomJob.Monk, def.Job);
        Assert.Equal(2, def.RequiredLevel);
    }

    // Occult Counter works only right after a parry, and only GetActionStatus reports that.
    [Fact]
    public void OccultCounter_IsPushed_BehindTheActionManagerParryGate()
    {
        var body = MonkCase();
        Assert.Contains(OccultCounter.ToString(), body);
        Assert.Matches(new Regex(@"GetActionStatusCode\(\s*41596\s*,[^)]*\)\s*==\s*0"), body);
    }

    // The parry window is one attack wide; the Kick is on a 30s cooldown.
    [Fact]
    public void OccultCounter_OutranksTheKick()
    {
        var body = MonkCase();
        var counter = Regex.Match(body, @"41596,\s*job,\s*level,\s*(PrioDamage[^,]*),");
        var kick = Regex.Match(body, @"41595,\s*job,\s*level,\s*(PrioDamage[^,]*),");
        Assert.True(counter.Success && kick.Success, "both Monk actions should be pushed with a damage priority");
        Assert.Equal("PrioDamage", counter.Groups[1].Value.Trim());
        Assert.Equal("PrioDamage + 1", kick.Groups[1].Value.Trim());
    }

    [Fact]
    public void PhantomKick_IsGuarded_BeforeItLeaps()
    {
        var body = MonkCase();
        var guard = body.IndexOf("IsDashSafe(", StringComparison.Ordinal);
        var push = body.IndexOf(PhantomKick.ToString(), StringComparison.Ordinal);
        Assert.True(guard >= 0, "Phantom Kick should consult the dash guard");
        Assert.True(guard < push, "the dash guard has to be checked before the push, not after");
    }

    private static string MonkCase()
    {
        var source = ReadLayerSource();
        var body = source[source.IndexOf("private void PushDamage", StringComparison.Ordinal)..];
        var start = body.IndexOf("case PhantomJob.Monk:", StringComparison.Ordinal);
        Assert.True(start >= 0, "PushDamage should still have a Monk case");
        body = body[start..];
        var end = body.IndexOf("case PhantomJob.", start == 0 ? 1 : "case PhantomJob.Monk:".Length, StringComparison.Ordinal);
        return end >= 0 ? body[..end] : body;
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

using System;
using System.Text.RegularExpressions;
using Xunit;

namespace Daedalus.Tests.Rotation.Phantom;

// Reads the Blue Mage case in PhantomActionLayer.cs; the coordination itself is in PhantomActionCoordinationTests.
public sealed class PhantomMissileCoordinationTests
{
    private const string Missile = "49086";

    [Fact]
    public void Missile_AsksBeforeFiring()
    {
        var body = BlueMageCase();
        Assert.Matches(new Regex(@"IsPhantomActionReservedByOther\([^)]*,\s*49086\s*\)"), body);
    }

    // A reservation taken while deciding would go out on the wire every frame.
    [Fact]
    public void Missile_TellsTheFleetOnDispatch()
    {
        var body = BlueMageCase();
        var push = body.IndexOf("onExtraDispatched", StringComparison.Ordinal);
        Assert.True(push >= 0, "the Missile push should carry an onExtraDispatched callback");
        Assert.Matches(new Regex(@"ReservePhantomAction\([^)]*,\s*49086\s*\)"), body);
    }

    [Fact]
    public void HeldMissile_SaysSo()
    {
        Assert.Contains("_pushHolds.Add(\"Occult Missile", BlueMageCase());
    }

    [Fact]
    public void CriticalEncounterAndFateGate_Survives()
    {
        var body = BlueMageCase();
        Assert.Contains("ShouldMissile(", body);
        Assert.Contains(Missile, body);
    }

    private static string BlueMageCase()
    {
        var source = ReadLayerSource();
        var body = source[source.IndexOf("private void PushDamage", StringComparison.Ordinal)..];
        var start = body.IndexOf("case PhantomJob.PhantomBlueMage:", StringComparison.Ordinal);
        Assert.True(start >= 0, "PushDamage should still have a Phantom Blue Mage case");
        body = body[start..];
        var end = body.IndexOf("case PhantomJob.", "case PhantomJob.PhantomBlueMage:".Length, StringComparison.Ordinal);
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

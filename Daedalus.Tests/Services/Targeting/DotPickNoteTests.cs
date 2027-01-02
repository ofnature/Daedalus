using System.IO;
using Daedalus.Services.Targeting;
using Xunit;

namespace Daedalus.Tests.Services.Targeting;

/// <summary>The DoT pick note names the mob by id, the rule that chose it and what let it through.</summary>
public class DotPickNoteTests
{
    [Fact]
    public void TheLineCarriesTheIdTheRuleAndWhatLetItThrough()
    {
        var line = DotPickNote.Describe("Val Guardian", 0x400012AB, "TankAssist",
            ownCombatFlag: false, isHardTarget: true, itsTarget: "nothing");

        Assert.Equal(
            "DoT on a mob not attacking our side: Val Guardian [400012AB] via TankAssist — "
            + "its combat flag off, my hard target yes, it targets nothing",
            line);
    }

    // A stranger's mob has the flag on and targets someone; an untouched one does neither.
    [Fact]
    public void AStrangersMobIsTellableFromAnUnpulledOne()
    {
        var strangers = DotPickNote.Describe("Geshunpest", 1, "LowestHp", true, false, "a player outside the party");
        var unpulled = DotPickNote.Describe("Geshunpest", 1, "LowestHp", false, false, "nothing");

        Assert.Contains("its combat flag on", strangers);
        Assert.Contains("it targets a player outside the party", strangers);
        Assert.Contains("its combat flag off", unpulled);
        Assert.NotEqual(strangers, unpulled);
    }

    // The spread only takes mobs attacking us.
    [Fact]
    public void BothStrategyPicksAreNoted()
    {
        var source = File.ReadAllText(SourcePath());

        Assert.Contains("NoteDotPick(explicitTarget, \"explicit target\", player)", source);
        Assert.Contains("return NoteDotPick(strategyTarget, strategy.ToString(), player);", source);
    }

    private static string SourcePath()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        return Path.Combine(dir!.FullName, "Daedalus", "Services", "Targeting", "TargetingService.cs");
    }
}

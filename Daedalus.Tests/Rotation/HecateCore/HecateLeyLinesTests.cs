using System.IO;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.HecateCore.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.HecateCore;

/// <summary>Ley Lines is a ground-placed circle (TargetArea) that lasts 20s and has two charges.</summary>
public sealed class HecateLeyLinesTests
{
    [Fact]
    public void LeyLinesIsAGroundPlacedTwentySecondCircle()
    {
        Assert.Equal(ActionTargetType.GroundAoE, BLMActions.LeyLines.TargetType);
        Assert.Equal(20f, BLMActions.LeyLines.AppliedStatusDuration);
        Assert.Equal(3f, BLMActions.LeyLines.Radius);
        Assert.Equal(120f, BLMActions.LeyLines.RecastTime);   // per charge; the action has two
    }

    // Retrace recast is 40s; 3s is Between the Lines' recast.
    [Fact]
    public void RetraceIsAGroundPlacedFortySecondRecast()
    {
        Assert.Equal(ActionTargetType.GroundAoE, BLMActions.Retrace.TargetType);
        Assert.Equal(40f, BLMActions.Retrace.RecastTime);
        Assert.Equal(96, BLMActions.Retrace.MinLevel);
    }

    // Status 737: a circle exists. Status 738: the player stands in it (the haste).
    [Fact]
    public void DrawingTheCircleAndStandingInItAreDifferentStatuses()
    {
        Assert.Equal(737u, BLMActions.StatusIds.LeyLines);
        Assert.Equal(738u, BLMActions.StatusIds.CircleOfPower);
        Assert.NotEqual(BLMActions.StatusIds.LeyLines, BLMActions.StatusIds.CircleOfPower);
    }

    private static bool Retrace(
        bool enabled = true, byte level = 100, bool ready = true, bool hasLeyLines = true,
        bool inCircle = false, float remaining = 15f, bool moving = false, bool movementImminent = false)
        => HecateLeyLineRules.ShouldRetrace(enabled, level, ready, hasLeyLines, inCircle, remaining, moving, movementImminent);

    [Fact]
    public void RetracesWhenTheCircleExistsAndThePlayerIsOutsideIt()
        => Assert.True(Retrace());

    [Fact]
    public void DoesNotRetraceWhileStandingInTheCircle()
        => Assert.False(Retrace(inCircle: true));

    // Retrace cannot be executed without a circle.
    [Fact]
    public void DoesNotRetraceWithNoCircleDrawn()
        => Assert.False(Retrace(hasLeyLines: false));

    [Theory]
    [InlineData(0f, false)]
    [InlineData(2f, false)]
    [InlineData(HecateLeyLineRules.RetraceMinRemainingSeconds - 0.1f, false)]
    [InlineData(HecateLeyLineRules.RetraceMinRemainingSeconds, true)]
    [InlineData(18f, true)]
    public void RetraceNeedsEnoughOfTheCircleLeftToBeWorthIt(float remaining, bool expected)
        => Assert.Equal(expected, Retrace(remaining: remaining));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void DoesNotRetraceIntoMovement(bool moving, bool movementImminent)
        => Assert.False(Retrace(moving: moving, movementImminent: movementImminent));

    [Fact]
    public void RespectsTheLevelGateAndTheToggleAndTheCooldown()
    {
        Assert.False(Retrace(level: 95));      // Retrace is Lv96
        Assert.False(Retrace(enabled: false));
        Assert.False(Retrace(ready: false));
    }

    [Fact]
    public void BothCirclesArePushedThroughTheGroundPath()
    {
        var source = File.ReadAllText(BuffModuleSourcePath());

        Assert.Matches(@"PushGroundTargetedOgcd\(HecateAbilities\.LeyLines,\s*player\.Position", source);
        Assert.Matches(@"PushGroundTargetedOgcd\(HecateAbilities\.Retrace,\s*context\.Player\.Position", source);

        Assert.DoesNotMatch(@"PushOgcd\(HecateAbilities\.(LeyLines|Retrace)\b", source);
    }

    private static string BuffModuleSourcePath()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "Daedalus", "Rotation", "HecateCore", "Modules", "BuffModule.cs");
    }
}

using System.Linq;
using System.Reflection;
using Daedalus.Data;
using Daedalus.Rotation;
using Daedalus.Rotation.Common.Helpers;
using Xunit;

namespace Daedalus.Tests.Rotation.ArtemisCore;

/// <summary>A job reaches the RotationManager only through its [Rotation] attribute, found by reflection.</summary>
public sealed class ArtemisWiringTests
{
    private static RotationAttribute Attribute() =>
        typeof(Artemis).GetCustomAttribute<RotationAttribute>()!;

    [Fact]
    public void ArtemisIsDiscoverableAsTheBeastmasterRotation()
    {
        var attr = Attribute();

        Assert.NotNull(attr);
        Assert.Equal("Artemis", attr.Name);
        Assert.Contains(JobRegistry.Beastmaster, attr.JobIds);
    }

    // Two rotations claiming job 43 would make the winner depend on reflection order.
    [Fact]
    public void OnlyArtemisClaimsBeastmaster()
    {
        var claimants = typeof(Artemis).Assembly
            .GetTypes()
            .Select(t => (t, attr: t.GetCustomAttribute<RotationAttribute>()))
            .Where(x => x.attr != null && x.attr.JobIds.Contains(JobRegistry.Beastmaster))
            .Select(x => x.t.Name)
            .ToList();

        Assert.Equal(["Artemis"], claimants);
    }

    // Declared MeleeDps, but auto-movement is suppressed by LimitedJobContentPolicy.
    [Fact]
    public void BeastmasterIsMeleeButOptsOutOfAutoMovement()
    {
        Assert.Equal(RotationRole.MeleeDps, Attribute().Role);
        Assert.False(LimitedJobContentPolicy.AllowsAutoMovement(JobRegistry.Beastmaster));

        Assert.True(LimitedJobContentPolicy.AllowsAutoMovement(JobRegistry.Samurai));
        Assert.True(LimitedJobContentPolicy.AllowsAutoMovement(JobRegistry.Reaper));

        Assert.False(LimitedJobContentPolicy.AllowsAutoMovement(JobRegistry.BlueMage));
    }

    [Theory]
    [InlineData(44879u, 1)]   // Smash Axe     -> Axeblade Bite
    [InlineData(44883u, 2)]   // Axeblade Bite -> Shieldsplitter
    [InlineData(44885u, 0)]   // Shieldsplitter is the finisher; the chain restarts
    [InlineData(44884u, 0)]   // an instinctual skill is not part of the GCD chain at all
    public void ComboStepFollowsTheAxeChain(uint lastAction, int expected)
        => Assert.Equal(expected, Artemis.ComputeComboStep(lastAction, comboTimer: 10f));

    [Fact]
    public void ComboStepIsZeroOnceTheTimerLapses()
        => Assert.Equal(0, Artemis.ComputeComboStep(44879u, comboTimer: 0f));

    // The icon lookup has an upper job-id bound that must move with every new job.
    [Fact]
    public void BeastmasterHasAJobIcon()
    {
        Assert.Equal(62043u, JobRegistry.GetJobIconId(JobRegistry.Beastmaster));

        Assert.Equal(62042u, JobRegistry.GetJobIconId(JobRegistry.Pictomancer));
        Assert.Equal(0u, JobRegistry.GetJobIconId(JobRegistry.Beastmaster + 1));
        Assert.Equal(0u, JobRegistry.GetJobIconId(0));
    }
}

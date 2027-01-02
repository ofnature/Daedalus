using System.Linq;
using Daedalus.Rotation.AresCore.Abilities;
using Daedalus.Rotation.AresCore.Modules;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Tests.Rotation.AresCore;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.AresCore.Modules;

/// <summary>
/// Bloodwhetting and Raw Intuition use their own <c>BloodwhettingThreshold</c>, not <c>MitigationThreshold</c>, and
/// weave at oGCD priority 2 so damage oGCDs do not starve them at low HP.
/// </summary>
public sealed class AresBloodwhettingThresholdTests
{
    private readonly MitigationModule _module = new();

    private AbilityCandidate? CollectBloodwhetting(
        float hpPercent,
        float bloodwhettingThreshold,
        float mitigationThreshold = 0.70f,
        bool enableBloodwhetting = true,
        bool hasBloodwhetting = false)
    {
        const uint maxHp = 100000;
        var currentHp = (uint)(maxHp * hpPercent);

        var config = AresTestContext.CreateDefaultWarriorConfiguration();
        config.Tank.EnableBloodWhetting = enableBloodwhetting;
        config.Tank.BloodwhettingThreshold = bloodwhettingThreshold;
        config.Tank.MitigationThreshold = mitigationThreshold;

        var scheduler = SchedulerFactory.CreateForTest(config: config);
        var context = AresTestContext.CreateMock(
            config: config,
            level: 100,
            currentHp: currentHp,
            maxHp: maxHp,
            hasBloodwhetting: hasBloodwhetting,
            canExecuteOgcd: true);

        _module.CollectCandidates(context, scheduler, isMoving: false);
        return scheduler.InspectOgcdQueue()
            .Cast<AbilityCandidate?>()
            .FirstOrDefault(c => c!.Value.Behavior == AresAbilities.RawIntuition);
    }

    [Fact]
    public void Fires_WhenHpAtOrBelowDedicatedThreshold()
    {
        Assert.NotNull(CollectBloodwhetting(hpPercent: 0.17f, bloodwhettingThreshold: 0.70f));
    }

    [Fact]
    public void DoesNotFire_WhenHpAboveDedicatedThreshold()
    {
        Assert.Null(CollectBloodwhetting(hpPercent: 0.85f, bloodwhettingThreshold: 0.70f));
    }

    [Fact]
    public void UsesDedicatedThreshold_NotSharedMitigationThreshold()
    {
        // Shared gate 30%, Bloodwhetting's own 80%: at 60% HP it fires.
        Assert.NotNull(CollectBloodwhetting(
            hpPercent: 0.60f, bloodwhettingThreshold: 0.80f, mitigationThreshold: 0.30f));
    }

    [Fact]
    public void DoesNotFire_WhenHpAboveDedicatedThreshold_EvenIfBelowSharedThreshold()
    {
        // Shared gate 90% would allow it, Bloodwhetting's own 40% does not.
        Assert.Null(CollectBloodwhetting(
            hpPercent: 0.60f, bloodwhettingThreshold: 0.40f, mitigationThreshold: 0.90f));
    }

    [Fact]
    public void WeavesAtPriority2_AboveDamageOgcds()
    {
        var candidate = CollectBloodwhetting(hpPercent: 0.17f, bloodwhettingThreshold: 0.70f);
        Assert.NotNull(candidate);
        Assert.Equal(2, candidate!.Value.Priority);
    }

    [Fact]
    public void DoesNotFire_WhenDisabled()
    {
        Assert.Null(CollectBloodwhetting(
            hpPercent: 0.17f, bloodwhettingThreshold: 0.70f, enableBloodwhetting: false));
    }

    [Fact]
    public void DoesNotFire_WhenBloodwhettingAlreadyActive()
    {
        Assert.Null(CollectBloodwhetting(
            hpPercent: 0.17f, bloodwhettingThreshold: 0.70f, hasBloodwhetting: true));
    }
}

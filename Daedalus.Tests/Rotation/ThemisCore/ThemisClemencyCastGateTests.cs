using Daedalus.Rotation.ThemisCore.Abilities;
using Daedalus.Rotation.ThemisCore.Modules;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ThemisCore;

/// <summary>Clemency is a 1.5s hard cast, so it goes through MechanicCastGate.</summary>
public sealed class ThemisClemencyCastGateTests
{
    private readonly MitigationModule _module = new();

    private static Configuration ClemencyEnabledConfig()
    {
        var config = ThemisTestContext.CreateDefaultPaladinConfiguration();
        config.Tank.EnableClemency = true; // off by default
        return config;
    }

    [Fact]
    public void Clemency_Held_WhileMoving()
    {
        var actionService = MockBuilders.CreateMockActionService();
        var config = ClemencyEnabledConfig();
        var scheduler = SchedulerFactory.CreateForTest(config: config, actionService: actionService);
        // Self at 20% HP, below the 30% Clemency threshold.
        var context = ThemisTestContext.Create(
            config: config, actionService: actionService, currentHp: 10000, maxHp: 50000, isMoving: true);

        _module.CollectCandidates(context, scheduler, isMoving: true);

        Assert.DoesNotContain(scheduler.InspectGcdQueue(), c => c.Behavior == ThemisAbilities.Clemency);
    }

    [Fact]
    public void Clemency_Fires_WhenPlanted()
    {
        var actionService = MockBuilders.CreateMockActionService();
        var config = ClemencyEnabledConfig();
        var scheduler = SchedulerFactory.CreateForTest(config: config, actionService: actionService);
        var context = ThemisTestContext.Create(
            config: config, actionService: actionService, currentHp: 10000, maxHp: 50000, isMoving: false);

        _module.CollectCandidates(context, scheduler, isMoving: false);

        Assert.Contains(scheduler.InspectGcdQueue(), c => c.Behavior == ThemisAbilities.Clemency);
    }
}

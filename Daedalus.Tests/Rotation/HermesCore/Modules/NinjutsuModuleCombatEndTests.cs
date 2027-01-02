using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Data;
using Daedalus.Rotation.HermesCore.Helpers;
using Daedalus.Rotation.HermesCore.Modules;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.HermesCore.Modules;

// A sequence is active as soon as an aim is picked, so leaving combat must clear it even with no
// mudra pressed; otherwise a re-pull inside MudraHelper's 7s window resumes the stale aim.
[Collection("HermesMudraStaticState")] // HermesNinjutsuMudraExecutor holds per-frame statics
public class NinjutsuModuleCombatEndTests
{
    private static Daedalus.Rotation.HermesCore.Context.IHermesContext OutOfCombat(MudraHelper helper)
    {
        var enemy = new Mock<IBattleNpc>();
        enemy.Setup(x => x.GameObjectId).Returns(99999UL);

        var targeting = MockBuilders.CreateMockTargetingService();
        targeting.Setup(x => x.FindEnemy(
                It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(enemy.Object);
        MockBuilders.SetupEnemyPackCount(targeting, aoeRange: 1);

        return HermesTestContext.Create(
            actionService: MockBuilders.CreateMockActionService(),
            targetingService: targeting,
            mudraHelper: helper,
            canExecuteGcd: true,
            inCombat: false);
    }

    [Fact]
    public void CombatEnds_WithAimButNoMudraPressed_ClearsTheSequence()
    {
        var helper = new MudraHelper();
        helper.StartSequence(NINActions.NinjutsuType.Katon);        Assert.True(helper.IsSequenceActive);
        Assert.Equal(0, helper.MudraCount);

        new NinjutsuModule().CollectCandidates(
            OutOfCombat(helper), SchedulerFactory.CreateForTest(), isMoving: false);

        Assert.False(helper.IsSequenceActive);
        Assert.Equal(NINActions.NinjutsuType.None, helper.TargetNinjutsu);
    }

    // Nothing reached the game, so the abort cooldown would only delay the next pull's ninjutsu.
    [Fact]
    public void CombatEnds_WithNoMudraPressed_DoesNotArmTheAbortCooldown()
    {
        var helper = new MudraHelper();
        helper.StartSequence(NINActions.NinjutsuType.Katon);
        var context = OutOfCombat(helper);

        new NinjutsuModule().CollectCandidates(context, SchedulerFactory.CreateForTest(), isMoving: false);

        Assert.Equal(0, context.Debug.NinjutsuAbortCooldownFrames);
    }

    // A half-pressed sequence registered signs with the game, so it keeps the cooldown.
    [Fact]
    public void CombatEnds_WithMudraAlreadyPressed_ClearsAndKeepsTheCooldown()
    {
        var helper = new MudraHelper();
        helper.StartSequence(NINActions.NinjutsuType.Suiton);
        helper.NotifyMudraPressed();
        Assert.Equal(1, helper.MudraCount);

        var context = OutOfCombat(helper);
        new NinjutsuModule().CollectCandidates(context, SchedulerFactory.CreateForTest(), isMoving: false);

        Assert.False(helper.IsSequenceActive);
        Assert.True(context.Debug.NinjutsuAbortCooldownFrames > 0);
    }

    [Fact]
    public void CombatEnds_WithNoSequence_IsANoOp()
    {
        var helper = new MudraHelper();
        var context = OutOfCombat(helper);

        new NinjutsuModule().CollectCandidates(context, SchedulerFactory.CreateForTest(), isMoving: false);

        Assert.False(helper.IsSequenceActive);
        Assert.Equal(0, context.Debug.NinjutsuAbortCooldownFrames);
        Assert.Equal("Not in combat", context.Debug.NinjutsuState);
    }

    [Fact]
    public void StaleAoeAim_DoesNotSurviveIntoTheNextPull()
    {
        var helper = new MudraHelper();
        helper.StartSequence(NINActions.NinjutsuType.Katon);

        new NinjutsuModule().CollectCandidates(
            OutOfCombat(helper), SchedulerFactory.CreateForTest(), isMoving: false);

        Assert.NotEqual(NINActions.NinjutsuType.Katon, helper.TargetNinjutsu);
    }
}

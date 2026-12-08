using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common;
using Daedalus.Rotation.Common.Scheduling;
using Daedalus.Services.Action;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Xunit;

namespace Daedalus.Tests.Rotation.Common.Scheduling;

/// <summary>
/// The dispatch gate that keeps a splashing attack off a mob in no fight at all. Eureka Pyros, 2026-12-07:
/// Hammer Stamp, Mog of the Ages and Phlegma never ask how many enemies there are, so the enemy-count guard
/// never saw them, and each brought a fresh mob onto its caster.
/// </summary>
public sealed class RotationSchedulerSplashGateTests
{
    private const ulong TargetId = 5001UL;
    private const uint SplashActionId = 9501;
    private const uint SingleActionId = 9502;
    private static readonly Vector3 TargetPosition = new(2f, 0f, 0f);
    private static readonly AreaSplash FiveYalmCircle = AreaSplash.Circle(5f);

    private sealed class Rig
    {
        public Mock<IActionService> ActionService { get; } = MockBuilders.CreateMockActionService();
        public Mock<ITargetingService> Targeting { get; } = new();
        public Configuration Config { get; } = new();
        public IRotationContext Context { get; }
        public RotationScheduler Scheduler { get; }

        public Rig(bool guardOn, bool idleMobInTheSplash)
        {
            Config.Targeting.AvoidSplashOnIdleEnemies = guardOn;

            ActionService.Setup(x => x.CanExecuteActionId(It.IsAny<uint>())).Returns(true);
            ActionService.Setup(x => x.IsActionLearned(It.IsAny<uint>())).Returns(true);
            ActionService.Setup(x => x.GcdRemaining).Returns(0f);
            ActionService.Setup(x => x.GetAdjustedActionId(It.IsAny<uint>())).Returns<uint>(id => id);
            ActionService.Setup(x => x.ExecuteGcd(It.IsAny<ActionDefinition>(), It.IsAny<ulong>())).Returns(true);
            ActionService.Setup(x => x.GetSplashShape(SplashActionId)).Returns(FiveYalmCircle);
            ActionService.Setup(x => x.GetSplashShape(SingleActionId)).Returns(default(AreaSplash));

            // The targeting service answers for the area it is asked about; a single-target action has none.
            Targeting.Setup(x => x.SplashWouldPullIdleEnemy(
                    It.Is<AreaSplash>(s => s.Kind != AreaSplashKind.None),
                    It.IsAny<Vector3>(), It.IsAny<ulong>(), It.IsAny<IPlayerCharacter>()))
                .Returns(idleMobInTheSplash);

            var player = new Mock<IPlayerCharacter>();
            player.Setup(p => p.Level).Returns((byte)100);
            player.Setup(p => p.Position).Returns(Vector3.Zero);

            var target = new Mock<IGameObject>();
            target.Setup(t => t.Position).Returns(TargetPosition);
            var objectTable = new Mock<IObjectTable>();
            objectTable.Setup(t => t.SearchById(TargetId)).Returns(target.Object);

            var ctx = new Mock<IRotationContext>();
            ctx.Setup(c => c.Player).Returns(player.Object);
            ctx.Setup(c => c.Configuration).Returns(Config);
            ctx.Setup(c => c.ObjectTable).Returns(objectTable.Object);
            ctx.Setup(c => c.TargetingService).Returns(Targeting.Object);
            Context = ctx.Object;

            Scheduler = new RotationScheduler(ActionService.Object, new Mock<IJobGauges>().Object, Config);
        }

        public SchedulerDispatchResult PushSplashThenSingleAndDispatch()
        {
            Scheduler.PushGcd(TestBehaviors.InstantGcd(SplashActionId), TargetId, priority: 1);
            Scheduler.PushGcd(TestBehaviors.InstantGcd(SingleActionId), TargetId, priority: 2);
            return Scheduler.DispatchGcd(Context);
        }
    }

    /// <summary>The splash is passed over and the single-target attack behind it goes out instead.</summary>
    [Fact]
    public void ASplashThatWouldHitAnIdleMob_IsHeld_AndTheNextAttackFires()
    {
        var rig = new Rig(guardOn: true, idleMobInTheSplash: true);

        var result = rig.PushSplashThenSingleAndDispatch();

        Assert.True(result.Dispatched);
        Assert.Equal(SingleActionId, result.Winner!.Action.ActionId);
        Assert.Contains(result.GateFailReasons, r => r.Contains("Splash would pull an idle mob"));
    }

    [Fact]
    public void ASplashWithNoIdleMobInIt_Fires()
    {
        var rig = new Rig(guardOn: true, idleMobInTheSplash: false);

        var result = rig.PushSplashThenSingleAndDispatch();

        Assert.True(result.Dispatched);
        Assert.Equal(SplashActionId, result.Winner!.Action.ActionId);
    }

    /// <summary>Off by default: mob farming wants the extra pull, and nothing is even asked.</summary>
    [Fact]
    public void WithTheSettingOff_TheSplashFires_AndNothingIsScanned()
    {
        var rig = new Rig(guardOn: false, idleMobInTheSplash: true);

        var result = rig.PushSplashThenSingleAndDispatch();

        Assert.Equal(SplashActionId, result.Winner!.Action.ActionId);
        rig.Targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            It.IsAny<AreaSplash>(), It.IsAny<Vector3>(), It.IsAny<ulong>(), It.IsAny<IPlayerCharacter>()), Times.Never);
    }

    /// <summary>The area is asked about where the TARGET stands, and the target itself is named so it never counts.</summary>
    [Fact]
    public void TheQuestionIsAskedAtTheTargetsPosition_NamingTheTarget()
    {
        var rig = new Rig(guardOn: true, idleMobInTheSplash: false);

        rig.PushSplashThenSingleAndDispatch();

        rig.Targeting.Verify(x => x.SplashWouldPullIdleEnemy(
            FiveYalmCircle, TargetPosition, TargetId, It.IsAny<IPlayerCharacter>()), Times.Once);
    }

    /// <summary>
    /// The shape is read for the action the button currently fires (Living Muse is Pom Muse, Astral Flow is
    /// Deathflare), not for the button.
    /// </summary>
    [Fact]
    public void TheShapeIsReadForTheAdjustedAction()
    {
        var rig = new Rig(guardOn: true, idleMobInTheSplash: true);
        rig.ActionService.Setup(x => x.GetAdjustedActionId(SingleActionId)).Returns(SplashActionId);

        rig.Scheduler.PushGcd(TestBehaviors.InstantGcd(SingleActionId), TargetId, priority: 1);
        var result = rig.Scheduler.DispatchGcd(rig.Context);

        Assert.False(result.Dispatched);
        Assert.Contains(result.GateFailReasons, r => r.Contains("Splash would pull an idle mob"));
    }

    /// <summary>A self-targeted or ground-targeted candidate (TargetId 0) is not this gate's business.</summary>
    [Fact]
    public void ACandidateWithNoTarget_IsNotGated()
    {
        var rig = new Rig(guardOn: true, idleMobInTheSplash: true);

        rig.Scheduler.PushGcd(TestBehaviors.InstantGcd(SplashActionId), targetId: 0, priority: 1);
        var result = rig.Scheduler.DispatchGcd(rig.Context);

        Assert.True(result.Dispatched);
    }
}

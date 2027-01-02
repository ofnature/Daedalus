using System;
using System.Linq;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Moq;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.ProteusCore.Abilities;
using Daedalus.Rotation.ProteusCore.Context;
using Daedalus.Rotation.ProteusCore.Modules;
using Daedalus.Services.Blu;
using Daedalus.Services.Targeting;
using Daedalus.Tests.Mocks;
using Daedalus.Tests.Rotation.Common.Scheduling;
using Xunit;

namespace Daedalus.Tests.Rotation.ProteusCore;

// BluCoordinationState is static: this class is in the serialized BLU collection and resets it around every test.
[Collection("BluStaticState")]
public class ProteusV3CoordinationTests : IDisposable
{
    public ProteusV3CoordinationTests()
    {
        BluCoordinationState.Reset();
        BluFleetStingCommand.Clear();
    }

    public void Dispose()
    {
        BluCoordinationState.Reset();
        BluCoordinationState.SignalBurstReady = null;
        BluFleetStingCommand.Clear();
    }

    private static void Coordinate(
        bool bleed = true, bool mortalFlame = true, bool breath = true,
        bool gobskin = true, bool cactguard = true, int staggerDelay = 0, char group = 'A',
        bool freezeLead = true, bool shatterOwner = true)
        => BluCoordinationState.Apply(new BluCoordinationSnapshot(
            CoordinationActive: true,
            IsBleedOwner: bleed,
            IsMortalFlameOwner: mortalFlame,
            IsBreathOfMagicOwner: breath,
            IsGobskinOwner: gobskin,
            IsCactguardOwner: cactguard,
            StaggerGroup: group,
            MoonFluteStaggerDelaySeconds: staggerDelay,
            Summary: "test",
            IsFreezeLead: freezeLead,
            IsShatterOwner: shatterOwner));

    [Fact]
    public void NonOwner_SkipsMortalFlame_OwnerDotStillFlows()
    {
        var h = new Harness();
        Coordinate(mortalFlame: false); // another BLU owns Mortal Flame; we still own Breath of Magic

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.MortalFlame);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.BreathOfMagic);
    }

    [Fact]
    public void NonOwner_SkipsBreathOfMagic_OwnerDotStillFlows()
    {
        var h = new Harness();
        Coordinate(breath: false);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        Assert.DoesNotContain(gcd, c => c.Behavior == ProteusAbilities.BreathOfMagic);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.MortalFlame);
    }

    [Fact]
    public void NonOwner_NeverCastsBleedFamily()
    {
        // Bleeding (1714) is shared, so a second BLU's Song of Torment overwrites the owner's snapshot.
        var h = new Harness();
        h.Targeting.Setup(x => x.FindEnemyNeedingDot(
                It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(h.Enemy.Object); // the solo path would refresh here
        Coordinate(bleed: false);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.SongOfTorment);
    }

    [Fact]
    public void BleedOwner_RefreshesWithBristleSnapshot()
    {
        var h = new Harness();
        // Only the bleed needs work this frame.
        Coordinate(bleed: true, mortalFlame: false, breath: false);
        h.Targeting.Setup(x => x.FindEnemyNeedingDot(
                It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(h.Enemy.Object);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        var gcd = h.Scheduler.InspectGcdQueue();
        var bristle = gcd.FirstOrDefault(c => c.Behavior == ProteusAbilities.Bristle);
        var sot = gcd.FirstOrDefault(c => c.Behavior == ProteusAbilities.SongOfTorment);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.Bristle);
        Assert.Contains(gcd, c => c.Behavior == ProteusAbilities.SongOfTorment);
        Assert.True(bristle!.Priority < sot!.Priority, "Bristle must snapshot before the bleed");
    }

    [Fact]
    public void SoloDefault_SongOfTorment_PlainRefreshUnchanged()
    {
        // With coordination inactive the bleed refreshes without Bristle.
        var h = new Harness();
        h.Targeting.Setup(x => x.FindEnemyNeedingDot(
                It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(h.Enemy.Object);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.SongOfTorment);
    }

    private static Harness FluteReadyHarness()
    {
        var h = new Harness();
        h.Config.BlueMage.EnableMoonFlute = true;
        h.ActionService.Setup(x => x.GetCurrentCharges(BLUActions.Surpanakha.ActionId)).Returns(4u);
        return h;
    }

    [Fact]
    public void SyncedFlute_WaitsForBurstSignal_AndAnnouncesReadiness()
    {
        var h = FluteReadyHarness();
        Coordinate();
        var readySignals = 0;
        BluCoordinationState.SignalBurstReady = () => readySignals++;

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
        Assert.Equal(1, readySignals); // throttled
        Assert.Contains("waiting for party burst signal", h.Context.Debug.DamageState);
    }

    [Fact]
    public void SyncedFlute_FiresOnBurstSignal()
    {
        var h = FluteReadyHarness();
        Coordinate();
        var now = DateTime.UtcNow;
        h.Damage.UtcNow = () => now;
        BluCoordinationState.NotifyBurstFire(now);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void SyncedFlute_GroupB_Waits30sAfterSignal_ThenFires()
    {
        var h = FluteReadyHarness();
        Coordinate(staggerDelay: BluCoordinationCalculator.StaggerDelaySeconds, group: 'B');
        var signal = DateTime.UtcNow;
        BluCoordinationState.NotifyBurstFire(signal);

        var now = signal.AddSeconds(5);
        h.Damage.UtcNow = () => now;
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
        Assert.Contains("staggered start", h.Context.Debug.DamageState);

        now = signal.AddSeconds(31);
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void SyncedFlute_StaleSignal_NeverFires()
    {
        // A signal older than the stagger delay plus grace starts no window.
        var h = FluteReadyHarness();
        Coordinate();
        var signal = DateTime.UtcNow;
        BluCoordinationState.NotifyBurstFire(signal);
        h.Damage.UtcNow = () => signal.AddSeconds(60);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void SyncDisabled_FluteFiresSolo_EvenWithCoordination()
    {
        var h = FluteReadyHarness();
        h.Config.BlueMage.SyncMoonFluteWithParty = false;
        Coordinate();

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.MoonFlute);
    }

    [Fact]
    public void Gobskin_NonOwner_Suppressed_OwnerPushes()
    {
        var nonOwner = new Harness(role: BluRole.Healer);
        Mock.Get(nonOwner.Context).Setup(x => x.PartyHealthMetrics).Returns((0.6f, 0.5f, 2));
        Coordinate(gobskin: false);
        nonOwner.Healing.CollectCandidates(nonOwner.Context, nonOwner.Scheduler, isMoving: false);
        Assert.DoesNotContain(nonOwner.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Gobskin);
        Assert.Equal("Gobskin: another BLU owns the barrier", nonOwner.Context.Debug.HealingState);

        var owner = new Harness(role: BluRole.Healer);
        Mock.Get(owner.Context).Setup(x => x.PartyHealthMetrics).Returns((0.6f, 0.5f, 2));
        Coordinate(gobskin: true);
        owner.Healing.CollectCandidates(owner.Context, owner.Scheduler, isMoving: false);
        Assert.Contains(owner.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Gobskin);
    }

    [Fact]
    public void Cactguard_NoBusterForecast_NeverPushes()
    {
        var h = new Harness();
        Coordinate();
        BluCoordinationState.NextTankbusterInSeconds = float.MaxValue; // no forecast

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Cactguard);
    }

    [Fact]
    public void Cactguard_NonOwner_Suppressed()
    {
        var h = new Harness();
        Coordinate(cactguard: false);
        BluCoordinationState.NextTankbusterInSeconds = 3f;

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Cactguard);
    }

    [Fact]
    public void Cactguard_TankRole_NeverCasts()
    {
        // Cactguard targets the tank, so the tank never casts it.
        var h = new Harness(role: BluRole.Tank);
        BluCoordinationState.NextTankbusterInSeconds = 3f;

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Cactguard);
    }

    [Fact]
    public void Cactguard_ForecastButNoTankInParty_NoPush()
    {
        // Owner with a buster coming, but the solo party has no tank.
        var h = new Harness();
        Coordinate();
        BluCoordinationState.NextTankbusterInSeconds = 3f;

        h.Mitigation.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Cactguard);
    }

    [Fact]
    public void FreezeShatter_Election_SplitRoles_NoShatterOwnerMeansNobodyFreezes()
    {
        var roster = new[]
        {
            new BluPeerCapability("A@W", BluCapabilities.RamsVoice),
            new BluPeerCapability("B@W", BluCapabilities.RamsVoice | BluCapabilities.Ultravibration),
        };
        var onA = BluCoordinationCalculator.Compute("A@W", roster, 0);
        var onB = BluCoordinationCalculator.Compute("B@W", roster, 0);
        Assert.True(onA.IsFreezeLead);      // first Ram's Voice-capable
        Assert.False(onA.IsShatterOwner);
        Assert.False(onB.IsFreezeLead);
        Assert.True(onB.IsShatterOwner);    // only Ultravibration-capable

        // With nobody able to shatter, nobody freezes.
        var noShatter = new[]
        {
            new BluPeerCapability("A@W", BluCapabilities.RamsVoice),
            new BluPeerCapability("B@W", BluCapabilities.RamsVoice),
        };
        Assert.False(BluCoordinationCalculator.Compute("A@W", noShatter, 0).IsFreezeLead);
    }

    [Fact]
    public void FreezeShatter_NonLead_NeverStartsFreeze()
    {
        var h = new Harness(packCount: 3);
        Coordinate(freezeLead: false, shatterOwner: false);
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.TheRamsVoice);
    }

    [Fact]
    public void FreezeShatter_NonOwner_HoldsDamageOnFreshFreeze_ResumesOnStaleOne()
    {
        // On a fresh Deep Freeze non-owners hold all damage, since any hit breaks the freeze.
        var h = new Harness(packCount: 3);
        Coordinate(freezeLead: false, shatterOwner: false);
        h.Targeting.Setup(x => x.GetBestStatusRemainingOnAnyEnemy(
                Moq.It.IsAny<uint[]>(), Moq.It.IsAny<float>(), Moq.It.IsAny<IPlayerCharacter>()))
            .Returns(10f); // freeze about 2s old
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Empty(h.Scheduler.InspectGcdQueue());
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Ultravibration);

        // Past the 5s grace (7s or less remaining) with no shatter, damage resumes.
        var stale = new Harness(packCount: 3);
        Coordinate(freezeLead: false, shatterOwner: false);
        stale.Targeting.Setup(x => x.GetBestStatusRemainingOnAnyEnemy(
                Moq.It.IsAny<uint[]>(), Moq.It.IsAny<float>(), Moq.It.IsAny<IPlayerCharacter>()))
            .Returns(6f);
        stale.Damage.CollectCandidates(stale.Context, stale.Scheduler, isMoving: false);
        Assert.Contains(stale.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.SonicBoom);
    }

    [Fact]
    public void FreezeShatter_OnlyShatterOwnerCastsUltravibration()
    {
        var owner = new Harness(packCount: 3);
        Coordinate(freezeLead: false, shatterOwner: true);
        owner.Targeting.Setup(x => x.GetBestStatusRemainingOnAnyEnemy(
                Moq.It.IsAny<uint[]>(), Moq.It.IsAny<float>(), Moq.It.IsAny<IPlayerCharacter>()))
            .Returns(10f);
        owner.Damage.CollectCandidates(owner.Context, owner.Scheduler, isMoving: false);
        Assert.Contains(owner.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.Ultravibration);
    }

    [Fact]
    public void FleetSting_FiresAtSlotTime_NotBefore()
    {
        var h = new Harness();
        h.Config.BlueMage.EnableFleetSting = true;
        var boss = new Mock<Dalamud.Game.ClientState.Objects.Types.IBattleChara>();
        boss.Setup(x => x.IsDead).Returns(false);
        boss.Setup(x => x.CurrentHp).Returns(500_000u);
        boss.Setup(x => x.GameObjectId).Returns(9999UL);
        var table = MockBuilders.CreateMockObjectTable();
        table.Setup(x => x.SearchById(9999UL)).Returns(boss.Object);
        Mock.Get(h.Context).Setup(x => x.ObjectTable).Returns(table.Object);

        var armed = DateTime.UtcNow;
        Daedalus.Services.Blu.BluFleetStingCommand.Arm(9999UL, ["Me@W", "B@W"], armed);
        Daedalus.Services.Blu.BluFleetStingCommand.SetMySlot(1); // fire at +3s

        h.Damage.UtcNow = () => armed.AddSeconds(1); // before our slot
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FleetFinalSting);

        h.Damage.UtcNow = () => armed.AddSeconds(3.5); // slot open
        h.Scheduler.Reset();
        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FleetFinalSting);
    }

    [Fact]
    public void FleetSting_DeadBoss_ClearsOrder_NeverStings()
    {
        // The boss died to an earlier sting, so later slots abort and resume the rotation.
        var h = new Harness();
        h.Config.BlueMage.EnableFleetSting = true;
        var table = MockBuilders.CreateMockObjectTable();
        table.Setup(x => x.SearchById(9999UL))
            .Returns((Dalamud.Game.ClientState.Objects.Types.IGameObject?)null); // gone
        Mock.Get(h.Context).Setup(x => x.ObjectTable).Returns(table.Object);

        var armed = DateTime.UtcNow;
        Daedalus.Services.Blu.BluFleetStingCommand.Arm(9999UL, ["Me@W"], armed);
        Daedalus.Services.Blu.BluFleetStingCommand.SetMySlot(0);
        h.Damage.UtcNow = () => armed.AddSeconds(1);

        h.Damage.CollectCandidates(h.Context, h.Scheduler, isMoving: false);

        Assert.DoesNotContain(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.FleetFinalSting);
        Assert.False(Daedalus.Services.Blu.BluFleetStingCommand.IsArmed(armed.AddSeconds(1)));
        Assert.Contains(h.Scheduler.InspectGcdQueue(), c => c.Behavior == ProteusAbilities.SonicBoom); // rotation resumed
    }

    [Fact]
    public void Heartbeat_CapabilityField_RoundTrips_AndDefaultsToZero()
    {
        var payload = new Daedalus.Services.Network.LanHeartbeatPayload
        {
            CharacterName = "Sierra",
            BluCapabilities = (uint)(BluCapabilities.SongOfTorment | BluCapabilities.MoonFlute),
        };
        var parsed = Daedalus.Services.Network.LanHeartbeatPayload.FromJson(payload.ToJson());
        Assert.NotNull(parsed);
        Assert.Equal(payload.BluCapabilities, parsed!.BluCapabilities);

        // Older clients omit the field, which reads as 0.
        var old = Daedalus.Services.Network.LanHeartbeatPayload.FromJson("""{"n":"Old"}""");
        Assert.NotNull(old);
        Assert.Equal(0u, old!.BluCapabilities);
    }

    private sealed class Harness
    {
        public IProteusContext Context { get; }
        public Daedalus.Rotation.Common.Scheduling.RotationScheduler Scheduler { get; }
        public DamageModule Damage { get; } = new();
        public HealingModule Healing { get; } = new();
        public MitigationModule Mitigation { get; } = new();
        public Mock<ITargetingService> Targeting { get; }
        public Mock<Daedalus.Services.Action.IActionService> ActionService { get; }
        public Mock<IBattleNpc> Enemy { get; }
        public Configuration Config { get; }

        public Harness(BluRole role = BluRole.Dps, int partySize = 0, int packCount = 1)
        {
            Config = new Configuration();
            Config.BlueMage.Role = role;

            Enemy = new Mock<IBattleNpc>();
            Enemy.Setup(x => x.GameObjectId).Returns(4242UL);
            Enemy.Setup(x => x.CurrentHp).Returns(100000u);
            Enemy.Setup(x => x.MaxHp).Returns(100000u);

            Targeting = MockBuilders.CreateMockTargetingService();
            Targeting.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
            Targeting.Setup(x => x.FindEnemy(
                    It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
                .Returns(Enemy.Object);
            Targeting.Setup(x => x.FindEnemyNeedingDot(
                    It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
                .Returns((IBattleNpc?)null);
            Targeting.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
                .Returns(packCount);

            ActionService = MockBuilders.CreateMockActionService();
            ActionService.Setup(x => x.IsActionLearned(It.IsAny<uint>())).Returns(true);
            ActionService.Setup(x => x.GcdRemaining).Returns(1.2f);

            var player = MockBuilders.CreateMockPlayerCharacter(level: 80, currentHp: 100000, maxHp: 100000);

            var objectTable = MockBuilders.CreateMockObjectTable();
            var partyList = MockBuilders.CreateMockPartyList(length: partySize);

            var mock = new Mock<IProteusContext>();
            mock.Setup(x => x.Player).Returns(player.Object);
            mock.Setup(x => x.InCombat).Returns(true);
            mock.Setup(x => x.Configuration).Returns(Config);
            mock.Setup(x => x.ActionService).Returns(ActionService.Object);
            mock.Setup(x => x.TargetingService).Returns(Targeting.Object);
            mock.Setup(x => x.Role).Returns(role);
            mock.Setup(x => x.HasCorrectMimicry).Returns(true);
            mock.Setup(x => x.IsSpellUsable(It.IsAny<uint>())).Returns(true);
            mock.Setup(x => x.CurrentMp).Returns(10000);
            mock.Setup(x => x.PartyHealthMetrics).Returns((1f, 1f, 0));
            mock.Setup(x => x.Debug).Returns(new ProteusDebugState());
            mock.Setup(x => x.PartyList).Returns(partyList.Object);
            mock.Setup(x => x.ObjectTable).Returns(objectTable.Object);
            mock.Setup(x => x.PartyHelper).Returns(new CasterPartyHelper(objectTable.Object, partyList.Object));
            mock.Setup(x => x.DebuffDetectionService).Returns(MockBuilders.CreateMockDebuffDetectionService().Object);

            Context = mock.Object;
            Scheduler = SchedulerFactory.CreateForTest(actionService: ActionService, config: Config);
        }
    }
}

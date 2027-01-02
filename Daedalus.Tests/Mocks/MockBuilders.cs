using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Moq;
using Daedalus.Models.Action;
using Daedalus.Rotation.ApolloCore.Context;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Services;
using Daedalus.Services.Action;
using Daedalus.Services.Cooldown;
using Daedalus.Services.Debuff;
using Daedalus.Services.Cache;
using Daedalus.Services.Prediction;
using Daedalus.Services.Resource;
using Daedalus.Services.Stats;
using Daedalus.Services.Targeting;

namespace Daedalus.Tests.Mocks;

public static class MockBuilders
{
    public static Mock<ICombatEventService> CreateMockCombatEventService(
        Func<uint, uint, uint>? getShadowHp = null)
    {
        var mock = new Mock<ICombatEventService>();

        getShadowHp ??= (entityId, fallbackHp) => fallbackHp;

        mock.Setup(x => x.GetShadowHp(It.IsAny<uint>(), It.IsAny<uint>()))
            .Returns((uint entityId, uint fallbackHp) => getShadowHp(entityId, fallbackHp));

        return mock;
    }

    public static Configuration CreateDefaultConfiguration()
    {
        var config = new Configuration
        {
            EnableHealing = true,
            EnableDamage = true,
            EnableDoT = true,

            Enabled = true,
        };

        config.Healing.EnableCure = true;
        config.Healing.EnableCureII = true;
        config.Healing.EnableCureIII = true;
        config.Healing.EnableRegen = true;
        config.Healing.EnableMedica = true;
        config.Healing.EnableMedicaII = true;
        config.Healing.EnableMedicaIII = true;
        config.Healing.EnableAfflatusSolace = true;
        config.Healing.EnableAfflatusRapture = true;
        config.Damage.EnableAfflatusMisery = true;
        config.Healing.EnableTetragrammaton = true;
        config.Healing.EnableBenediction = true;
        config.Healing.EnableAssize = true;
        config.Healing.EnableAsylum = true;
        config.Defensive.EnableDivineBenison = true;
        config.Defensive.EnablePlenaryIndulgence = true;
        config.Defensive.EnableTemperance = true;
        config.Defensive.EnableAquaveil = true;
        config.Defensive.EnableLiturgyOfTheBell = true;
        config.Defensive.EnableDivineCaress = true;

        config.Healing.AoEHealMinTargets = 3;
        config.Healing.BenedictionEmergencyThreshold = 0.30f;
        config.Defensive.DefensiveCooldownThreshold = 0.80f;

        config.RoleActions.EnableEsuna = true;
        config.RoleActions.EsunaPriorityThreshold = 2;

        return config;
    }

    /// <summary>Healing stays on as a master switch, with every healing spell off.</summary>
    public static Configuration CreateDisabledConfiguration()
    {
        var config = new Configuration
        {
            EnableHealing = true,
            EnableDamage = false,
            EnableDoT = false,

            Enabled = true,
        };

        config.Healing.EnableCure = false;
        config.Healing.EnableCureII = false;
        config.Healing.EnableCureIII = false;
        config.Healing.EnableRegen = false;
        config.Healing.EnableMedica = false;
        config.Healing.EnableMedicaII = false;
        config.Healing.EnableMedicaIII = false;
        config.Healing.EnableAfflatusSolace = false;
        config.Healing.EnableAfflatusRapture = false;
        config.Damage.EnableAfflatusMisery = false;
        config.Healing.EnableTetragrammaton = false;
        config.Healing.EnableBenediction = false;
        config.Healing.EnableAssize = false;
        config.Healing.EnableAsylum = false;
        config.Defensive.EnableDivineBenison = false;
        config.Defensive.EnablePlenaryIndulgence = false;
        config.Defensive.EnableTemperance = false;
        config.Defensive.EnableAquaveil = false;
        config.Defensive.EnableLiturgyOfTheBell = false;
        config.Defensive.EnableDivineCaress = false;

        config.RoleActions.EnableEsuna = false;

        return config;
    }

    /// <summary>GetCurrentCharges returns 0: tests of charge-based abilities must set it up themselves.</summary>
    public static Mock<IActionService> CreateMockActionService(
        Func<uint, bool>? isActionReady = null,
        bool canExecuteGcd = true,
        bool canExecuteOgcd = true)
    {
        var mock = new Mock<IActionService>();

        isActionReady ??= _ => true;

        mock.Setup(x => x.IsActionReady(It.IsAny<uint>()))
            .Returns((uint actionId) => isActionReady(actionId));

        mock.Setup(x => x.CanExecuteGcd).Returns(canExecuteGcd);
        mock.Setup(x => x.CanExecuteOgcd).Returns(canExecuteOgcd);
        mock.Setup(x => x.CurrentGcdState).Returns(canExecuteGcd ? GcdState.Ready : GcdState.Rolling);
        mock.Setup(x => x.GcdRemaining).Returns(canExecuteGcd ? 0f : 1.5f);
        mock.Setup(x => x.GcdDuration).Returns(2.5f);
        mock.Setup(x => x.AnimationLockRemaining).Returns(0f);
        mock.Setup(x => x.IsCasting).Returns(false);
        mock.Setup(x => x.GetCooldownRemaining(It.IsAny<uint>())).Returns(0f);
        mock.Setup(x => x.GetRecastTimeElapsed(It.IsAny<uint>())).Returns(0f);
        mock.Setup(x => x.GetCurrentCharges(It.IsAny<uint>())).Returns(0u);
        mock.Setup(x => x.GetMaxCharges(It.IsAny<uint>(), It.IsAny<uint>())).Returns((ushort)2);
        mock.Setup(x => x.GetAvailableWeaveSlots()).Returns(canExecuteOgcd ? 2 : 0);
        mock.Setup(x => x.ExecuteGcdRaw(
                It.IsAny<ActionDefinition>(), It.IsAny<uint>(), It.IsAny<ulong>()))
            .Returns(true);
        mock.Setup(x => x.ExecuteOgcdRaw(
                It.IsAny<ActionDefinition>(), It.IsAny<uint>(), It.IsAny<ulong>()))
            .Returns(true);
        mock.Setup(x => x.GetAdjustedActionId(It.IsAny<uint>())).Returns<uint>(id => id);
        mock.Setup(x => x.CanExecuteAction(It.IsAny<ActionDefinition>())).Returns(true);
        mock.Setup(x => x.CanExecuteActionId(It.IsAny<uint>())).Returns(true);
        mock.Setup(x => x.IsActionLearned(It.IsAny<uint>())).Returns(true);
        mock.Setup(x => x.PlayerHasStatus(It.IsAny<uint>())).Returns(false);
        mock.Setup(x => x.LastOgcdId).Returns(0u);
        mock.Setup(x => x.WasLastGcd(It.IsAny<uint>())).Returns(false);
        mock.Setup(x => x.WasLastOgcd(It.IsAny<uint>())).Returns(false);
        mock.Setup(x => x.WasLastAction(It.IsAny<uint>())).Returns(false);
        mock.Setup(x => x.RecordGcdExecuted(It.IsAny<uint>()));
        mock.Setup(x => x.RecordActionExecuted(It.IsAny<uint>()));
        mock.Setup(x => x.NotifyActionExecuted(It.IsAny<ActionDefinition>(), It.IsAny<uint>()));
        mock.Setup(x => x.ExecuteItem(It.IsAny<uint>(), It.IsAny<bool>(), It.IsAny<ulong>())).Returns(false);

        return mock;
    }

    public static Mock<IPlayerStatsService> CreateMockPlayerStatsService(
        int mind = 3000,
        int determination = 2000,
        int weaponDamage = 126)
    {
        var mock = new Mock<IPlayerStatsService>();

        mock.Setup(x => x.GetMind()).Returns(mind);
        mock.Setup(x => x.GetDetermination()).Returns(determination);
        mock.Setup(x => x.GetWeaponDamage(It.IsAny<int>())).Returns(weaponDamage);
        mock.Setup(x => x.GetHealingStats(It.IsAny<int>()))
            .Returns((mind, determination, weaponDamage));

        return mock;
    }

    public static Mock<IDamageIntakeService> CreateMockDamageIntakeService(
        Func<uint, float, int>? getRecentDamageIntake = null,
        Func<uint, float, float>? getDamageRate = null)
    {
        var mock = new Mock<IDamageIntakeService>();

        getRecentDamageIntake ??= (_, _) => 0;
        getDamageRate ??= (_, _) => 0f;

        mock.Setup(x => x.GetRecentDamageIntake(It.IsAny<uint>(), It.IsAny<float>()))
            .Returns((uint entityId, float windowSeconds) => getRecentDamageIntake(entityId, windowSeconds));

        mock.Setup(x => x.GetDamageRate(It.IsAny<uint>(), It.IsAny<float>()))
            .Returns((uint entityId, float windowSeconds) => getDamageRate(entityId, windowSeconds));

        mock.Setup(x => x.GetPartyDamageIntake(It.IsAny<float>())).Returns(0);
        mock.Setup(x => x.GetPartyDamageRate(It.IsAny<float>())).Returns(0f);

        return mock;
    }

    public static Mock<IHpPredictionService> CreateMockHpPredictionService(
        Func<uint, uint, uint, uint>? getPredictedHp = null)
    {
        var mock = new Mock<IHpPredictionService>();

        getPredictedHp ??= (entityId, currentHp, maxHp) => currentHp;

        mock.Setup(x => x.GetPredictedHp(It.IsAny<uint>(), It.IsAny<uint>(), It.IsAny<uint>()))
            .Returns((uint entityId, uint currentHp, uint maxHp) => getPredictedHp(entityId, currentHp, maxHp));

        mock.Setup(x => x.GetPredictedHpPercent(It.IsAny<uint>(), It.IsAny<uint>(), It.IsAny<uint>()))
            .Returns((uint entityId, uint currentHp, uint maxHp) =>
            {
                if (maxHp == 0) return 0f;
                return (float)getPredictedHp(entityId, currentHp, maxHp) / maxHp;
            });

        mock.Setup(x => x.HasPendingHeals).Returns(false);
        mock.Setup(x => x.GetPendingHealAmount(It.IsAny<uint>())).Returns(0);
        mock.Setup(x => x.GetAllPendingHeals()).Returns(new Dictionary<uint, int>());

        return mock;
    }

    public static Mock<IDebuffDetectionService> CreateMockDebuffDetectionService(
        Func<IBattleChara, (uint statusId, DebuffPriority priority, float remainingTime)>? findHighestPriorityDebuff = null)
    {
        var mock = new Mock<IDebuffDetectionService>();

        findHighestPriorityDebuff ??= _ => (0, DebuffPriority.None, 0f);

        mock.Setup(x => x.FindHighestPriorityDebuff(It.IsAny<IBattleChara>()))
            .Returns((IBattleChara target) => findHighestPriorityDebuff(target));

        mock.Setup(x => x.IsDispellable(It.IsAny<uint>())).Returns(false);
        mock.Setup(x => x.GetDebuffPriority(It.IsAny<uint>())).Returns(DebuffPriority.None);

        return mock;
    }

    public static Mock<ITargetingService> CreateMockTargetingService(
        Func<EnemyTargetingStrategy, float, IPlayerCharacter, IBattleNpc?>? findEnemy = null,
        int countEnemiesInRange = 0)
    {
        var mock = new Mock<ITargetingService>();

        findEnemy ??= (_, _, _) => null;

        mock.Setup(x => x.FindEnemy(It.IsAny<EnemyTargetingStrategy>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((EnemyTargetingStrategy strategy, float maxRange, IPlayerCharacter player) =>
                findEnemy(strategy, maxRange, player));

        mock.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(countEnemiesInRange);

        mock.Setup(x => x.CountEngagedEnemies(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(countEnemiesInRange);

        mock.Setup(x => x.CountEnemyPack(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((float radius, IPlayerCharacter _) =>
                new EnemyPackCounts(countEnemiesInRange, countEnemiesInRange));

        mock.Setup(x => x.CountEnemiesInRangeOfTarget(It.IsAny<float>(), It.IsAny<IBattleNpc>(), It.IsAny<IPlayerCharacter>()))
            .Returns(countEnemiesInRange);

        mock.Setup(x => x.FindBestAoETarget(It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(((IBattleNpc?)null, countEnemiesInRange));

        mock.Setup(x => x.FindEnemyNeedingDot(It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleNpc?)null);

        mock.Setup(x => x.GetBestStatusRemainingOnAnyEnemy(It.IsAny<uint[]>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(0f);

        mock.Setup(x => x.GetBestStatusRemainingFromSourceOnAnyEnemy(
                It.IsAny<uint[]>(), It.IsAny<uint>(), It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(0f);

        // Safety checks default to permissive: not paused, no user target, gap closers allowed.
        mock.Setup(x => x.IsDamageTargetingPaused()).Returns(false);
        mock.Setup(x => x.GetUserEnemyTarget()).Returns((IBattleNpc?)null);

        var gapCloserSafetyMock = new Mock<IGapCloserSafetyService>();
        gapCloserSafetyMock.Setup(x => x.ShouldBlockGapCloser(It.IsAny<IBattleChara>(), It.IsAny<IPlayerCharacter>()))
            .Returns(false);
        gapCloserSafetyMock.SetupGet(x => x.LastBlockReason).Returns((string?)null);
        mock.Setup(x => x.GapCloserSafety).Returns(gapCloserSafetyMock.Object);

        return mock;
    }

    /// <summary>Sets CountEnemyPack, CountEngagedEnemies and CountEnemiesInRange together so they agree.</summary>
    public static void SetupEnemyPackCount(Mock<ITargetingService> mock, int aoeRange, int? engaged = null)
    {
        var engagedCount = engaged ?? aoeRange;
        mock.Setup(x => x.CountEnemiesInRange(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(aoeRange);
        mock.Setup(x => x.CountEngagedEnemies(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(engagedCount);
        mock.Setup(x => x.CountEnemyPack(It.IsAny<float>(), It.IsAny<IPlayerCharacter>()))
            .Returns(new EnemyPackCounts(engagedCount, aoeRange));
        mock.Setup(x => x.CountEnemiesInRangeOfTarget(It.IsAny<float>(), It.IsAny<IBattleNpc>(), It.IsAny<IPlayerCharacter>()))
            .Returns(aoeRange);
    }

    public static Mock<IPartyHelper> CreateMockPartyHelper(
        List<IBattleChara>? partyMembers = null,
        IBattleChara? lowestHpMember = null,
        IBattleChara? deadMember = null)
    {
        var mock = new Mock<IPartyHelper>();

        partyMembers ??= new List<IBattleChara>();

        mock.Setup(x => x.GetAllPartyMembers(It.IsAny<IPlayerCharacter>(), It.IsAny<bool>()))
            .Returns(partyMembers);

        mock.Setup(x => x.GetPartySize(It.IsAny<IPlayerCharacter>(), It.IsAny<bool>()))
            .Returns(partyMembers.Count + 1);

        mock.Setup(x => x.FindLowestHpPartyMember(It.IsAny<IPlayerCharacter>(), It.IsAny<int>()))
            .Returns(lowestHpMember);

        mock.Setup(x => x.FindDeadPartyMemberNeedingRaise(It.IsAny<IPlayerCharacter>()))
            .Returns(deadMember);

        mock.Setup(x => x.FindTankInParty(It.IsAny<IPlayerCharacter>()))
            .Returns((IBattleChara?)null);

        mock.Setup(x => x.GetHpPercent(It.IsAny<IBattleChara>()))
            .Returns(1.0f);

        mock.Setup(x => x.CalculatePartyHealthMetrics(It.IsAny<IPlayerCharacter>()))
            .Returns((1.0f, 1.0f, 0));

        mock.Setup(x => x.CountPartyMembersNeedingAoEHeal(It.IsAny<IPlayerCharacter>(), It.IsAny<int>()))
            .Returns((0, false, new List<(uint, string)>(), 0));

        mock.Setup(x => x.FindBestCureIIITarget(It.IsAny<IPlayerCharacter>(), It.IsAny<int>()))
            .Returns((null, 0, new List<uint>()));

        mock.Setup(x => x.FindRegenTarget(It.IsAny<IPlayerCharacter>(), It.IsAny<float>(), It.IsAny<float>(), It.IsAny<float>()))
            .Returns((IBattleChara?)null);

        mock.Setup(x => x.NeedsRegen(It.IsAny<IBattleChara>(), It.IsAny<float>(), It.IsAny<float>()))
            .Returns(false);

        return mock;
    }

    public static Mock<IPlayerCharacter> CreateMockPlayerCharacter(
        byte level = 90,
        uint currentHp = 50000,
        uint maxHp = 50000,
        uint currentMp = 10000,
        uint maxMp = 10000,
        Vector3? position = null)
    {
        var mock = new Mock<IPlayerCharacter>();

        mock.Setup(x => x.Level).Returns(level);
        mock.Setup(x => x.CurrentHp).Returns(currentHp);
        mock.Setup(x => x.MaxHp).Returns(maxHp);
        mock.Setup(x => x.CurrentMp).Returns(currentMp);
        mock.Setup(x => x.MaxMp).Returns(maxMp);
        mock.Setup(x => x.Position).Returns(position ?? Vector3.Zero);
        mock.Setup(x => x.IsDead).Returns(false);
        mock.Setup(x => x.IsCasting).Returns(false);
        mock.Setup(x => x.EntityId).Returns(1u);
        mock.Setup(x => x.GameObjectId).Returns(1ul);

        return mock;
    }

    public static Mock<IBattleChara> CreateMockBattleChara(
        uint entityId = 2u,
        string name = "PartyMember",
        uint currentHp = 40000,
        uint maxHp = 50000,
        bool isDead = false,
        Vector3? position = null)
    {
        var mock = new Mock<IBattleChara>();

        mock.Setup(x => x.EntityId).Returns(entityId);
        mock.Setup(x => x.GameObjectId).Returns((ulong)entityId);
        mock.Setup(x => x.CurrentHp).Returns(currentHp);
        mock.Setup(x => x.MaxHp).Returns(maxHp);
        mock.Setup(x => x.IsDead).Returns(isDead);
        mock.Setup(x => x.Position).Returns(position ?? Vector3.Zero);

        // Name is not set: SeString.TextValue is not virtual. StatusList is not set either.

        return mock;
    }

    public static Mock<IObjectTable> CreateMockObjectTable()
    {
        var mock = new Mock<IObjectTable>();
        mock.Setup(x => x.GetEnumerator()).Returns(new List<IGameObject>().GetEnumerator());
        return mock;
    }

    public static Mock<IPartyList> CreateMockPartyList(int length = 4)
    {
        var mock = new Mock<IPartyList>();
        mock.Setup(x => x.Length).Returns(length);
        mock.Setup(x => x.GetEnumerator()).Returns(new List<IPartyMember>().GetEnumerator());
        return mock;
    }

    public static Mock<IDataManager> CreateMockDataManager()
    {
        var mock = new Mock<IDataManager>();
        return mock;
    }

    public static ActionTracker CreateMockActionTracker(Configuration? config = null)
    {
        config ??= CreateDefaultConfiguration();
        var dataManager = CreateMockDataManager();
        return new ActionTracker(dataManager.Object, config);
    }

    public static Mock<IDamageTrendService> CreateMockDamageTrendService(
        DamageTrend partyTrend = DamageTrend.Stable,
        bool spikeImminent = false)
    {
        var mock = new Mock<IDamageTrendService>();

        mock.Setup(x => x.GetPartyDamageTrend(It.IsAny<float>()))
            .Returns(partyTrend);

        mock.Setup(x => x.GetEntityDamageTrend(It.IsAny<uint>(), It.IsAny<float>()))
            .Returns(partyTrend);

        mock.Setup(x => x.IsDamageSpikeImminent(It.IsAny<float>()))
            .Returns(spikeImminent);

        mock.Setup(x => x.GetDamageAcceleration(It.IsAny<uint>(), It.IsAny<float>()))
            .Returns(0f);

        mock.Setup(x => x.GetCurrentDamageRate(It.IsAny<uint>(), It.IsAny<float>()))
            .Returns(0f);

        return mock;
    }

    public static Mock<IFrameScopedCache> CreateMockFrameScopedCache()
    {
        var mock = new Mock<IFrameScopedCache>();

        mock.Setup(x => x.CurrentTime).Returns(DateTime.UtcNow);
        mock.Setup(x => x.FrameNumber).Returns(1ul);

        mock.Setup(x => x.GetOrCompute(It.IsAny<string>(), It.IsAny<Func<object>>()))
            .Returns((string key, Func<object> compute) => compute());

        mock.Setup(x => x.TryGetCached<object>(It.IsAny<string>(), out It.Ref<object?>.IsAny))
            .Returns(false);

        return mock;
    }

    public static Mock<IMpForecastService> CreateMockMpForecastService(
        int currentMp = 10000,
        int maxMp = 10000,
        bool isLucidDreamingActive = false,
        bool isInConservationMode = false)
    {
        var mock = new Mock<IMpForecastService>();

        mock.Setup(x => x.CurrentMp).Returns(currentMp);
        mock.Setup(x => x.MaxMp).Returns(maxMp);
        mock.Setup(x => x.MpPercent).Returns(maxMp > 0 ? (float)currentMp / maxMp : 1f);
        mock.Setup(x => x.IsLucidDreamingActive).Returns(isLucidDreamingActive);
        mock.Setup(x => x.IsInConservationMode).Returns(isInConservationMode);
        mock.Setup(x => x.SecondsUntilOom(It.IsAny<int>())).Returns(float.MaxValue);
        mock.Setup(x => x.GetMpRegenRate()).Returns(200f);
        mock.Setup(x => x.GetMpConsumptionRate()).Returns(0f);
        mock.Setup(x => x.GetNetMpRate()).Returns(200f);
        mock.Setup(x => x.GetTimeUntilMpBelowThreshold(It.IsAny<int>())).Returns(float.MaxValue);

        return mock;
    }

    public static Mock<ICooldownPlanner> CreateMockCooldownPlanner(
        bool shouldUseMajorDefensive = false,
        bool shouldUseMinorDefensive = false,
        bool shouldConserveResources = false,
        bool isInEmergencyMode = false,
        bool isDamageSpikeExpected = false,
        float healingUrgency = 0f)
    {
        var mock = new Mock<ICooldownPlanner>();

        mock.Setup(x => x.ShouldUseMajorDefensive()).Returns(shouldUseMajorDefensive);
        mock.Setup(x => x.ShouldUseMinorDefensive()).Returns(shouldUseMinorDefensive);
        mock.Setup(x => x.ShouldConserveResources()).Returns(shouldConserveResources);
        mock.Setup(x => x.IsInEmergencyMode()).Returns(isInEmergencyMode);
        mock.Setup(x => x.IsDamageSpikeExpected()).Returns(isDamageSpikeExpected);
        mock.Setup(x => x.GetHealingUrgency()).Returns(healingUrgency);
        mock.Setup(x => x.GetCooldownPriority(It.IsAny<string>())).Returns(CooldownPriority.Medium);

        return mock;
    }

}

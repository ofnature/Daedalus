using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Common.Component.BGCollision;
using Daedalus.Data;
using Daedalus.Rotation.ApolloCore.Helpers;
using Daedalus.Services.Positional;

namespace Daedalus.Services.Targeting;

public sealed class TargetingService : ITargetingService
{
    private readonly IObjectTable _objectTable;
    private readonly IPartyList _partyList;
    private readonly ITargetManager _targetManager;
    private readonly Configuration _configuration;
    private readonly Daedalus.Services.Combat.ITimeToKillService? _timeToKillService;

    // Enemy ids in range, re-resolved through the ObjectTable on each use so no IBattleNpc goes stale.
    private readonly List<ulong> _cachedEnemyIds = new(32);
    private readonly Stopwatch _cacheTimer = new();
    private float _lastCacheRange;
    private bool _lastScanApplyLineOfSight = true;

    // Reusable work lists; game thread only.
    private readonly List<IBattleNpc> _aoeWorkList = new();
    private readonly List<AoEAnchorPolicy.Candidate> _aoeCandidates = new();
    private readonly List<AoEAnchorPolicy.Bystander> _aoeBystanders = new();

    // Sticky user target, set only from ITargetManager.Target, never from strategy picks, so candidate cycling cannot thrash it.
    private const int StickyTargetGraceMs = 400;
    // Range for combat-death retarget and live-hostile detection, as the tank engage pass uses.
    private const float CombatRetargetMaxRangeY = 25f;

    private ulong _userStickyTargetGameObjectId;
    private long _userStickyTargetLastValidMs;
    private readonly Stopwatch _stickyClock = new();

    // How long the followed target must stay out of range before switching; ignores knockbacks and approach blips.
    private const long UnreachableRetargetGraceMs = 1000;
    private ulong _unreachableTargetId;
    private long _unreachableSinceMs;

    // Tank job IDs: PLD=19, WAR=21, DRK=32, GNB=37
    private static readonly HashSet<uint> TankJobIds = [19, 21, 32, 37];

    public IGapCloserSafetyService GapCloserSafety { get; }

    /// <summary>The boss engine's "never attack" list; Plugin wires it to the engine router. Null = no engine.</summary>
    public Func<ulong[]>? ForbiddenTargets { get; set; }

    /// <summary>The boss engine's "attack first" list, best first; Plugin wires it to the engine router.</summary>
    public Func<ulong[]>? PriorityTargets { get; set; }

    /// <summary>The boss engine's running fight module; Plugin wires it to the engine router.</summary>
    public Func<string>? FightModuleName { get; set; }

    private ulong[] _forbiddenByFight = [];
    private ulong[] _preferredByFight = [];
    private string _fightModule = "";

    /// <inheritdoc />
    public string ActiveFightModule
    {
        get
        {
            RefreshFightHints();
            return _fightModule;
        }
    }

    /// <inheritdoc />
    public ulong FirstFightPriority
    {
        get
        {
            RefreshFightHints();
            return _preferredByFight.Length > 0 ? _preferredByFight[0] : 0;
        }
    }

    private readonly Stopwatch _fightHintsTimer = Stopwatch.StartNew();

    /// <summary>Both lists come over IPC and targeting asks many times a frame; ten reads a second is plenty.</summary>
    private void RefreshFightHints()
    {
        if (_fightHintsTimer.ElapsedMilliseconds < 100)
            return;
        _fightHintsTimer.Restart();
        _forbiddenByFight = ForbiddenTargets?.Invoke() ?? [];
        _preferredByFight = FightTargetHints.KillFirst(PriorityTargets?.Invoke() ?? [], LivingBoneBishop());
        _fightModule = FightModuleName?.Invoke() ?? "";
    }

    /// <summary>The Bone Bishop while it stands, on a Crucible board; 0 otherwise.</summary>
    private ulong LivingBoneBishop()
    {
        if (!Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard)
            return 0;

        foreach (var obj in _objectTable)
        {
            if (obj is IBattleNpc { NameId: FightTargetHints.BoneBishopNameId, IsDead: false, IsTargetable: true, CurrentHp: > 0 } bishop)
                return bishop.GameObjectId;
        }

        return 0;
    }

    public TargetingService(
        IObjectTable objectTable,
        IPartyList partyList,
        ITargetManager targetManager,
        Configuration configuration,
        IGapCloserSafetyService gapCloserSafety,
        Daedalus.Services.Combat.ITimeToKillService? timeToKillService = null)
    {
        _objectTable = objectTable;
        _partyList = partyList;
        _targetManager = targetManager;
        _configuration = configuration;
        _timeToKillService = timeToKillService;
        GapCloserSafety = gapCloserSafety;
        _cacheTimer.Start();
        _stickyClock.Start();
    }

    /// <summary>A dead hard target in combat with live hostiles near does not count as an intentional drop.</summary>
    public bool IsDamageTargetingPaused()
    {
        if (!_configuration.Targeting.PauseWhenNoTarget)
            return false;

        PrepareDamageTargeting(_objectTable.LocalPlayer);

        SyncUserStickyFromTargetManager();

        if (HasValidUserSelectedEnemy())
            return false;

        if (ResolveUserStickyTarget() != null)
            return false;

        var player = _objectTable.LocalPlayer;
        if (player != null && IsCombatRetargetScenario(player))
            return false;

        return true;
    }

    /// <inheritdoc />
    public IBattleNpc? GetUserEnemyTarget()
    {
        SyncUserStickyFromTargetManager();

        if (_targetManager.Target is IBattleNpc userEnemy)
        {
            var resolved = ResolveEnemyById(userEnemy.GameObjectId);
            if (resolved != null)
                return resolved;
        }

        return ResolveUserStickyTarget();
    }

    /// <inheritdoc />
    public IBattleNpc? GetRawEnemyHardTarget()
        => EnemyAttackability.IsMovementApproachable(_targetManager.Target)
            ? (IBattleNpc)_targetManager.Target!
            : null;

    public IBattleNpc? FindEnemy(EnemyTargetingStrategy strategy, float maxRange, IPlayerCharacter player)
    {
        PrepareDamageTargeting(player);

        // Hard pause: player has no target and PauseWhenNoTarget is on. Covers gaze mechanics.
        if (IsDamageTargetingPaused())
            return null;

        var target = FindEnemyByStrategy(strategy, maxRange, player);

        if (target == null && strategy == EnemyTargetingStrategy.TankAssist && _configuration.Targeting.UseTankAssistFallback)
        {
            target = FindEnemyByStrategy(EnemyTargetingStrategy.LowestHp, maxRange, player);
        }

        // Strict mode keeps an explicit strategy empty so the player can stop attacking.
        if (target == null && strategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget
            && (!_configuration.Targeting.StrictCurrentTargetStrategy
                || ShouldRelaxStrictOnCombatDeath(player)))
        {
            target = FindEnemyByStrategy(EnemyTargetingStrategy.LowestHp, maxRange, player);
        }

        // Split-boss recovery: the followed enemy cannot be hit while a reachable one exists, so write the reachable one as the hard target.
        // Not gated on target == null: the strategy often already returned the reachable enemy, and the hard target still needs moving.
        if (IsHeldTargetUnreachableWithReachableAlternative(maxRange, player))
        {
            var reachable = target ?? FindEnemyByStrategy(
                CombatRetargetPolicy.ResolveAutoRetargetStrategy(strategy), maxRange, player);

            if (CombatRetargetPolicy.ShouldWriteReachableHardTarget(
                    heldTargetUnreachable: true,
                    haveReachableCandidate: reachable != null,
                    candidateIsAlreadyHardTarget:
                        reachable?.GameObjectId == _targetManager.Target?.GameObjectId))
            {
                SetGameHardTarget(reachable!);
                return reachable;
            }
        }

        return ApplyStickyFallback(target);
    }

    /// <summary>On explicit strategies the DoT never spills onto enemies the player did not pick; on aggregate ones it goes to the strategy's pick when it needs it, else spreads.</summary>
    public IBattleNpc? FindEnemyNeedingDot(
        uint dotStatusId,
        float refreshThreshold,
        float maxRange,
        IPlayerCharacter player)
        => FindEnemyNeedingDot(dotStatusId, refreshThreshold, maxRange, player, 0f);

    /// <inheritdoc/>
    public IBattleNpc? FindEnemyNeedingDot(
        uint dotStatusId,
        float refreshThreshold,
        float maxRange,
        IPlayerCharacter player,
        float minTimeToKillSeconds)
    {
        if (IsDamageTargetingPaused())
            return null;

        var strategy = _configuration.Targeting.EnemyStrategy;

        // Explicit strategies: only the selected target, since hitting an add that must not take damage breaks fights.
        if (strategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget)
        {
            var explicitTarget = strategy == EnemyTargetingStrategy.CurrentTarget
                ? _targetManager.Target as IBattleNpc
                : _targetManager.FocusTarget as IBattleNpc;

            if (explicitTarget == null || !IsStillValid(explicitTarget))
                return null;

            if (!DistanceHelper.IsInRange(player.Position, explicitTarget.Position, maxRange + explicitTarget.HitboxRadius + player.HitboxRadius))
                return null;

            if (DotTtkGate.ShouldSkip(_timeToKillService, _configuration.Targeting, explicitTarget.GameObjectId, minTimeToKillSeconds))
                return null;

            return GetDotDuration(explicitTarget, dotStatusId) < refreshThreshold
                ? NoteDotPick(explicitTarget, "explicit target", player)
                : null;
        }

        IBattleNpc? strategyTarget = strategy switch
        {
            EnemyTargetingStrategy.TankAssist => FindEnemyByStrategy(strategy, maxRange, player),
            EnemyTargetingStrategy.Nearest => FindEnemyByStrategy(strategy, maxRange, player),
            EnemyTargetingStrategy.HighestHp => FindEnemyByStrategy(strategy, maxRange, player),
            _ => FindEnemyByStrategy(EnemyTargetingStrategy.LowestHp, maxRange, player)
        };

        if (strategyTarget != null
            && !DotTtkGate.ShouldSkip(_timeToKillService, _configuration.Targeting, strategyTarget.GameObjectId, minTimeToKillSeconds)
            && GetDotDuration(strategyTarget, dotStatusId) < refreshThreshold)
            return NoteDotPick(strategyTarget, strategy.ToString(), player);

        // The pick is dying or already dotted: spread to another enemy attacking our side that needs it and will live long enough.
        return FindDotSpreadTarget(dotStatusId, refreshThreshold, maxRange, player, strategyTarget, minTimeToKillSeconds);
    }

    /// <summary>Logs a DoT pick that is not attacking our side, the only kind that can pull; identical lines coalesce.</summary>
    private IBattleNpc NoteDotPick(IBattleNpc pick, string via, IPlayerCharacter player)
    {
        if (Daedalus.Rotation.Base.RotationServices.DebugLog is not { } debugLog
            || EnemyEngagementPolicy.IsFightingOurSide(pick, OurSide(player)))
            return pick;

        var itsTarget = pick.TargetObjectId is 0 or 0xE0000000
            ? "nothing"
            : _objectTable.SearchById(pick.TargetObjectId) switch
            {
                IPlayerCharacter => "a player outside the party",
                IBattleNpc => "an NPC that is not ours",
                null => "something not in the object table",
                _ => "something else",
            };
        debugLog.Log(
            Daedalus.Services.Debug.DebugLogCategory.Targeting,
            Daedalus.Services.Debug.DebugLogSeverity.Info,
            DotPickNote.Describe(
                pick.Name.TextValue, pick.GameObjectId, via,
                (pick.StatusFlags & StatusFlags.InCombat) != 0,
                _targetManager.Target?.GameObjectId == pick.GameObjectId,
                itsTarget));
        return pick;
    }

    private IBattleNpc? FindDotSpreadTarget(
        uint dotStatusId, float refreshThreshold, float maxRange, IPlayerCharacter player, IBattleNpc? exclude,
        float minTimeToKillSeconds)
    {
        var ourSide = OurSide(player);
        var byId = new System.Collections.Generic.Dictionary<ulong, IBattleNpc>();
        var candidates = new System.Collections.Generic.List<DotSpreadCandidate>();
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (exclude != null && enemy.GameObjectId == exclude.GameObjectId)
                continue;
            byId[enemy.GameObjectId] = enemy;
            candidates.Add(new DotSpreadCandidate(
                enemy.GameObjectId,
                EnemyEngagementPolicy.IsFightingOurSide(enemy, ourSide),
                GetDotDuration(enemy, dotStatusId),
                _timeToKillService?.GetTtkSeconds(enemy.GameObjectId) ?? float.MaxValue));
        }

        var cutoff = DotTtkGate.Cutoff(_timeToKillService, _configuration.Targeting, minTimeToKillSeconds);
        return DotSpreadPolicy.Choose(candidates, refreshThreshold, cutoff) is { } id ? byId[id] : null;
    }

    /// <inheritdoc/>
    public float GetBestStatusRemainingOnAnyEnemy(uint[] statusIds, float maxRange, IPlayerCharacter player)
    {
        if (statusIds.Length == 0)
            return 0f;

        var best = 0f;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            foreach (var statusId in statusIds)
            {
                var remaining = GetDotDuration(enemy, statusId);
                if (remaining > best)
                    best = remaining;
            }
        }

        return best;
    }

    /// <inheritdoc/>
    public float GetBestStatusRemainingFromSourceOnAnyEnemy(
        uint[] statusIds, uint sourceId, float maxRange, IPlayerCharacter player)
    {
        if (statusIds.Length == 0)
            return 0f;

        var best = 0f;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            foreach (var statusId in statusIds)
            {
                var remaining = Rotation.Common.Helpers.BaseStatusHelper.GetStatusRemainingFromSource(
                    enemy, statusId, sourceId);
                if (remaining > best)
                    best = remaining;
            }
        }

        return best;
    }

    /// <inheritdoc />
    public int CountNearbyEnemiesInRange(float radius, IPlayerCharacter player)
        => CountEngagedEnemies(radius, player);

    /// <inheritdoc />
    public int CountEngagedEnemies(float scanRadius, IPlayerCharacter player)
    {
        var count = 0;
        foreach (var enemy in GetValidEnemies(scanRadius, player, applyLineOfSightFilter: false))
        {
            if (IsEngagedOrHostile(enemy, player))
                count++;
        }
        return count;
    }

    /// <inheritdoc />
    public EnemyPackCounts CountEnemyPack(float aoeRadiusYalms, IPlayerCharacter player)
        => new(
            CountEngagedEnemies(PositionalRequirementHelper.EngagedScanYalms, player),
            CountEnemiesInRange(aoeRadiusYalms, player));

    /// <inheritdoc />
    public (int inLineOfSight, int facing) CountEngagedLineOfSightAndFacing(float scanRadius, IPlayerCharacter player)
    {
        var los = 0;
        var facing = 0;
        var pos = player.Position;
        // FFXIV facing: rotation 0 = +Z; forward = (sin, 0, cos).
        var forward = new Vector3(MathF.Sin(player.Rotation), 0f, MathF.Cos(player.Rotation));

        foreach (var enemy in GetValidEnemies(scanRadius, player, applyLineOfSightFilter: false))
        {
            if (!IsEngagedOrHostile(enemy, player))
                continue;

            var hasLos = HasLineOfSight(pos, enemy.Position);
            if (hasLos)
                los++;

            var dir = enemy.Position - pos;
            dir.Y = 0f;
            if (hasLos && dir.LengthSquared() > 0.01f
                && Vector3.Dot(Vector3.Normalize(dir), forward) > 0f) // enemy in the front hemisphere
                facing++;
        }
        return (los, facing);
    }

    /// <inheritdoc />
    public IBattleNpc? FindNearbyEnemy(float maxRange, IPlayerCharacter player)
    {
        var isOurSide = OurSide(player);
        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!IsEngagedOrHostile(enemy, player))
                continue;
            if (IsStrangersMob(enemy, isOurSide))
                continue;
            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    public unsafe IBattleNpc? FindNearestAggroedEnemy(float maxRange, IPlayerCharacter player)
    {
        // The hater list holds only mobs with aggro on us, never a stranger's.
        Span<uint> haterIds = stackalloc uint[32];
        var haterCount = 0;
        try
        {
            var uiState = FFXIVClientStructs.FFXIV.Client.Game.UI.UIState.Instance();
            if (uiState != null)
            {
                var count = Math.Min(uiState->Hater.HaterCount, 32);
                for (var i = 0; i < count; i++)
                    haterIds[haterCount++] = uiState->Hater.Haters[i].EntityId;
            }
        }
        catch
        {
            haterCount = 0;
        }

        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            var aggroedOnUs = enemy.TargetObjectId == player.GameObjectId;
            if (!aggroedOnUs)
            {
                for (var i = 0; i < haterCount; i++)
                {
                    if (haterIds[i] == enemy.EntityId)
                    {
                        aggroedOnUs = true;
                        break;
                    }
                }
            }

            if (!aggroedOnUs)
                continue;

            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    public IBattleNpc? FindNearestEnemyByNameIds(
        IReadOnlyCollection<uint> nameIds,
        float maxRange,
        IPlayerCharacter player,
        Vector3? anchor = null,
        float anchorRadiusYalms = 0f)
    {
        if (nameIds.Count == 0)
            return null;

        var anchorRadiusSq = anchorRadiusYalms * anchorRadiusYalms;
        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!nameIds.Contains(enemy.NameId))
                continue;

            // Eureka: never go looking for a fight far above our elemental level (no levels outside Eureka).
            if (Daedalus.Services.Eureka.EurekaService.TooHighToPull(enemy, player, _configuration.Eureka))
                continue;

            if (anchor.HasValue && Vector3.DistanceSquared(anchor.Value, enemy.Position) > anchorRadiusSq)
                continue;

            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    public unsafe IBattleNpc? FindNearestQuestFlaggedEnemy(float maxRange, IPlayerCharacter player)
    {
        // A nonzero nameplate icon marks a mob for the player's quest, leve or hunt (as RSR's GetNamePlateIcon). Ids from RSR: 60092 hunt log,
        // 60094 treasure, 60096 relic, 60097 hunt bill, 60098 Crescent, 71244 leve, 71204/71144/71224/71344 quests. 60099 also appears on North Horn field mobs.
        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            var obj = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)enemy.Address;
            if (obj == null || obj->NamePlateIconId == 0)
                continue;
            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    public IBattleNpc? FindNearestTaggableEnemy(float maxRange, IPlayerCharacter player)
    {
        // Unlike FindEnemyNotTargetingPlayer, idle mobs count, for gathering the next pack.
        var isOurSide = OurSide(player);
        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (enemy.TargetObjectId == player.GameObjectId)
                continue;
            if (IsStrangersMob(enemy, isOurSide))
                continue;
            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    /// <summary>A mob on a player outside our side that is not our own hard target.</summary>
    private bool IsStrangersMob(IBattleNpc enemy, Func<ulong, bool> isOurSide)
        => enemy.GameObjectId != _targetManager.Target?.GameObjectId
           && EnemyEngagementPolicy.IsFightingStranger(enemy, isOurSide, id => _objectTable.SearchById(id));

    /// <summary>Whether an object is a fleet toon, from the LAN roster; null while the LAN coordinator is off.</summary>
    public Func<ulong, bool>? FleetToonResolver { get; set; }

    /// <inheritdoc />
    public IBattleNpc? FindLooseEnemyOnAlly(float maxRange, IPlayerCharacter player, Func<ulong, bool>? skip = null)
    {
        // Only for fleet toons, so the pickup stays out of ordinary duty runs.
        var isFleetToon = FleetToonResolver;
        if (isFleetToon == null)
            return null;

        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        // Runs to the end: a scan that stops early leaves the enemy cache short.
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!EnemyEngagementPolicy.IsLooseOnAlly(enemy, player.GameObjectId, isFleetToon, IsTankObject))
                continue;
            if (Daedalus.Rotation.Common.Helpers.TankTargetingHelper.IsWithinMeleeReach(player, enemy))
                continue;
            if (skip?.Invoke(enemy.GameObjectId) == true)
                continue;

            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    private bool IsTankObject(ulong objectId)
        => _objectTable.SearchById(objectId) is IBattleChara chara && TankJobIds.Contains(chara.ClassJob.RowId);

    public IBattleNpc? FindEnemyNotTargetingPlayer(float maxRange, IPlayerCharacter player)
    {
        IBattleNpc? nearest = null;
        var nearestDist = float.MaxValue;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!IsEngagedOrHostile(enemy, player))
                continue;
            if (enemy.TargetObjectId == player.GameObjectId)
                continue;
            var dist = Vector3.DistanceSquared(player.Position, enemy.Position);
            if (dist < nearestDist)
            {
                nearest = enemy;
                nearestDist = dist;
            }
        }
        return nearest;
    }

    private bool IsEngagedOrHostile(IBattleNpc enemy, IPlayerCharacter player)
        => EnemyEngagementPolicy.IsEnemyInTheFight(enemy, OurSide(player));

    /// <summary>Our-side test against the live object table; alliance members count only with the alliance setting.</summary>
    private Func<ulong, bool> OurSide(IPlayerCharacter player)
    {
        return EnemyEngagementPolicy.OurSideResolver(
            player.GameObjectId,
            EnemyEngagementPolicy.IncludesAlliance(_configuration),
            id => _objectTable.SearchById(id),
            eid => _objectTable.SearchByEntityId(eid));
    }

    public int CountEnemiesInRange(float radius, IPlayerCharacter player)
    {
        // Only engaged enemies, so unpulled packs do not inflate AoE thresholds. No LoS raycast: PBAoE is not blocked,
        // and the raycast flickers at pack edges, dropping the count below the AoE threshold.
        var count = 0;
        IBattleNpc? idle = null;
        var guardIdle = _configuration.Targeting.AvoidSplashOnIdleEnemies;
        var hardTargetId = guardIdle ? GetEngagedTargetIdForEnemyCount() : 0UL;
        foreach (var enemy in GetValidEnemies(radius, player, applyLineOfSightFilter: false))
        {
            if (IsEngagedOrHostile(enemy, player))
                count++;
            else if (guardIdle && idle == null && IsIdleBystander(enemy, hardTargetId))
                idle = enemy;
        }
        return CreditSplash(count, idle);
    }

    /// <inheritdoc />
    public bool SplashWouldPullIdleEnemy(float radius, IPlayerCharacter player)
    {
        if (!_configuration.Targeting.AvoidSplashOnIdleEnemies)
            return false;

        var hardTargetId = GetEngagedTargetIdForEnemyCount();
        foreach (var enemy in GetValidEnemies(radius, player, applyLineOfSightFilter: false))
        {
            if (!IsIdleBystander(enemy, hardTargetId))
                continue;
            NoteSplashHeld(enemy);
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public bool SplashWouldPullIdleEnemy(AreaSplash splash, Vector3 aim, ulong targetId, IPlayerCharacter player)
    {
        if (!_configuration.Targeting.AvoidSplashOnIdleEnemies || splash.Kind == AreaSplashKind.None)
            return false;

        var hardTargetId = GetEngagedTargetIdForEnemyCount();
        var caster = player.Position;
        var scanRange = Vector3.Distance(caster, aim) + splash.Range;

        // Run the scan to its end: it fills the enemy cache, and stopping early leaves it short.
        IBattleNpc? idle = null;
        foreach (var enemy in GetValidEnemies(scanRange, player, applyLineOfSightFilter: false))
        {
            if (idle != null || enemy.GameObjectId == targetId || !IsIdleBystander(enemy, hardTargetId))
                continue;
            if (splash.Reaches(caster, aim, enemy.Position, enemy.HitboxRadius))
                idle = enemy;
        }

        if (idle == null)
            return false;

        NoteSplashHeld(idle);
        return true;
    }

    /// <summary>A mob in no fight at all (<see cref="IdleSplashPolicy"/>); only asked of valid attackable hostiles.</summary>
    private static bool IsIdleBystander(IBattleNpc enemy, ulong hardTargetId)
        => IdleSplashPolicy.IsIdle(
            (enemy.StatusFlags & StatusFlags.InCombat) != 0,
            enemy.TargetObjectId is not (0 or 0xE0000000),
            hardTargetId != 0 && enemy.GameObjectId == hardTargetId,
            Daedalus.Ipc.RsrCompatIpc.IsTrainingDummy(enemy.NameId));

    private int CreditSplash(int hits, IBattleNpc? idle)
    {
        if (idle == null)
            return hits;

        if (hits > 1)
            NoteSplashHeld(idle);
        return IdleSplashPolicy.Credit(hits, wouldClipIdle: true);
    }

    private static void NoteSplashHeld(IBattleNpc idle)
        => Daedalus.Rotation.Base.RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Targeting,
            Daedalus.Services.Debug.DebugLogSeverity.Info,
            IdleSplashPolicy.Describe(idle.Name.TextValue, idle.GameObjectId));

    /// <inheritdoc />
    public long SumEnemyCurrentHpInRange(float radius, IPlayerCharacter player)
    {
        // Same filter as CountEnemiesInRange, so unpulled packs do not inflate the pack total.
        long total = 0;
        foreach (var enemy in GetValidEnemies(radius, player, applyLineOfSightFilter: false))
        {
            if (IsEngagedOrHostile(enemy, player))
                total += enemy.CurrentHp;
        }
        return total;
    }

    /// <inheritdoc />
    public int CountEnemiesInRangeOfTarget(float radius, IBattleNpc target, IPlayerCharacter player)
    {
        SyncUserStickyFromTargetManager();

        if (IsDamageTargetingPaused())
            return 0;

        var anchor = ResolveEnemyById(target.GameObjectId);
        if (anchor == null)
            return 0;

        var playerPos = player.Position;
        var centerPos = anchor.Position;
        var scanRange = radius
                        + Vector3.Distance(playerPos, centerPos)
                        + anchor.HitboxRadius
                        + player.HitboxRadius;

        var playerEffectivelyInCombat = IsPlayerEffectivelyInCombat(player);
        var count = 0;
        var engagedTargetId = GetEngagedTargetIdForEnemyCount();
        IBattleNpc? idle = null;
        var guardIdle = _configuration.Targeting.AvoidSplashOnIdleEnemies;

        // The anchor is already acquired, so no LoS on the scan or the near-point filters.
        foreach (var enemy in GetValidEnemies(scanRange, player, applyLineOfSightFilter: false))
        {
            if (!PassesEnemyNearPointFilters(enemy, centerPos, anchor, radius, playerPos))
                continue;

            if (guardIdle && idle == null && IsIdleBystander(enemy, engagedTargetId))
                idle = enemy;

            if (playerEffectivelyInCombat)
            {
                if (!ShouldIncludeEnemyForTargeting(enemy, engagedTargetId, player))
                    continue;
            }
            else if ((enemy.StatusFlags & StatusFlags.InCombat) == 0
                     && enemy.GameObjectId != engagedTargetId)
            {
                continue;
            }

            count++;
        }

        return CreditSplash(count, idle);
    }

    /// <summary>Target id for the engaged exception when counting; falls back to the sticky target while ITargetManager.Target is briefly null.</summary>
    private ulong GetEngagedTargetIdForEnemyCount()
    {
        if (_targetManager.Target is IBattleNpc userTarget)
            return userTarget.GameObjectId;

        if (_userStickyTargetGameObjectId != 0 && ResolveEnemyById(_userStickyTargetGameObjectId) != null)
            return _userStickyTargetGameObjectId;

        return 0;
    }

    /// <summary>The enemy with the most enemies of our fight within <paramref name="aoeRadius"/>, and that count (itself included).</summary>
    public (IBattleNpc? target, int hitCount) FindBestAoETarget(float aoeRadius, float maxRange, IPlayerCharacter player)
    {
        if (IsDamageTargetingPaused())
            return (null, 0);

        // Every valid enemy goes in, marked ours or not; the policy leaves the others out of the aim and the count.
        _aoeWorkList.Clear();
        _aoeCandidates.Clear();
        var engagedId = GetEngagedTargetIdForEnemyCount();
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            _aoeWorkList.Add(enemy);
            _aoeCandidates.Add(new AoEAnchorPolicy.Candidate(
                enemy.GameObjectId, enemy.Position, ShouldIncludeEnemyForTargeting(enemy, engagedId, player)));
        }

        // Scanned past cast range without LoS: the splash reaches further than the aim, and through pillars.
        _aoeBystanders.Clear();
        if (_configuration.Targeting.AvoidSplashOnIdleEnemies)
        {
            foreach (var enemy in GetValidEnemies(maxRange + aoeRadius, player, applyLineOfSightFilter: false))
            {
                if (IsIdleBystander(enemy, engagedId))
                    _aoeBystanders.Add(new AoEAnchorPolicy.Bystander(enemy.Position, enemy.HitboxRadius));
            }
        }

        var (bestId, hits) = AoEAnchorPolicy.BestCircle(_aoeCandidates, aoeRadius, _aoeBystanders);
        foreach (var enemy in _aoeWorkList)
        {
            if (enemy.GameObjectId == bestId)
                return (enemy, hits);
        }

        return (null, 0);
    }

    /// <summary>Enemies an AoE may be aimed at or credited with: only those in our fight.</summary>
    private void FillAoEWorkListWithOurFight(float range, IPlayerCharacter player)
    {
        _aoeWorkList.Clear();
        var engagedTargetId = GetEngagedTargetIdForEnemyCount();
        foreach (var enemy in GetValidEnemies(range, player))
        {
            if (ShouldIncludeEnemyForTargeting(enemy, engagedTargetId, player))
                _aoeWorkList.Add(enemy);
        }
    }

    /// <inheritdoc />
    public IBattleNpc? FindEnemyForAction(EnemyTargetingStrategy strategy, uint actionId, IPlayerCharacter player)
    {
        PrepareDamageTargeting(player);

        if (IsDamageTargetingPaused())
            return null;

        var target = FindEnemyByActionStrategy(strategy, actionId, player);

        if (target == null && strategy == EnemyTargetingStrategy.TankAssist && _configuration.Targeting.UseTankAssistFallback)
            target = FindEnemyByActionStrategy(EnemyTargetingStrategy.LowestHp, actionId, player);

        // Strict mode keeps an explicit strategy empty.
        if (target == null && strategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget
            && (!_configuration.Targeting.StrictCurrentTargetStrategy
                || ShouldRelaxStrictOnCombatDeath(player)))
            target = FindEnemyByActionStrategy(EnemyTargetingStrategy.LowestHp, actionId, player);

        if (target == null)
            target = TryRecoverActionTargetFromStickyGrace(actionId, player, strategy)
                     ?? TryRecoverStickyOnTransientActionRangeFail(actionId, player)
                     ?? TryRecoverUserStickyForAggregateStrategy(strategy, actionId, player);

        return ApplyStickyFallback(target);
    }

    public void InvalidateCache()
    {
        _cachedEnemyIds.Clear();
        _cacheTimer.Restart();
        _userStickyTargetGameObjectId = 0;
    }

    #region Combat death retarget (Layers 1–3)

    /// <summary>Layers 1 and 4: retarget after a combat death, then follow the fight's priority list.</summary>
    private void PrepareDamageTargeting(IPlayerCharacter? player)
    {
        if (player == null)
            return;

        TryAutoRetargetOnCombatDeath(player);
        TryRetargetToFightPriority(player);
    }

    /// <summary>Layer 4: make the fight's first valid priority enemy in reach the hard target (<see cref="CombatRetargetPolicy.ShouldFollowFightPriority"/>).</summary>
    private void TryRetargetToFightPriority(IPlayerCharacter player)
    {
        if (!CombatRetargetPolicy.ShouldFollowFightPriority(
                _configuration.Targeting.EnemyStrategy,
                IsPlayerEffectivelyInCombat(player),
                IsHoldingNonEnemyTarget(),
                ManualControlGrace.IsActive))
        {
            return;
        }

        var currentId = _targetManager.Target is IBattleNpc held ? held.GameObjectId : 0UL;

        // Bound by something that lets go only when it dies (Siren's Crawling Piece): kill it, ahead of everything.
        var binder = CombatRetargetPolicy.SourceToKill(player.StatusList.Select(s => (s.StatusId, (ulong)s.SourceId)));
        if (binder != 0 && TryResolveValidEnemyInRange(binder, CombatRetargetMaxRangeY, player, applyLineOfSightFilter: false) is { } bindingEnemy)
        {
            if (bindingEnemy.GameObjectId != currentId)
                SetGameHardTarget(bindingEnemy);
            return;
        }

        // Medusa's Lamias: keep them even (see CombatRetargetPolicy.BalancePick). Minerva's module names no kill order.
        if (Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard
            && _targetManager.Target is IBattleNpc { NameId: CombatRetargetPolicy.LamiaPieceNameId, MaxHp: > 0, CurrentHp: > 0 } lamia)
        {
            var others = _objectTable.OfType<IBattleNpc>()
                .Where(n => n.NameId == CombatRetargetPolicy.LamiaPieceNameId && n.GameObjectId != lamia.GameObjectId
                            && n is { IsDead: false, IsTargetable: true, MaxHp: > 0, CurrentHp: > 0 })
                .Select(n => (n.GameObjectId, (float)n.CurrentHp / n.MaxHp));
            var fuller = CombatRetargetPolicy.BalancePick((float)lamia.CurrentHp / lamia.MaxHp, others);
            if (fuller != 0 && TryResolveValidEnemyInRange(fuller, CombatRetargetMaxRangeY, player) is { } other)
            {
                SetGameHardTarget(other);
                return;
            }
        }

        RefreshFightHints();
        if (_preferredByFight.Length == 0)
            return;

        // The fight module names these enemies, so no fighting-our-side filter: a Crawling Piece grabs on contact without being in combat.
        var legendaryOnBoard = _configuration.Beastmaster.CrucibleGoal == CrucibleTeamGoal.Legendary
                               && Daedalus.Services.Beastmaster.CrucibleTracker.Current.OnBoard;
        var pick = FightTargetHints.FirstPreferred(_preferredByFight, id =>
            TryResolveValidEnemyInRange(id, CombatRetargetMaxRangeY, player) is { } enemy
            && !CombatRetargetPolicy.HoldOffCrawler(legendaryOnBoard, enemy.NameId, enemy.TargetObjectId == player.GameObjectId,
                HasGrabbed(enemy.GameObjectId))
                ? enemy
                : null);
        if (pick == null || !CombatRetargetPolicy.ShouldSwitchToPriority(currentId, pick.GameObjectId))
            return;

        // A boss on its last few percent is finished first; its adds can wait a GCD or two.
        if (currentId != 0
            && TryResolveValidEnemyInRange(currentId, CombatRetargetMaxRangeY, player) is { MaxHp: > 0 } heldEnemy
            && ShouldIncludeEnemyForTargeting(heldEnemy, currentId, player)
            && CombatRetargetPolicy.ShouldFinishHeldTarget((float)heldEnemy.CurrentHp / heldEnemy.MaxHp, heldEnemy.MaxHp, pick.MaxHp))
            return;

        SetGameHardTarget(pick);
    }

    /// <summary>Someone wears a status from this enemy that lasts until it dies (a crawler's Bind): it has grabbed them.</summary>
    private bool HasGrabbed(ulong enemyId)
    {
        foreach (var obj in _objectTable)
        {
            if (obj is IBattleChara chara
                && chara.StatusList.Any(s => s.SourceId == enemyId && CombatRetargetPolicy.UntilSourceDiesStatusIds.Contains(s.StatusId)))
                return true;
        }

        return false;
    }

    private bool IsCombatRetargetScenario(IPlayerCharacter player) =>
        IsPlayerEffectivelyInCombat(player)
        && IsHardTargetInvalid()
        && HasLiveHostilesNearby(player);

    private static bool IsPlayerInCombat(IPlayerCharacter player) =>
        (player.StatusFlags & StatusFlags.InCombat) != 0;

    private bool IsHardTargetInvalid()
    {
        if (_targetManager.Target is not IBattleNpc raw)
            return true;

        return ResolveEnemyById(raw.GameObjectId) == null;
    }

    private bool HasLiveHostilesNearby(IPlayerCharacter player)
    {
        var engagedTargetId = GetEngagedTargetIdForEnemyCount();
        foreach (var enemy in GetValidEnemies(CombatRetargetMaxRangeY, player))
        {
            if (ShouldIncludeEnemyForTargeting(enemy, engagedTargetId, player))
                return true;
        }

        return false;
    }

    /// <summary>True when the valid held target stays unhittable (out of range or no LoS) past the grace while a reachable hostile exists; reset whenever it is reachable or gone.</summary>
    private bool IsHeldTargetUnreachableWithReachableAlternative(float maxRange, IPlayerCharacter player)
    {
        if (!_configuration.Targeting.RetargetUnreachableTarget
            || !IsPlayerEffectivelyInCombat(player)
            || _targetManager.Target is not IBattleNpc raw)
        {
            _unreachableTargetId = 0;
            return false;
        }

        // Gone, dead or immune is the combat-death path's case.
        var held = ResolveEnemyById(raw.GameObjectId);
        if (held == null || IsHeldTargetReachable(held, maxRange, player))
        {
            _unreachableTargetId = 0;
            return false;
        }

        if (_unreachableTargetId != held.GameObjectId)
        {
            _unreachableTargetId = held.GameObjectId;
            _unreachableSinceMs = _stickyClock.ElapsedMilliseconds;
        }

        var gracePassed = _stickyClock.ElapsedMilliseconds - _unreachableSinceMs >= UnreachableRetargetGraceMs;

        return CombatRetargetPolicy.ShouldRetargetUnreachable(
            featureEnabled: true,
            playerInCombat: true,
            heldTargetIsLivingEnemy: true,
            heldTargetInRange: false,
            gracePassed: gracePassed,
            hasReachableAlternative: HasReachableAlternativeEnemy(held.GameObjectId, maxRange, player));
    }

    /// <summary>Range and line of sight: a boss part on a stacked platform can be in range behind a solid floor.
    /// LoS is tested second as the costlier check; the caller waits out the grace, so a flickering ray cannot bounce the target.</summary>
    private static bool IsHeldTargetReachable(IBattleNpc held, float maxRange, IPlayerCharacter player)
        => IsValidEnemy(held, maxRange, player)
           && HasLineOfSight(player.Position, held.Position);

    private bool HasReachableAlternativeEnemy(ulong excludeId, float maxRange, IPlayerCharacter player)
    {
        var currentTargetId = _targetManager.Target is IBattleNpc ? _targetManager.Target.GameObjectId : 0UL;
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (enemy.GameObjectId == excludeId)
                continue;
            if (ShouldIncludeEnemyForTargeting(enemy, currentTargetId, player))
                return true;
        }

        return false;
    }

    /// <summary>Layer 1: write the game target when the hard target died and live hostiles remain.</summary>
    private void TryAutoRetargetOnCombatDeath(IPlayerCharacter player)
    {
        if (!CombatRetargetPolicy.ShouldSeizeHardTarget(
                isCombatRetargetScenario: IsCombatRetargetScenario(player),
                hasValidUserSelectedEnemy: HasValidUserSelectedEnemy(),
                holdingNonEnemyTarget: IsHoldingNonEnemyTarget(),
                manualControlGraceActive: ManualControlGrace.IsActive))
        {
            return;
        }

        var pickStrategy = CombatRetargetPolicy.ResolveAutoRetargetStrategy(
            _configuration.Targeting.EnemyStrategy);

        var pick = FindEnemyByStrategy(pickStrategy, CombatRetargetMaxRangeY, player);
        if (pick == null)
            return;

        SetGameHardTarget(pick);
    }

    /// <summary>Writes the hard target and the user sticky (gap closer rule 1 reads it).</summary>
    private void SetGameHardTarget(IBattleNpc enemy)
    {
        ManualControlGrace.RecordOwnWrite(enemy.GameObjectId);
        _targetManager.Target = enemy;
        SetUserStickyTarget(enemy.GameObjectId);
    }

    /// <summary>Face recovery (wired to <c>ActionService.FaceTargetOnStuck</c>): hard-target the enemy so auto-face turns to it.</summary>
    public void EnsureHardTarget(ulong enemyGameObjectId)
    {
        if (enemyGameObjectId == 0)
            return;
        if (_targetManager.Target?.GameObjectId == enemyGameObjectId)
            return;
        var enemy = ResolveEnemyById(enemyGameObjectId);
        if (enemy != null)
            SetGameHardTarget(enemy);
    }

    /// <inheritdoc />
    public ulong GetGameHardTargetId() => _targetManager.Target?.GameObjectId ?? 0;

    /// <summary>How far to look for an enemy to swap to when the hard target becomes forbidden.</summary>
    private const float ForbiddenSwapRangeYalms = 25f;

    private ulong _droppedForbiddenId;

    /// <summary>In combat, swaps a hard target the boss engine forbids for an allowed enemy, or drops it, since auto-attacks follow the hard target.
    /// A dropped target returns once allowed and nothing else was targeted. Returns a log line when it changed the target.</summary>
    public string? GuardForbiddenHardTarget(IPlayerCharacter? player, bool inCombat)
    {
        if (player == null || !inCombat)
        {
            _droppedForbiddenId = 0;
            return null;
        }

        RefreshFightHints();
        var hardId = _targetManager.Target?.GameObjectId ?? 0;
        if (FightTargetHints.IsForbidden(hardId, _forbiddenByFight))
        {
            var strategy = _configuration.Targeting.EnemyStrategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget
                ? EnemyTargetingStrategy.LowestHp
                : _configuration.Targeting.EnemyStrategy;
            var name = _targetManager.Target?.Name.TextValue;
            _droppedForbiddenId = hardId;
            if (FindEnemy(strategy, ForbiddenSwapRangeYalms, player) is { } allowed && allowed.GameObjectId != hardId)
            {
                SetGameHardTarget(allowed);
                return $"{name} is forbidden by the boss engine: switched to {allowed.Name.TextValue}.";
            }

            ManualControlGrace.RecordOwnWrite(0);
            _targetManager.Target = null;
            return $"{name} is forbidden by the boss engine: target dropped so auto-attacks stop.";
        }

        if (FightTargetHints.ShouldRestore(hardId, _droppedForbiddenId, _forbiddenByFight))
        {
            var back = ResolveEnemyById(_droppedForbiddenId);
            _droppedForbiddenId = 0;
            if (back == null)
                return null;
            SetGameHardTarget(back);
            return $"{back.Name.TextValue} is no longer forbidden: targeted again.";
        }

        if (hardId != 0)
            _droppedForbiddenId = 0;
        return null;
    }

    /// <inheritdoc />
    public ulong SwapHardTargetForSubmit(ulong gameObjectId)
    {
        var previous = _targetManager.Target?.GameObjectId ?? 0;
        if (gameObjectId == 0 || previous == gameObjectId)
            return previous;

        // SearchById, not ResolveEnemyById: this is for targets the enemy filters drop, such as dead players for the phantom raise.
        var obj = _objectTable.SearchById(gameObjectId);
        if (obj == null)
            return previous;

        ManualControlGrace.RecordOwnWrite(gameObjectId);
        _targetManager.Target = obj;
        return previous;
    }

    /// <inheritdoc />
    public void RestoreHardTargetAfterSubmit(ulong previousId, ulong swappedId)
    {
        // Never clobber a target that changed underneath us mid-swap.
        if (_targetManager.Target?.GameObjectId != swappedId)
            return;

        if (previousId == 0)
        {
            _targetManager.Target = null;
            return;
        }

        var previous = _objectTable.SearchById(previousId);
        if (previous != null)
        {
            ManualControlGrace.RecordOwnWrite(previousId);
            _targetManager.Target = previous;
        }
    }

    private bool ShouldRelaxStrictOnCombatDeath(IPlayerCharacter player) =>
        CombatRetargetPolicy.ShouldRelaxStrictOnCombatDeath(
            _configuration.Targeting.StrictCurrentTargetStrategy,
            _configuration.Targeting.EnemyStrategy,
            IsCombatRetargetScenario(player));

    #endregion

    private bool HasValidUserSelectedEnemy()
    {
        return _targetManager.Target is IBattleNpc enemy
               && ResolveEnemyById(enemy.GameObjectId) != null;
    }

    /// <summary>A hard target that is not an enemy (party member, NPC, object) is deliberate, so auto-retarget leaves it.</summary>
    private bool IsHoldingNonEnemyTarget()
        => _targetManager.Target is not null and not IBattleNpc;

    private void SyncUserStickyFromTargetManager()
    {
        if (_targetManager.Target is not IBattleNpc raw)
            return;

        var resolved = ResolveEnemyById(raw.GameObjectId);
        if (resolved != null)
            SetUserStickyTarget(resolved.GameObjectId);
    }

    private void SetUserStickyTarget(ulong gameObjectId)
    {
        _userStickyTargetGameObjectId = gameObjectId;
        _userStickyTargetLastValidMs = _stickyClock.ElapsedMilliseconds;
    }

    private void TouchUserStickyGrace()
    {
        if (_userStickyTargetGameObjectId != 0)
            _userStickyTargetLastValidMs = _stickyClock.ElapsedMilliseconds;
    }

    private IBattleNpc? ResolveUserStickyTarget()
    {
        if (_userStickyTargetGameObjectId == 0)
            return null;

        if (_stickyClock.ElapsedMilliseconds - _userStickyTargetLastValidMs > StickyTargetGraceMs)
        {
            _userStickyTargetGameObjectId = 0;
            return null;
        }

        return ResolveEnemyById(_userStickyTargetGameObjectId);
    }

    private IBattleNpc? ResolveEnemyById(ulong gameObjectId)
    {
        if (gameObjectId == 0)
            return null;

        var obj = _objectTable.SearchById(gameObjectId);
        if (obj is not IBattleNpc enemy || !IsStillValid(enemy))
            return null;

        return enemy;
    }

    /// <summary>Strategy pick when present, else the user sticky; strategy picks never enter the sticky slot.</summary>
    private IBattleNpc? ApplyStickyFallback(IBattleNpc? resolved)
    {
        SyncUserStickyFromTargetManager();

        if (resolved != null)
            return resolved;

        var sticky = ResolveUserStickyTarget();
        if (sticky != null)
            TouchUserStickyGrace();
        return sticky;
    }

    /// <summary>Keeps the explicit target through a transient range-check failure while it matches the sticky within the grace.</summary>
    private IBattleNpc? TryRecoverActionTargetFromStickyGrace(
        uint actionId,
        IPlayerCharacter player,
        EnemyTargetingStrategy strategy)
    {
        var explicitEnemy = strategy switch
        {
            EnemyTargetingStrategy.CurrentTarget => ResolveEnemyById(_targetManager.Target?.GameObjectId ?? 0),
            EnemyTargetingStrategy.FocusTarget => ResolveEnemyById(_targetManager.FocusTarget?.GameObjectId ?? 0),
            _ => null,
        };

        if (explicitEnemy == null)
            return null;

        if (IsActionInRange(actionId, player, explicitEnemy))
            return explicitEnemy;

        return TryStickyActionRangeGrace(explicitEnemy) ? explicitEnemy : null;
    }

    /// <summary>Keeps the sticky target through transient <see cref="IsActionInRange"/> failures when no in-range enemy was found.</summary>
    private IBattleNpc? TryRecoverStickyOnTransientActionRangeFail(uint actionId, IPlayerCharacter player)
    {
        var sticky = ResolveUserStickyTarget();
        if (sticky == null)
            return null;

        if (IsActionInRange(actionId, player, sticky))
            return null;

        TouchUserStickyGrace();
        return sticky;
    }

    /// <summary>Aggregate strategies: fall back to the sticky target when it is in action range.</summary>
    private IBattleNpc? TryRecoverUserStickyForAggregateStrategy(
        EnemyTargetingStrategy strategy,
        uint actionId,
        IPlayerCharacter player)
    {
        if (strategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget)
            return null;

        var sticky = ResolveUserStickyTarget();
        if (sticky == null || !IsActionInRange(actionId, player, sticky))
            return null;

        TouchUserStickyGrace();
        return sticky;
    }

    /// <summary>True when the enemy is the sticky target within the grace window; refreshes the grace.</summary>
    private bool TryStickyActionRangeGrace(IBattleNpc enemy)
    {
        if (_userStickyTargetGameObjectId == 0 || enemy.GameObjectId != _userStickyTargetGameObjectId)
            return false;

        if (_stickyClock.ElapsedMilliseconds - _userStickyTargetLastValidMs > StickyTargetGraceMs)
            return false;

        if (ResolveEnemyById(enemy.GameObjectId) == null)
            return false;

        TouchUserStickyGrace();
        return true;
    }

    private IBattleNpc? FindEnemyByActionStrategy(EnemyTargetingStrategy strategy, uint actionId, IPlayerCharacter player)
    {
        return strategy switch
        {
            EnemyTargetingStrategy.LowestHp => FindLowestHpEnemyForAction(actionId, player),
            EnemyTargetingStrategy.HighestHp => FindHighestHpEnemyForAction(actionId, player),
            EnemyTargetingStrategy.Nearest => FindNearestEnemyForAction(actionId, player),
            EnemyTargetingStrategy.TankAssist => FindTankTargetForAction(actionId, player),
            EnemyTargetingStrategy.CurrentTarget => FindCurrentTargetForAction(actionId, player),
            EnemyTargetingStrategy.FocusTarget => FindFocusTargetForAction(actionId, player),
            _ => FindLowestHpEnemyForAction(actionId, player)
        };
    }

    private IBattleNpc? FindLowestHpEnemyForAction(uint actionId, IPlayerCharacter player)
    {
        IBattleNpc? best = null;
        uint lowestHp = uint.MaxValue;
        foreach (var candidate in GetActionCandidates(player))
        {
            if (!IsActionInRange(actionId, player, candidate)) continue;
            if (candidate.CurrentHp < lowestHp)
            {
                lowestHp = candidate.CurrentHp;
                best = candidate;
            }
        }
        return best;
    }

    private IBattleNpc? FindHighestHpEnemyForAction(uint actionId, IPlayerCharacter player)
    {
        IBattleNpc? best = null;
        uint highestHp = 0;
        foreach (var candidate in GetActionCandidates(player))
        {
            if (!IsActionInRange(actionId, player, candidate)) continue;
            if (candidate.CurrentHp > highestHp)
            {
                highestHp = candidate.CurrentHp;
                best = candidate;
            }
        }
        return best;
    }

    private IBattleNpc? FindNearestEnemyForAction(uint actionId, IPlayerCharacter player)
    {
        IBattleNpc? best = null;
        float nearestDist = float.MaxValue;
        var playerPos = player.Position;
        foreach (var candidate in GetActionCandidates(player))
        {
            if (!IsActionInRange(actionId, player, candidate)) continue;
            var dist = Vector3.DistanceSquared(playerPos, candidate.Position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                best = candidate;
            }
        }
        return best;
    }

    private IBattleNpc? FindTankTargetForAction(uint actionId, IPlayerCharacter player)
    {
        foreach (var member in _partyList)
        {
            if (member.GameObject is not IBattleChara chara) continue;
            if (!TankJobIds.Contains(chara.ClassJob.RowId)) continue;
            var targetId = chara.TargetObjectId;
            if (targetId is 0 or 0xE0000000) continue;
            var target = _objectTable.SearchById(targetId);
            if (target is IBattleNpc enemy && IsStillValid(enemy) && IsActionInRange(actionId, player, enemy))
                return enemy;
        }
        return null;
    }

    private IBattleNpc? FindCurrentTargetForAction(uint actionId, IPlayerCharacter player)
    {
        var resolved = ResolveEnemyById(_targetManager.Target?.GameObjectId ?? 0);
        if (resolved == null)
            return null;

        if (IsActionInRange(actionId, player, resolved))
            return resolved;

        return TryStickyActionRangeGrace(resolved) ? resolved : null;
    }

    private IBattleNpc? FindFocusTargetForAction(uint actionId, IPlayerCharacter player)
    {
        var resolved = ResolveEnemyById(_targetManager.FocusTarget?.GameObjectId ?? 0);
        if (resolved == null)
            return null;

        if (IsActionInRange(actionId, player, resolved))
            return resolved;

        return TryStickyActionRangeGrace(resolved) ? resolved : null;
    }

    /// <summary>Battle NPCs within a 15 y pre-filter, enough for melee against large boss hitboxes.</summary>
    private IEnumerable<IBattleNpc> GetActionCandidates(IPlayerCharacter player)
    {
        // The fight's never-attack list applies here too, since these scans skip IsStillValid.
        RefreshFightHints();
        foreach (var obj in _objectTable)
        {
            if (obj.ObjectKind != ObjectKind.BattleNpc) continue;
            if (!obj.IsTargetable) continue;
            if (obj.IsDead) continue;
            if (obj.CurrentDistance > 15) continue;
            if (obj is not IBattleNpc npc) continue;
            if (!EnemyAttackability.IsHostileBattleNpcKind(npc)) continue;
            // The attackability probe is required: story-ally NPCs are BattleNpcs with SubKind 0 and pass the kind filter.
            if (!EnemyAttackability.IsPlayerAttackable(npc)) continue;
            if (FightTargetHints.IsForbidden(npc.GameObjectId, _forbiddenByFight)) continue;
            if (_configuration.Targeting.EnableInvulnerabilityFiltering &&
                HasInvulnerabilityStatus(npc))
                continue;
            yield return npc;
        }
    }

    /// <summary>The game's GetActionInRangeOrLoS: result 0 is in range with LoS, 565 is in range but facing away.</summary>
    private static unsafe bool IsActionInRange(uint actionId, IGameObject player, IGameObject target)
    {
        try
        {
            var playerStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)player.Address;
            var targetStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)target.Address;
            if (playerStruct == null || targetStruct == null) return false;
            var result = ActionManager.GetActionInRangeOrLoS(actionId, playerStruct, targetStruct);
            return result is 0 or 565;
        }
        catch
        {
            return false;
        }
    }

    private IBattleNpc? FindEnemyByStrategy(EnemyTargetingStrategy strategy, float maxRange, IPlayerCharacter player)
    {
        // The fight's priority list beats every automatic strategy; an explicit current or focus target is left to the user.
        if (strategy is not (EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget))
        {
            RefreshFightHints();
            if (_preferredByFight.Length > 0)
            {
                var currentTargetId = _targetManager.Target is IBattleNpc ? _targetManager.Target.GameObjectId : 0UL;
                var preferred = FightTargetHints.FirstPreferred(_preferredByFight, id =>
                    TryResolveValidEnemyInRange(id, maxRange, player) is { } e && ShouldIncludeEnemyForTargeting(e, currentTargetId, player) ? e : null);
                if (preferred != null)
                    return preferred;
            }
        }

        return strategy switch
        {
            EnemyTargetingStrategy.LowestHp => FindLowestHpEnemy(maxRange, player),
            EnemyTargetingStrategy.HighestHp => FindHighestHpEnemy(maxRange, player),
            EnemyTargetingStrategy.Nearest => FindNearestEnemy(maxRange, player),
            EnemyTargetingStrategy.TankAssist => FindTankTarget(maxRange, player),
            EnemyTargetingStrategy.CurrentTarget => FindCurrentTarget(maxRange, player),
            EnemyTargetingStrategy.FocusTarget => FindFocusTarget(maxRange, player),
            _ => FindLowestHpEnemy(maxRange, player)
        };
    }

    private IBattleNpc? FindLowestHpEnemy(float maxRange, IPlayerCharacter player)
    {
        IBattleNpc? best = null;
        uint lowestHp = uint.MaxValue;
        var currentTargetId = _targetManager.Target is IBattleNpc ? _targetManager.Target.GameObjectId : 0UL;

        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!ShouldIncludeEnemyForTargeting(enemy, currentTargetId, player))
                continue;

            if (enemy.CurrentHp < lowestHp)
            {
                lowestHp = enemy.CurrentHp;
                best = enemy;
            }
        }

        return best;
    }

    private IBattleNpc? FindHighestHpEnemy(float maxRange, IPlayerCharacter player)
    {
        IBattleNpc? best = null;
        uint highestHp = 0;
        var currentTargetId = _targetManager.Target is IBattleNpc ? _targetManager.Target.GameObjectId : 0UL;

        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!ShouldIncludeEnemyForTargeting(enemy, currentTargetId, player))
                continue;

            if (enemy.CurrentHp > highestHp)
            {
                highestHp = enemy.CurrentHp;
                best = enemy;
            }
        }

        return best;
    }

    private IBattleNpc? FindNearestEnemy(float maxRange, IPlayerCharacter player)
    {
        IBattleNpc? best = null;
        float nearestDist = float.MaxValue;
        var playerPos = player.Position;
        var currentTargetId = _targetManager.Target is IBattleNpc ? _targetManager.Target.GameObjectId : 0UL;

        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            if (!ShouldIncludeEnemyForTargeting(enemy, currentTargetId, player))
                continue;

            var dist = Vector3.DistanceSquared(playerPos, enemy.Position);
            if (dist < nearestDist)
            {
                nearestDist = dist;
                best = enemy;
            }
        }

        return best;
    }

    private IBattleNpc? FindTankTarget(float maxRange, IPlayerCharacter player)
    {
        foreach (var member in _partyList)
        {
            if (member.GameObject is not IBattleChara chara)
                continue;

            if (!TankJobIds.Contains(chara.ClassJob.RowId))
                continue;

            var targetId = chara.TargetObjectId;
            if (targetId is 0 or 0xE0000000)
                continue;

            // IsStillValid as well: the tank may be hitting something the fight forbids.
            var target = _objectTable.SearchById(targetId);
            if (target is IBattleNpc enemy && IsStillValid(enemy) && IsValidEnemy(enemy, maxRange, player))
                return enemy;
        }

        return null;
    }

    private IBattleNpc? FindCurrentTarget(float maxRange, IPlayerCharacter player)
    {
        var resolved = ResolveEnemyById(_targetManager.Target?.GameObjectId ?? 0);
        if (resolved != null && IsValidEnemy(resolved, maxRange, player))
            return resolved;

        return null;
    }

    private IBattleNpc? FindFocusTarget(float maxRange, IPlayerCharacter player)
    {
        var resolved = ResolveEnemyById(_targetManager.FocusTarget?.GameObjectId ?? 0);
        if (resolved != null && IsValidEnemy(resolved, maxRange, player))
            return resolved;

        return null;
    }

    /// <summary>Valid enemies in range from an id cache; each entry is re-resolved through the ObjectTable.</summary>
    private IEnumerable<IBattleNpc> GetValidEnemies(
        float maxRange,
        IPlayerCharacter player,
        bool applyLineOfSightFilter = true)
    {
        var cacheAge = _cacheTimer.ElapsedMilliseconds;
        if (_cachedEnemyIds.Count > 0 &&
            cacheAge < _configuration.Targeting.TargetCacheTtlMs &&
            Math.Abs(_lastCacheRange - maxRange) < 0.1f &&
            _lastScanApplyLineOfSight == applyLineOfSightFilter)
        {
            var yieldedFromCache = false;
            for (var i = _cachedEnemyIds.Count - 1; i >= 0; i--)
            {
                var enemy = TryResolveValidEnemyInRange(_cachedEnemyIds[i], maxRange, player, applyLineOfSightFilter);
                if (enemy == null)
                    _cachedEnemyIds.RemoveAt(i);
                else
                {
                    yieldedFromCache = true;
                    yield return enemy;
                }
            }

            if (yieldedFromCache)
                yield break;
        }

        _cachedEnemyIds.Clear();
        _lastCacheRange = maxRange;
        _lastScanApplyLineOfSight = applyLineOfSightFilter;
        _cacheTimer.Restart();

        var playerPos = player.Position;
        var maxRangeYalms = (byte)Math.Ceiling(maxRange);

        foreach (var obj in _objectTable)
        {
            if (obj.ObjectKind != ObjectKind.BattleNpc)
                continue;

            if (!obj.IsTargetable || obj.IsDead)
                continue;

            if (obj.CurrentDistance > maxRangeYalms + (int)Math.Ceiling(obj.HitboxRadius))
                continue;

            if (obj is not IBattleNpc npc)
                continue;

            if (!PassesEnemyInRangeFilters(npc, maxRange, player, playerPos, applyLineOfSightFilter))
                continue;

            _cachedEnemyIds.Add(npc.GameObjectId);
            yield return npc;
        }
    }

    private IBattleNpc? TryResolveValidEnemyInRange(
        ulong gameObjectId,
        float maxRange,
        IPlayerCharacter player,
        bool applyLineOfSightFilter = true)
    {
        var obj = _objectTable.SearchById(gameObjectId);
        if (obj is not IBattleNpc npc || !IsStillValid(npc))
            return null;

        return PassesEnemyInRangeFilters(npc, maxRange, player, player.Position, applyLineOfSightFilter)
            ? npc
            : null;
    }

    private bool PassesEnemyInRangeFilters(
        IBattleNpc npc,
        float maxRange,
        IPlayerCharacter player,
        Vector3 playerPos,
        bool applyLineOfSightFilter = true)
    {
        if (!EnemyAttackability.IsHostileBattleNpcKind(npc))
            return false;

        var effectiveRange = maxRange + npc.HitboxRadius + player.HitboxRadius;
        if (Vector3.DistanceSquared(playerPos, npc.Position) > effectiveRange * effectiveRange)
            return false;

        if (applyLineOfSightFilter
            && _configuration.Targeting.EnableLineOfSightFiltering
            && !HasLineOfSight(playerPos, npc.Position))
            return false;

        if (_configuration.Targeting.EnableInvulnerabilityFiltering &&
            HasInvulnerabilityStatus(npc))
            return false;

        if (!EnemyAttackability.IsPlayerAttackable(npc))
            return false;

        return true;
    }

    /// <summary>Filters for targeted AoE pack counting around an acquired anchor; no LoS check.</summary>
    private bool PassesEnemyNearPointFilters(
        IBattleNpc npc,
        Vector3 centerPos,
        IBattleNpc anchor,
        float radius,
        Vector3 playerPos)
    {
        if (!EnemyAttackability.IsHostileBattleNpcKind(npc))
            return false;

        if (!DistanceHelper.IsWithinTargetCircleAoE(centerPos, npc.Position, radius, npc.HitboxRadius))
            return false;


        if (_configuration.Targeting.EnableInvulnerabilityFiltering &&
            HasInvulnerabilityStatus(npc))
            return false;

        if (!EnemyAttackability.IsPlayerAttackable(npc))
            return false;

        return true;
    }

    private static bool IsValidEnemy(IBattleNpc enemy, float maxRange, IPlayerCharacter player)
    {
        if (!enemy.IsTargetable || enemy.IsDead)
            return false;

        if (!EnemyAttackability.IsHostileBattleNpcKind(enemy))
            return false;

        if (!EnemyAttackability.IsPlayerAttackable(enemy))
            return false;

        return DistanceHelper.IsInRange(player.Position, enemy.Position, maxRange + enemy.HitboxRadius + player.HitboxRadius);
    }

    private bool IsPlayerEffectivelyInCombat(IPlayerCharacter player) =>
        EnemyEngagementPolicy.IsPlayerEffectivelyInCombat(player, _configuration, _partyList, _objectTable);

    private bool ShouldIncludeEnemyForTargeting(IBattleNpc enemy, ulong currentTargetId, IPlayerCharacter player) =>
        EnemyEngagementPolicy.ShouldIncludeEnemyForTargeting(
            enemy,
            currentTargetId,
            IsPlayerEffectivelyInCombat(player),
            OurSide(player));

    private bool IsStillValid(IBattleNpc enemy)
    {
        if (!enemy.IsTargetable || enemy.IsDead)
            return false;

        // Every resolve path (current, focus, sticky, cache) comes through here, so the forbidden list is checked here.
        RefreshFightHints();
        if (FightTargetHints.IsForbidden(enemy.GameObjectId, _forbiddenByFight))
            return false;

        // Never resolve a friendly NPC, so no path can hard-target one.
        if (!EnemyAttackability.IsHostileBattleNpcKind(enemy))
            return false;

        return EnemyAttackability.IsPlayerAttackable(enemy);
    }

    // LoS ray, in yalms: from eye height to enemy chest height, stopping short of the target's own collision.
    private const float LineOfSightPlayerEyeOffsetY = 1.8f;

    private const float LineOfSightEnemyChestOffsetY = 1.5f;

    private const float LineOfSightRayStopShortYalms = 0.75f;

    private static unsafe bool HasLineOfSight(Vector3 playerPos, Vector3 enemyPos)
    {
        try
        {
            var eyePos = playerPos with { Y = playerPos.Y + LineOfSightPlayerEyeOffsetY };
            var targetPos = enemyPos with { Y = enemyPos.Y + LineOfSightEnemyChestOffsetY };
            var direction = targetPos - eyePos;
            var distance = direction.Length();
            if (distance < 0.01f)
                return true;

            direction /= distance;
            var castDistance = Math.Max(0f, distance - LineOfSightRayStopShortYalms);
            return !BGCollisionModule.RaycastMaterialFilter(eyePos, direction, out _, castDistance);
        }
        catch
        {
            // BGCollision unavailable (loading screen): assume LoS.
            return true;
        }
    }

    private static float GetDotDuration(IBattleChara target, uint statusId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == statusId)
                return status.RemainingTime;
        }
        return 0f;
    }

    /// <summary>Known invulnerability statuses: boss phase transitions, invulnerable adds, untouchable objects.</summary>
    private static bool HasInvulnerabilityStatus(IBattleNpc npc)
    {
        if (npc.StatusList == null)
            return false;

        foreach (var status in npc.StatusList)
        {
            if (FFXIVConstants.EnemyInvulnerabilityStatusIds.Contains(status.StatusId))
                return true;
        }

        return false;
    }


    /// <inheritdoc />
    public (IBattleNpc? target, int hitCount, float optimalAngle) FindBestConeAoETarget(
        float coneHalfAngle, float radius, float maxRange, IPlayerCharacter player)
    {
        if (IsDamageTargetingPaused())
            return (null, 0, 0f);

        // Filter candidates by the ability's effect range, not the rotation's targeting range.
        var candidateRange = MathF.Max(radius, maxRange);
        FillAoEWorkListWithOurFight(candidateRange, player);

        if (_aoeWorkList.Count == 0) return (null, 0, 0f);
        if (_aoeWorkList.Count == 1)
        {
            var dx = _aoeWorkList[0].Position.X - player.Position.X;
            var dz = _aoeWorkList[0].Position.Z - player.Position.Z;
            return (_aoeWorkList[0], 1, MathF.Atan2(dx, dz));
        }

        int bestCount = 0;
        float bestAngle = 0f;
        IBattleNpc? bestTarget = null;
        var playerPos = player.Position;

        // Aim at each enemy in turn and count the others inside; the game auto-faces only targets.
        foreach (var candidate in _aoeWorkList)
        {
            var dx = candidate.Position.X - playerPos.X;
            var dz = candidate.Position.Z - playerPos.Z;
            var aimAngle = MathF.Atan2(dx, dz);

            var count = 0;
            foreach (var e in _aoeWorkList)
            {
                var edx = e.Position.X - playerPos.X;
                var edz = e.Position.Z - playerPos.Z;
                var dist = MathF.Sqrt(edx * edx + edz * edz);
                if (dist - e.HitboxRadius > radius) continue;

                var angleToE = MathF.Atan2(edx, edz);
                var diff = NormalizeAngle(angleToE - aimAngle);
                if (MathF.Abs(diff) <= coneHalfAngle)
                    count++;
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestAngle = aimAngle;
                bestTarget = candidate;
            }
        }

        return (bestTarget, bestCount, bestAngle);
    }

    /// <inheritdoc />
    public (IBattleNpc? target, int hitCount, float optimalAngle) FindBestLineAoETarget(
        float lineWidth, float length, float maxRange, IPlayerCharacter player)
    {
        if (IsDamageTargetingPaused())
            return (null, 0, 0f);

        // Filter candidates by the ability's effect range, not the rotation's targeting range.
        var candidateRange = MathF.Max(length, maxRange);
        FillAoEWorkListWithOurFight(candidateRange, player);

        if (_aoeWorkList.Count == 0) return (null, 0, 0f);
        if (_aoeWorkList.Count == 1)
        {
            var dx = _aoeWorkList[0].Position.X - player.Position.X;
            var dz = _aoeWorkList[0].Position.Z - player.Position.Z;
            return (_aoeWorkList[0], 1, MathF.Atan2(dx, dz));
        }

        int bestCount = 0;
        float bestAngle = 0f;
        IBattleNpc? bestTarget = null;
        var playerPos = player.Position;
        var halfWidth = lineWidth * 0.5f;

        // Aim at each enemy in turn and count the others inside; the game auto-faces only targets.
        foreach (var candidate in _aoeWorkList)
        {
            var dx = candidate.Position.X - playerPos.X;
            var dz = candidate.Position.Z - playerPos.Z;
            var aimAngle = MathF.Atan2(dx, dz);
            var sinH = MathF.Sin(aimAngle);
            var cosH = MathF.Cos(aimAngle);

            var count = 0;
            foreach (var e in _aoeWorkList)
            {
                var edx = e.Position.X - playerPos.X;
                var edz = e.Position.Z - playerPos.Z;

                var forward = edx * sinH + edz * cosH;
                var lateral = edx * cosH - edz * sinH;

                if (forward >= -e.HitboxRadius
                    && forward <= length + e.HitboxRadius
                    && MathF.Abs(lateral) <= halfWidth + e.HitboxRadius)
                    count++;
            }

            if (count > bestCount)
            {
                bestCount = count;
                bestAngle = aimAngle;
                bestTarget = candidate;
            }
        }

        return (bestTarget, bestCount, bestAngle);
    }

    private static float NormalizeAngle(float angle)
    {
        while (angle > MathF.PI) angle -= 2f * MathF.PI;
        while (angle < -MathF.PI) angle += 2f * MathF.PI;
        return angle;
    }
}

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

/// <summary>
/// Centralized targeting service with optimized filtering, caching, and multiple strategies.
/// </summary>
public sealed class TargetingService : ITargetingService
{
    private readonly IObjectTable _objectTable;
    private readonly IPartyList _partyList;
    private readonly ITargetManager _targetManager;
    private readonly Configuration _configuration;
    private readonly Daedalus.Services.Combat.ITimeToKillService? _timeToKillService;

    // Cache of enemy GameObjectIds in range — re-resolved via ObjectTable each use (no stale IBattleNpc refs).
    private readonly List<ulong> _cachedEnemyIds = new(32);
    private readonly Stopwatch _cacheTimer = new();
    private float _lastCacheRange;
    private bool _lastScanApplyLineOfSight = true;

    // Reusable work list for AoE target methods (all called from game thread)
    private readonly List<IBattleNpc> _aoeWorkList = new();
    private readonly List<AoEAnchorPolicy.Candidate> _aoeCandidates = new();
    private readonly List<AoEAnchorPolicy.Bystander> _aoeBystanders = new();

    // User-selected target sticky — GameObjectId only, re-resolved via ObjectTable.
    // Set exclusively from <see cref="ITargetManager.Target"/> (never from FindEnemy strategy picks)
    // so LowestHp/AoE candidate cycling cannot thrash the ID during multi-mob fights.
    private const int StickyTargetGraceMs = 400;
    // Max range for combat-death auto-retarget and live-hostile detection (matches tank engage pass).
    private const float CombatRetargetMaxRangeY = 25f;

    private ulong _userStickyTargetGameObjectId;
    private long _userStickyTargetLastValidMs;
    private readonly Stopwatch _stickyClock = new();

    // Unreachable-target retarget (split-boss recovery): how long the followed target must stay
    // continuously out of effective range before we switch to a reachable hostile. Short enough to
    // recover quickly, long enough to ignore knockbacks / mid-approach blips.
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

    /// <summary>
    /// Returns true when damage targeting should be suppressed because the player has
    /// intentionally dropped their target and <see cref="Config.TargetingConfig.PauseWhenNoTarget"/> is on.
    /// A dead hard target during active combat with live hostiles nearby is NOT treated as
    /// an intentional drop — see combat retarget (Layer 1/2).
    /// </summary>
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

    /// <summary>
    /// Finds an enemy target using the specified strategy.
    /// </summary>
    /// <param name="strategy">Targeting strategy to use.</param>
    /// <param name="maxRange">Maximum range in yalms.</param>
    /// <param name="player">Current player character.</param>
    /// <returns>Best target according to strategy, or null if none found.</returns>
    public IBattleNpc? FindEnemy(EnemyTargetingStrategy strategy, float maxRange, IPlayerCharacter player)
    {
        PrepareDamageTargeting(player);

        // Hard pause: player has no target and PauseWhenNoTarget is on. Covers gaze mechanics.
        if (IsDamageTargetingPaused())
            return null;

        // Try primary strategy
        var target = FindEnemyByStrategy(strategy, maxRange, player);

        // If TankAssist fails and fallback is enabled, try LowestHp
        if (target == null && strategy == EnemyTargetingStrategy.TankAssist && _configuration.Targeting.UseTankAssistFallback)
        {
            target = FindEnemyByStrategy(EnemyTargetingStrategy.LowestHp, maxRange, player);
        }

        // If CurrentTarget/FocusTarget fails, fall back to LowestHp — unless strict mode
        // is on, in which case an explicit-target strategy with no target stays empty
        // (prevents auto-retargeting when the player is trying to stop attacking)
        if (target == null && strategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget
            && (!_configuration.Targeting.StrictCurrentTargetStrategy
                || ShouldRelaxStrictOnCombatDeath(player)))
        {
            target = FindEnemyByStrategy(EnemyTargetingStrategy.LowestHp, maxRange, player);
        }

        // Split-boss / unreachable-target recovery: the followed enemy is a valid living hostile we
        // cannot hit — out of reach, or in range behind a wall or floor — while a reachable hostile
        // exists. Switch to the reachable one and write it as the HARD target so auto-face turns to
        // it and the player stops staring at a boss part they can never damage.
        //
        // Deliberately NOT gated on `target == null`. Field 2026-08-07, Shinryu's stacked platforms:
        // the strategy happily returned the reachable lower boss section, so `target` was non-null
        // and this whole branch was skipped — leaving the rotation quietly hitting the lower part
        // while the hard target stayed locked on the unreachable upper one. Writing the hard target
        // is the entire point of this recovery, and it is needed most in exactly the case where the
        // strategy already found something.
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

    /// <summary>
    /// Finds an enemy that needs DoT applied or refreshed. Respects the configured
    /// <see cref="EnemyTargetingStrategy"/> — on explicit strategies (CurrentTarget,
    /// FocusTarget) the DoT will never spill onto enemies the player did not pick.
    /// On aggregate strategies (LowestHp, HighestHp, Nearest, TankAssist) the DoT
    /// still goes to the strategy's chosen enemy, but only if that enemy actually
    /// needs the DoT applied or refreshed.
    /// </summary>
    /// <param name="dotStatusId">Status ID to check for (Aero/Dia variant).</param>
    /// <param name="refreshThreshold">Seconds remaining before DoT should be refreshed.</param>
    /// <param name="maxRange">Maximum range in yalms.</param>
    /// <param name="player">Current player character.</param>
    /// <returns>Enemy needing DoT under the current strategy, or null.</returns>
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
        // Hard pause: player has no target — don't DoT anything.
        if (IsDamageTargetingPaused())
            return null;

        var strategy = _configuration.Targeting.EnemyStrategy;

        // Explicit-target strategies: only consider the player's selected target/focus,
        // never spread DoT to unrelated enemies. This is the "smart DoT" safety fix —
        // hitting an add that isn't supposed to take damage (reflect, vulnerability down,
        // damage debuff) breaks fights, so honor player intent here.
        if (strategy is EnemyTargetingStrategy.CurrentTarget or EnemyTargetingStrategy.FocusTarget)
        {
            var explicitTarget = strategy == EnemyTargetingStrategy.CurrentTarget
                ? _targetManager.Target as IBattleNpc
                : _targetManager.FocusTarget as IBattleNpc;

            if (explicitTarget == null || !IsStillValid(explicitTarget))
                return null;

            if (!DistanceHelper.IsInRange(player.Position, explicitTarget.Position, maxRange + explicitTarget.HitboxRadius + player.HitboxRadius))
                return null;

            // RSR TimeToKill parity: never spend a DoT on a target about to die.
            if (DotTtkGate.ShouldSkip(_timeToKillService, _configuration.Targeting, explicitTarget.GameObjectId, minTimeToKillSeconds))
                return null;

            return GetDotDuration(explicitTarget, dotStatusId) < refreshThreshold
                ? NoteDotPick(explicitTarget, "explicit target", player)
                : null;
        }

        // Aggregate strategies: pick the strategy's best enemy, but only DoT it if it
        // actually needs the DoT. This prevents the old behavior of scanning every
        // in-combat enemy and targeting whichever had the lowest DoT duration.
        IBattleNpc? strategyTarget = strategy switch
        {
            EnemyTargetingStrategy.TankAssist => FindEnemyByStrategy(strategy, maxRange, player),
            EnemyTargetingStrategy.Nearest => FindEnemyByStrategy(strategy, maxRange, player),
            EnemyTargetingStrategy.HighestHp => FindEnemyByStrategy(strategy, maxRange, player),
            _ => FindEnemyByStrategy(EnemyTargetingStrategy.LowestHp, maxRange, player)
        };

        // RSR TimeToKill parity: never spend a DoT on a target about to die. Especially relevant
        // on the LowestHp default strategy, which otherwise prefers exactly the dying mobs.
        if (strategyTarget != null
            && !DotTtkGate.ShouldSkip(_timeToKillService, _configuration.Targeting, strategyTarget.GameObjectId, minTimeToKillSeconds)
            && GetDotDuration(strategyTarget, dotStatusId) < refreshThreshold)
            return NoteDotPick(strategyTarget, strategy.ToString(), player);

        // The strategy's pick is dying or already dotted: put the DoT on another enemy in the fight that
        // still needs it and will live long enough (RSR parity — its DoTs go on any hostile that needs the
        // status). Stopping at the strategy's pick left whole trash packs undotted: under Tank Assist the
        // party burns the tank's target, its time-to-kill drops under the cutoff, and nothing else was
        // considered (Saar, Astrologian, Holminster Switch, 2026-10-05). Only enemies attacking our side —
        // never an unpulled mob, never a stranger's.
        return FindDotSpreadTarget(dotStatusId, refreshThreshold, maxRange, player, strategyTarget, minTimeToKillSeconds);
    }

    /// <summary>
    /// Writes down a DoT pick that is not attacking our side — the only kind that can pull a mob — with the
    /// rule that chose it and what let it through. Identical lines coalesce in the debug log.
    /// </summary>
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

    /// <summary>
    /// The enemy to spread a DoT to: attacking our side, missing the DoT (or about to lose it), not dying
    /// within the DoT time-to-kill cutoff — the one expected to live longest.
    /// </summary>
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

    /// <summary>
    /// Counts the number of valid enemies within the specified radius of the player.
    /// Used for AoE damage decisions (e.g., Holy when 3+ enemies).
    /// </summary>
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
        // Game's enmity ("hater") list: entities with aggro on the local player specifically.
        // Unlike the engaged/hostile scan, this never matches mobs fighting someone else, so
        // automation cleanup can't steal targets or open on a stranger's pull.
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
        // Nameplate icon != 0 means the game has tagged this mob as belonging to the player's
        // active quest / levequest / treasure hunt (RSR parity: ObjectHelper.GetNamePlateIcon).
        // The authoritative "these are the mobs the quest wants dead" signal — no quest-data
        // lookup needed, and it never flags unrelated ambient mobs.
        //
        // Known ids (RSR's decode): 60092 hunt log, 60094 treasure mob, 60096 relic weapon,
        // 60097 hunt bill, 60098 Crescent, 71244 leve, 71204/71144/71224/71344 quests.
        // Field 2026-08-02: 60099 observed on North Horn field mobs (Turali Ratel, Chirwagur
        // Engraver) — one past RSR's "Crescent" id and not in their catalog. Carriers dropped
        // phantom dispellers during Gerolt's delivery quest, so it LOOKS like the Crescent
        // quest-drop marker, but that is two samples, not a decode. Any-nonzero already
        // includes it here.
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
        // Nearest valid hostile in range that is NOT already focused on us — a pull/gather candidate.
        // Unlike FindEnemyNotTargetingPlayer this does NOT require the mob to be engaged yet, so it also
        // grabs idle packs the tank is moving toward (wall-to-wall gathering).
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

    /// <summary>
    /// A mob on a player outside our side that we have not targeted ourselves: somebody else's fight.
    /// Our own hard target is always deliberate.
    /// </summary>
    private bool IsStrangersMob(IBattleNpc enemy, Func<ulong, bool> isOurSide)
        => enemy.GameObjectId != _targetManager.Target?.GameObjectId
           && EnemyEngagementPolicy.IsFightingStranger(enemy, isOurSide, id => _objectTable.SearchById(id));

    /// <summary>
    /// "Is this object one of the fleet's toons?", answered by the LAN roster. Null while the LAN
    /// coordinator is off, and then no mob counts as loose.
    /// </summary>
    public Func<ulong, bool>? FleetToonResolver { get; set; }

    /// <inheritdoc />
    public IBattleNpc? FindLooseEnemyOnAlly(float maxRange, IPlayerCharacter player, Func<ulong, bool>? skip = null)
    {
        // Only for the fleet's own toons. A duty-finder party member, a Trust ally or a stranger is
        // not picked up for, so the pickup stays out of ordinary duty runs.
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
            // Part of the pull (engaged/hostile) but not yet on us — a tag candidate.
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

    /// <summary>
    /// "Is this object on our side?" for the engagement policy, resolved against the live object table.
    /// Alliance members only count when the alliance setting is on.
    /// </summary>
    private Func<ulong, bool> OurSide(IPlayerCharacter player)
    {
        return EnemyEngagementPolicy.OurSideResolver(
            player.GameObjectId,
            EnemyEngagementPolicy.IncludesAlliance(_configuration),
            id => _objectTable.SearchById(id),
            eid => _objectTable.SearchByEntityId(eid));
    }

    /// <param name="radius">Radius in yalms to check.</param>
    /// <param name="player">Current player character.</param>
    /// <returns>Number of valid enemies within radius.</returns>
    public int CountEnemiesInRange(float radius, IPlayerCharacter player)
    {
        // Count only enemies that are engaged or hostile — passive mobs in nearby packs
        // must not inflate AoE thresholds before they're pulled.
        // No LoS raycast (matches PassesEnemyNearPointFilters): PBAoE isn't body/prop-blocked,
        // and the raycast flickers at pack edges — caught making SCH alternate Art of War with
        // single-target Broil mid-pack because the count dipped below the AoE threshold.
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

        // The scan is run to its end: it fills the enemy cache as it goes, and stopping at the first
        // hit would leave a short list behind for the next reader.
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

    /// <summary>
    /// A mob in no fight at all, which an area attack must not touch (<see cref="IdleSplashPolicy"/>). Only
    /// asked of valid, attackable hostiles — the scans hand over nothing else.
    /// </summary>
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
        // Same engaged/hostile filter as CountEnemiesInRange — feeds pack time-to-kill estimates
        // (e.g. MCH Queen hold), so passive unpulled packs must not inflate the total.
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

        // Pack counting: anchor is already acquired — skip LoS on scan and near-point filters.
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

    /// <summary>
    /// Target ID used for the "in combat or engaged" exception when counting nearby enemies.
    /// Includes sticky combat target when <see cref="ITargetManager.Target"/> is briefly null.
    /// </summary>
    private ulong GetEngagedTargetIdForEnemyCount()
    {
        if (_targetManager.Target is IBattleNpc userTarget)
            return userTarget.GameObjectId;

        if (_userStickyTargetGameObjectId != 0 && ResolveEnemyById(_userStickyTargetGameObjectId) != null)
            return _userStickyTargetGameObjectId;

        return 0;
    }

    /// <summary>
    /// Finds the enemy that has the most other enemies within the specified radius.
    /// Used for targeted AoE spells like Glare IV and Afflatus Misery.
    /// </summary>
    /// <param name="aoeRadius">Radius around the target to count enemies.</param>
    /// <param name="maxRange">Maximum range from player to target.</param>
    /// <param name="player">Current player character.</param>
    /// <returns>Best AoE target and count of enemies that will be hit (including target).</returns>
    public (IBattleNpc? target, int hitCount) FindBestAoETarget(float aoeRadius, float maxRange, IPlayerCharacter player)
    {
        // Hard pause: no target.
        if (IsDamageTargetingPaused())
            return (null, 0);

        // Every valid enemy goes in, marked ours or not: the policy leaves the others out of both the aim
        // and the count.
        _aoeWorkList.Clear();
        _aoeCandidates.Clear();
        var engagedId = GetEngagedTargetIdForEnemyCount();
        foreach (var enemy in GetValidEnemies(maxRange, player))
        {
            _aoeWorkList.Add(enemy);
            _aoeCandidates.Add(new AoEAnchorPolicy.Candidate(
                enemy.GameObjectId, enemy.Position, ShouldIncludeEnemyForTargeting(enemy, engagedId, player)));
        }

        // A circle may not reach a mob in no fight at all. Scanned past the cast range and without the
        // line-of-sight filter: the splash reaches further than the aim, and through pillars.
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

    /// <summary>
    /// The enemies an AoE may be aimed at or credited with: the ones in OUR fight. Never an unpulled mob,
    /// never a stranger's. These scans took every attackable hostile in range until 2026-11-17, when an
    /// Astrologian and a Pictomancer in Eureka Pagos kept aiming their AoE at the densest cluster around,
    /// pulled or not.
    /// </summary>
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

        // Hard pause: no target → no damage targeting at all.
        if (IsDamageTargetingPaused())
            return null;

        var target = FindEnemyByActionStrategy(strategy, actionId, player);

        if (target == null && strategy == EnemyTargetingStrategy.TankAssist && _configuration.Targeting.UseTankAssistFallback)
            target = FindEnemyByActionStrategy(EnemyTargetingStrategy.LowestHp, actionId, player);

        // Fall back from explicit-target strategies to LowestHp only when strict mode
        // is off. Strict mode keeps explicit-target intent as a hard stop — important
        // for players who use CurrentTarget to manually control every engagement.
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

    /// <summary>
    /// Invalidates the enemy cache. Call when targets may have changed significantly.
    /// </summary>
    public void InvalidateCache()
    {
        _cachedEnemyIds.Clear();
        _cacheTimer.Restart();
        _userStickyTargetGameObjectId = 0;
    }

    #region Combat death retarget (Layers 1–3)

    /// <summary>
    /// Layer 1 entry: auto-retarget the game hard target when the current one died mid-combat.
    /// Idempotent — no-op when a valid hard target already exists.
    /// </summary>
    private void PrepareDamageTargeting(IPlayerCharacter? player)
    {
        if (player == null)
            return;

        TryAutoRetargetOnCombatDeath(player);
        TryRetargetToFightPriority(player);
    }

    /// <summary>
    /// Layer 4: the fight's priority list names a valid enemy in reach that is not the hard target — make it the hard
    /// target, so the GCDs and auto-attacks follow (see <see cref="CombatRetargetPolicy.ShouldFollowFightPriority"/>).
    /// </summary>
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

        // The fight module names these enemies, so they are in the fight by definition: no "is it fighting our side"
        // filter. That filter passed over Siren's Crawling Piece — Minerva's first priority all fight — while it held
        // Korha bound (2026-10-27): it grabs on contact and need not be in combat or targeting anyone.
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

    /// <summary>
    /// True when the player's hard target is missing, not an enemy, or dead.
    /// </summary>
    private bool IsHardTargetInvalid()
    {
        if (_targetManager.Target is not IBattleNpc raw)
            return true;

        return ResolveEnemyById(raw.GameObjectId) == null;
    }

    /// <summary>
    /// True when at least one valid in-combat hostile is within retarget scan range.
    /// </summary>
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

    /// <summary>
    /// True when the followed target is a valid living enemy we cannot actually hit — either out of
    /// effective range, or in range but with no line of sight — and another attackable hostile IS
    /// reachable, sustained past the grace window. Drives the split-boss / unreachable-target
    /// retarget in <see cref="FindEnemy"/>. Resets its grace timer whenever the held target is
    /// missing, invalid, or actually reachable, so normal gap-closing to a single far target never
    /// trips it.
    /// </summary>
    private bool IsHeldTargetUnreachableWithReachableAlternative(float maxRange, IPlayerCharacter player)
    {
        if (!_configuration.Targeting.RetargetUnreachableTarget
            || !IsPlayerEffectivelyInCombat(player)
            || _targetManager.Target is not IBattleNpc raw)
        {
            _unreachableTargetId = 0;
            return false;
        }

        // Must be a valid living, attackable enemy (the gone/dead/immune case is handled by the
        // combat-death retarget path) that we nonetheless cannot hit.
        var held = ResolveEnemyById(raw.GameObjectId);
        if (held == null || IsHeldTargetReachable(held, maxRange, player))
        {
            _unreachableTargetId = 0;
            return false;
        }

        // Start / continue the continuous-out-of-range timer for this specific target.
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

    /// <summary>
    /// Can we actually hit this enemy right now — both close enough AND with something other than
    /// a wall in the way?
    ///
    /// <para>
    /// Range alone is not reachability. Field 2026-08-07, the Shinryu encounter: the boss sits on
    /// two STACKED platforms, and from the lower floor the upper section is only a dozen or so
    /// yalms away — comfortably "in range" — while a solid floor makes it unhittable. Range-only
    /// reachability judged that target perfectly fine, so the unreachable retarget bailed on its
    /// first condition and the hard target stayed locked on a boss part that could never be hit.
    /// </para>
    ///
    /// <para>
    /// The line-of-sight raycast is deliberately the SECOND test: it is the expensive one, it can
    /// flicker at pack edges (the Scholar Art-of-War alternation, 2026), and the caller only acts
    /// on a result that has held continuously past <see cref="UnreachableRetargetGraceMs"/> — so a
    /// momentary blocked ray cannot bounce the target on its own.
    /// </para>
    /// </summary>
    private static bool IsHeldTargetReachable(IBattleNpc held, float maxRange, IPlayerCharacter player)
        => IsValidEnemy(held, maxRange, player)
           && HasLineOfSight(player.Position, held.Position);

    /// <summary>
    /// True when at least one valid, attackable, in-range hostile other than <paramref name="excludeId"/>
    /// is available to retarget to.
    /// </summary>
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

    /// <summary>
    /// Layer 1: RSR-style game target write when hard target died and live hostiles remain.
    /// </summary>
    private void TryAutoRetargetOnCombatDeath(IPlayerCharacter player)
    {
        // Gate lives in CombatRetargetPolicy so the rules are unit-testable without Dalamud —
        // including the two cases where an "invalid" target is actually the player driving:
        // holding an ally/NPC, and having just cycled the target by hand or on a controller.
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

    /// <summary>
    /// Writes the client's hard target and syncs user sticky (feeds gap closer Rule 1).
    /// </summary>
    private void SetGameHardTarget(IBattleNpc enemy)
    {
        ManualControlGrace.RecordOwnWrite(enemy.GameObjectId);
        _targetManager.Target = enemy;
        SetUserStickyTarget(enemy.GameObjectId);
    }

    /// <summary>
    /// Face-recovery hook (wired to <c>ActionService.FaceTargetOnStuck</c>): make the given enemy the
    /// game's hard target so auto-face turns the character toward it. Called only when a GCD was refused
    /// for facing, so this fires rarely. No-op if it's already the hard target or the id can't be resolved
    /// to a live enemy.
    /// </summary>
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

    /// <summary>
    /// Every frame, in combat: a hard target the boss engine forbids is swapped for an allowed enemy, or dropped when
    /// there is none (auto-attacks follow the hard target, and actions alone skipping it left them landing on a
    /// reflecting Drake — Korha 2026-10-31). A dropped target is put back once the engine allows it again and nothing
    /// else has been targeted. Returns a line to log when it changed the target.
    /// </summary>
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
            // Actions already skip it; auto-attacks follow the hard target, so it has to go. Another enemy if there
            // is one, else no target until the fight lets it be hit again.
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

        // SearchById, NOT ResolveEnemyById: the whole point is targets the enemy filters drop —
        // the phantom raise aims at dead players, and EnsureHardTarget no-ops on those.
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

    /// <summary>
    /// Layer 3: bypass StrictCurrentTargetStrategy for explicit-strategy → aggregate fallback.
    /// </summary>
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

    /// <summary>
    /// True when the hard target exists but is not an enemy — a party member, a friendly NPC, an
    /// event object. Those are always deliberate picks (you do not target your healer by accident),
    /// so the combat auto-retarget must leave them alone. Distinguishing this from "no target" is
    /// the whole point: an empty or dead-enemy target is what auto-retarget exists to replace.
    /// </summary>
    private bool IsHoldingNonEnemyTarget()
        => _targetManager.Target is not null and not IBattleNpc;

    /// <summary>
    /// Captures the player's hard target into the user sticky slot when it resolves to a valid enemy.
    /// </summary>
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

    /// <summary>
    /// Returns the strategy-resolved target when present; otherwise the user sticky target.
    /// Does not write strategy picks into the user sticky slot (prevents LowestHp thrashing).
    /// </summary>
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

    /// <summary>
    /// When <see cref="IsActionInRange"/> fails transiently on the player's explicit target but that
    /// target is still alive and matches the sticky combat ID within the grace window, keep it.
    /// </summary>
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

    /// <summary>
    /// When aggregate action strategies find no in-range enemy but the sticky combat target is still
    /// valid, keep attacking through transient <see cref="IsActionInRange"/> failures.
    /// </summary>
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

    /// <summary>
    /// For aggregate strategies (LowestHp, etc.): when no candidate is returned but the user's
    /// hard target is in action range, prefer that target so multi-mob scans cannot drop to null.
    /// </summary>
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

    /// <summary>
    /// True when <paramref name="enemy"/> is the user sticky target and still within the grace window.
    /// Refreshes the grace timestamp so intermittent range-check failures do not outlive the window.
    /// </summary>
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

    /// <summary>
    /// Iterates all nearby battle NPCs as candidates for action-based range checks.
    /// Uses a generous 15y pre-filter (safe for any 3y melee action including large boss hitboxes).
    /// </summary>
    private IEnumerable<IBattleNpc> GetActionCandidates(IPlayerCharacter player)
    {
        // The fight's "never attack" list applies here too: these scans do not go through IsStillValid. Field
        // 2026-10-31 (Korha, Drake Piece, LowestHp): Minerva forbade the Drake behind Blaze Spikes and the scan
        // kept picking it — every weaponskill reflected, and she died.
        RefreshFightHints();
        foreach (var obj in _objectTable)
        {
            if (obj.ObjectKind != ObjectKind.BattleNpc) continue;
            if (!obj.IsTargetable) continue;
            if (obj.IsDead) continue;
            if (obj.CurrentDistance > 15) continue;
            if (obj is not IBattleNpc npc) continue;
            if (!EnemyAttackability.IsHostileBattleNpcKind(npc)) continue;
            // Attackability probe is MANDATORY here: story-ally NPCs (Lyse/Alisaie in Tower of
            // Babil) are BattleNpcs with SubKind 0 and slip past the kind filter — LowestHp then
            // preferred the 60k-HP ally over 130k mobs, and the rotation stalled spamming
            // "Invalid target." at a friendly until the real mobs dropped below her HP.
            if (!EnemyAttackability.IsPlayerAttackable(npc)) continue;
            if (FightTargetHints.IsForbidden(npc.GameObjectId, _forbiddenByFight)) continue;
            if (_configuration.Targeting.EnableInvulnerabilityFiltering &&
                HasInvulnerabilityStatus(npc))
                continue;
            yield return npc;
        }
    }

    /// <summary>
    /// Uses the game's native GetActionInRangeOrLoS to check if an action can reach a target.
    /// Returns true for result 0 (in range + LoS) or 565 (in range but facing wrong way).
    /// </summary>
    private static unsafe bool IsActionInRange(uint actionId, IGameObject player, IGameObject target)
    {
        try
        {
            var playerStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)player.Address;
            var targetStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)target.Address;
            if (playerStruct == null || targetStruct == null) return false;
            var result = ActionManager.GetActionInRangeOrLoS(actionId, playerStruct, targetStruct);
            return result is 0 or 565; // 0=in range+LoS, 565=in range but facing wrong way
        }
        catch
        {
            return false;
        }
    }

    private IBattleNpc? FindEnemyByStrategy(EnemyTargetingStrategy strategy, float maxRange, IPlayerCharacter player)
    {
        // The fight's priority list beats every automatic strategy; an explicit current/focus target is the
        // user's own call and is left alone (the forbidden list still applies to it, in IsStillValid).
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
        // Find tank in party and get their target
        foreach (var member in _partyList)
        {
            if (member.GameObject is not IBattleChara chara)
                continue;

            // Check if this party member is a tank
            if (!TankJobIds.Contains(chara.ClassJob.RowId))
                continue;

            // Get what the tank is targeting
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

    /// <summary>
    /// Gets valid enemies in range, using an ID cache when available.
    /// Each entry is re-resolved through <see cref="IObjectTable.SearchById"/> every iteration.
    /// </summary>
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

    /// <summary>
    /// Re-resolves a cached enemy ID and applies the same range/LoS/invuln filters as a fresh scan.
    /// </summary>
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

    /// <summary>
    /// Kind, LoS, invuln, and anchor-centered distance — used for targeted AoE pack counting.
    /// </summary>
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

        // No LoS check — used only for AoE pack counting around an already-acquired anchor.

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

        // The fight says never: an invincible boss, a decoy, the other floor's half of Shinryu Paradox.
        // Every resolve path (current, focus, sticky, cache) comes through here, so this is the one gate.
        RefreshFightHints();
        if (FightTargetHints.IsForbidden(enemy.GameObjectId, _forbiddenByFight))
            return false;

        // Safeguard: never resolve/keep a friendly NPC (Trust allies, escort/protect
        // objectives, pets, chocobos, party-member NPCs). Mirrors IsValidEnemy so the
        // sticky/current-target paths and EnsureHardTarget can't hard-target a friendly.
        if (!EnemyAttackability.IsHostileBattleNpcKind(enemy))
            return false;

        return EnemyAttackability.IsPlayerAttackable(enemy);
    }

    /// <summary>
    /// Eye height above <paramref name="playerPos"/> for LoS ray origin (avoids floor / self-hitbox).
    /// </summary>
    private const float LineOfSightPlayerEyeOffsetY = 1.8f;

    /// <summary>
    /// Target point height above enemy root for LoS ray end (avoids floor and feet colliders on large mobs).
    /// </summary>
    private const float LineOfSightEnemyChestOffsetY = 1.5f;

    /// <summary>
    /// Stop the ray short of the target point so the target's own collision mesh is not counted as a block.
    /// </summary>
    private const float LineOfSightRayStopShortYalms = 0.75f;

    /// <summary>
    /// Checks line of sight from the player's eye height to chest height on the enemy using a BGCollision raycast.
    /// Returns false if geometry blocks the path.
    /// </summary>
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
            // BGCollision unavailable (loading screen, etc.) — assume LoS is fine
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

    /// <summary>
    /// Checks whether an enemy has a known invulnerability status effect.
    /// Used to skip immune targets during auto-targeting (boss phase transitions,
    /// invulnerable adds, untouchable objects like ARR crystals).
    /// </summary>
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

    // ── Cone / Line AoE Targeting ──

    /// <inheritdoc />
    public (IBattleNpc? target, int hitCount, float optimalAngle) FindBestConeAoETarget(
        float coneHalfAngle, float radius, float maxRange, IPlayerCharacter player)
    {
        if (IsDamageTargetingPaused())
            return (null, 0, 0f);

        // Use the ability's effect range for candidate filtering, not the rotation's targeting range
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

        // For each enemy as potential target: aim at them and count how many others
        // the cone/line would clip. We can only face enemies we target (game auto-faces).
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

        // Use the ability's effect range for candidate filtering, not the rotation's targeting range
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

        // For each enemy as potential target: aim at them and count how many others
        // the line would clip. We can only face enemies we target.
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

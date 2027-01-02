namespace Daedalus.Services.Targeting;

/// <summary>Pure rules for combat retargeting, kept free of Dalamud types for unit tests.</summary>
internal static class CombatRetargetPolicy
{
    public static bool IsAggregateStrategy(EnemyTargetingStrategy strategy) =>
        strategy is EnemyTargetingStrategy.LowestHp
            or EnemyTargetingStrategy.HighestHp
            or EnemyTargetingStrategy.Nearest
            or EnemyTargetingStrategy.TankAssist;

    /// <summary>Layer 2: do not pause damage targeting in combat when the hard target is invalid and live hostiles are near.</summary>
    public static bool ShouldUnpauseForCombatRetarget(
        bool pauseWhenNoTarget,
        bool hasValidUserSelectedEnemy,
        bool hasLiveStickyTarget,
        bool playerInCombat,
        bool hardTargetInvalid,
        bool hasLiveHostilesNearby)
    {
        if (!pauseWhenNoTarget)
            return true;

        if (hasValidUserSelectedEnemy || hasLiveStickyTarget)
            return true;

        return playerInCombat && hardTargetInvalid && hasLiveHostilesNearby;
    }

    /// <summary>Layer 3: relax the strict current-target fallback when the target died mid-combat under an aggregate strategy.</summary>
    public static bool ShouldRelaxStrictOnCombatDeath(
        bool strictCurrentTargetStrategy,
        EnemyTargetingStrategy enemyStrategy,
        bool isCombatRetargetScenario) =>
        isCombatRetargetScenario
        && strictCurrentTargetStrategy
        && IsAggregateStrategy(enemyStrategy);

    /// <summary>Layer 1: may the auto-retarget take the hard target? Only to recover from a dead target; never while the player holds a non-enemy or changed target within the manual-control grace.</summary>
    /// <param name="isCombatRetargetScenario">In combat, hard target invalid, live hostiles nearby.</param>
    /// <param name="holdingNonEnemyTarget">A target is set and it is not an enemy (ally / NPC / object).</param>
    public static bool ShouldSeizeHardTarget(
        bool isCombatRetargetScenario,
        bool hasValidUserSelectedEnemy,
        bool holdingNonEnemyTarget,
        bool manualControlGraceActive)
    {
        if (!isCombatRetargetScenario)
            return false;

        if (hasValidUserSelectedEnemy)
            return false;

        if (holdingNonEnemyTarget)
            return false;

        if (manualControlGraceActive)
            return false;

        return true;
    }

    /// <summary>Layer 4: may the fight's priority list (Minerva's module) move the hard target? Aggregate strategy and in combat only, never while holding a non-enemy or within the manual-control grace.</summary>
    public static bool ShouldFollowFightPriority(
        EnemyTargetingStrategy strategy,
        bool playerInCombat,
        bool holdingNonEnemyTarget,
        bool manualControlGraceActive)
        => IsAggregateStrategy(strategy)
           && playerInCombat
           && !holdingNonEnemyTarget
           && !manualControlGraceActive;

    /// <summary>Minerva orders the list by priority, then the player's own target, then nearest, so the pick is usually the add already being hit.</summary>
    public static bool ShouldSwitchToPriority(ulong currentHardTarget, ulong pick)
        => pick != 0 && pick != currentHardTarget;

    /// <summary>Player statuses that last until their source dies. 5710: Bind from the Crucible Crawling Piece's Death Throes (48568).</summary>
    public static readonly System.Collections.Generic.IReadOnlySet<uint> UntilSourceDiesStatusIds =
        new System.Collections.Generic.HashSet<uint> { 5710 };

    /// <summary>Legendary Siren: leave a Crawling Piece that is chasing someone else and has not grabbed anyone, since it binds on contact.</summary>
    public static bool HoldOffCrawler(bool legendaryOnBoard, uint nameId, bool targetsPlayer, bool hasGrabbed)
        => legendaryOnBoard && nameId == Daedalus.Rotation.ArtemisCore.Helpers.ArtemisCooldownRules.CrawlingPieceNameId
           && !targetsPlayer && !hasGrabbed;

    /// <summary>Second Master's Board, Medusa: the Lamia Piece. A living Lamia casts Raise (10 s) on a dead one.</summary>
    public const uint LamiaPieceNameId = 14661;

    /// <summary>Switch to another Lamia once it is this much fuller than the one being hit.</summary>
    public const float BalanceHpGapPct = 0.10f;

    /// <summary>Keep the Lamias' HP even so neither is left alive to Raise the other. Returns the fullest other Lamia when it is more than <see cref="BalanceHpGapPct"/> fuller (the gap is the hysteresis), else 0.</summary>
    public static ulong BalancePick(float heldHpPct, System.Collections.Generic.IEnumerable<(ulong Id, float HpPct)> others)
    {
        var (best, bestPct) = (0UL, heldHpPct + BalanceHpGapPct);
        foreach (var (id, pct) in others)
        {
            if (pct > 0f && pct > bestPct)
                (best, bestPct) = (id, pct);
        }

        return best;
    }

    /// <summary>The enemy to kill to break a status that lasts until its source dies, or 0.</summary>
    public static ulong SourceToKill(System.Collections.Generic.IEnumerable<(uint StatusId, ulong SourceId)> playerStatuses)
    {
        foreach (var (statusId, sourceId) in playerStatuses)
        {
            if (sourceId is not (0 or 0xE0000000) && UntilSourceDiesStatusIds.Contains(statusId))
                return sourceId;
        }

        return 0;
    }

    /// <summary>At or below this much HP a big target is finished before the fight's priority adds are taken.</summary>
    public const float FinishLowTargetHpPct = 0.10f;

    /// <summary>"Big": the held target's max HP is at least this many times the priority add's.</summary>
    public const float FinishLowTargetMaxHpRatio = 2f;

    /// <summary>Finish a nearly dead boss before the priority adds, only when it is much bigger than the add, so paired adds of equal size still balance.</summary>
    public static bool ShouldFinishHeldTarget(float heldHpPct, uint heldMaxHp, uint pickMaxHp)
        => heldHpPct > 0f && heldHpPct <= FinishLowTargetHpPct
           && heldMaxHp >= pickMaxHp * FinishLowTargetMaxHpRatio;

    /// <summary>Strategy for the retarget pick; explicit strategies (CurrentTarget, FocusTarget) fall back to LowestHp.</summary>
    public static EnemyTargetingStrategy ResolveAutoRetargetStrategy(EnemyTargetingStrategy configured) =>
        IsAggregateStrategy(configured) ? configured : EnemyTargetingStrategy.LowestHp;

    /// <summary>Write a reachable hard target even when the strategy already found a candidate; otherwise the rotation hits it while the hard target stays on the unreachable one.</summary>
    public static bool ShouldWriteReachableHardTarget(
        bool heldTargetUnreachable,
        bool haveReachableCandidate,
        bool candidateIsAlreadyHardTarget)
        => heldTargetUnreachable
           && haveReachableCandidate
           && !candidateIsAlreadyHardTarget;

    /// <summary>Split-boss recovery: leave a living enemy out of range once the grace has passed and a reachable hostile exists. The grace covers knockbacks and normal gap-closing.</summary>
    public static bool ShouldRetargetUnreachable(
        bool featureEnabled,
        bool playerInCombat,
        bool heldTargetIsLivingEnemy,
        bool heldTargetInRange,
        bool gracePassed,
        bool hasReachableAlternative) =>
        featureEnabled
        && playerInCombat
        && heldTargetIsLivingEnemy
        && !heldTargetInRange
        && gracePassed
        && hasReachableAlternative;
}

using System;
using Daedalus.Config;
using Daedalus.Data;

namespace Daedalus.Rotation.Phantom;

/// <summary>Decision predicates for the Bozja Lost Action layer.</summary>
public static class BozjaActionRules
{
    /// <summary>
    /// Seconds to leave a target alone after casting an action at it: a 2.5s cast plus the time the status
    /// takes to land, or the next GCD sees no status and casts again.
    /// </summary>
    public const double RecentCastGuardSeconds = 4.0;

    /// <summary>Two, not three, because dungeon parties are four.</summary>
    public const int AreaHealMinTargets = 2;

    public const int AreaBarrierMinTargets = 2;

    /// <summary>Enemies within 10y needed for Lost Burst / Rampage in spam mode (RSR's AoeCount).</summary>
    public const int AversionAoeMinEnemies = 2;

    /// <summary>
    /// <paramref name="remainingOf"/> gives seconds left on a status, or null when absent. In combat only a missing
    /// buff is cast, since each is a GCD; out of combat it is renewed under the action's refresh window.
    /// </summary>
    public static bool NeedsBuff(LostActionDef def, Func<uint, float?> remainingOf, bool inCombat)
    {
        var threshold = inCombat ? 0f : def.RefreshOutOfCombatSeconds;
        foreach (var statusId in def.Provides)
        {
            if (remainingOf(statusId) is { } remaining && remaining > threshold)
                return false;
        }

        return true;
    }

    public static bool TargetAllowed(BozjaConfig cfg, bool isSelf)
        => isSelf || cfg.BuffParty;

    public static bool NeedsHeal(BozjaConfig cfg, float hpPct)
        => hpPct < cfg.HealHpPct;

    /// <summary>
    /// The aversions sit on the enemy. Against a magic-averse enemy physical attackers get Spellforge (their hits
    /// become magic); against a physical-averse one magic users get Steelsting.
    /// </summary>
    public static bool WantsForge(bool isSpellforge, bool memberDealsMagicDamage,
        bool enemyMagicallyAverse, bool enemyPhysicallyAverse)
        => isSpellforge
            ? enemyMagicallyAverse && !memberDealsMagicDamage
            : enemyPhysicallyAverse && memberDealsMagicDamage;

    /// <summary>
    /// Lost Burst / Rampage. Spam mode fires whenever enough enemies are close; otherwise only against an averse
    /// target without the debuff.
    /// </summary>
    public static bool ShouldAversionAoe(bool spam, int enemiesInRange, bool targetAverse, bool targetDebuffed)
        => spam
            ? enemiesInRange >= AversionAoeMinEnemies
            : targetAverse && !targetDebuffed;

    /// <summary>
    /// Lost Seraph Strike gives Cleric Stance (-60% healing for 15s), so never on a healer, and it is a leap,
    /// so only onto a landing BossMod calls safe.
    /// </summary>
    public static bool SeraphAllowed(bool isHealer, bool hasClericStance, bool dashSafe)
        => !isHealer && !hasClericStance && dashSafe;

    /// <summary>
    /// Whether the layer may take the GCD ahead of the job. A raise we queued always may; otherwise never while
    /// the job has a raise pending, and never ahead of a healer's GCDs in combat.
    /// </summary>
    public static bool MayPreemptGcd(bool inCombat, bool isHealer, bool raisePending, bool raiseQueued)
        => raiseQueued || (!raisePending && (!inCombat || !isHealer));
}

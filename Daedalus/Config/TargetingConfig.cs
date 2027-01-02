using System;
using Daedalus.Services.Targeting;

namespace Daedalus.Config;

public sealed class TargetingConfig
{
    public EnemyTargetingStrategy EnemyStrategy { get; set; } = EnemyTargetingStrategy.LowestHp;

    /// <summary>TankAssist falls back to LowestHp when no tank target is found.</summary>
    public bool UseTankAssistFallback { get; set; } = true;

    public int TargetCacheTtlMs { get; set; } = 100;

    /// <summary>
    /// Suppresses damage targeting while the player has no target (drop target to look away from a gaze).
    /// Does not pause in combat when the hard target died or vanished and live hostiles remain; it retargets.
    /// </summary>
    public bool PauseWhenNoTarget { get; set; } = true;

    /// <summary>Skips DoTs on targets expected to die within <see cref="DotTimeToKillThresholdSeconds"/>; never skips while the estimate is unknown.</summary>
    public bool EnableDotTimeToKillCheck { get; set; } = true;

    private float _dotTimeToKillThresholdSeconds = 10f;
    public float DotTimeToKillThresholdSeconds
    {
        get => _dotTimeToKillThresholdSeconds;
        set => _dotTimeToKillThresholdSeconds = Math.Clamp(value, 0f, 30f);
    }

    /// <summary>
    /// Suppresses only the damage module during forced-movement debuffs (Marches, Confusion), which
    /// interrupt cast-time GCDs; other modules keep running.
    /// </summary>
    public bool SuppressDamageOnForcedMovement { get; set; } = true;

    /// <summary>Suppresses every module under a Pyretic-style debuff, where any action applies a lethal stack.</summary>
    public bool PauseAllOnStandStillPunisher { get; set; } = true;

    /// <summary>
    /// Suppresses the rotation while the player holds a channel that any other action would cancel
    /// (Passage of Arms, Flamethrower, Meditate, Collective Unconscious, Improvisation).
    /// </summary>
    public bool PauseOnPlayerChannel { get; set; } = true;

    /// <summary>
    /// Disables the LowestHp fallback for CurrentTarget and FocusTarget, so a missing target stops damage.
    /// Relaxed when the hard target dies mid-combat, hostiles remain, and <see cref="EnemyStrategy"/> is an aggregate strategy.
    /// </summary>
    public bool StrictCurrentTargetStrategy { get; set; } = true;

    /// <summary>Strategy restored when the Control window's Manual Targeting toggle is switched off.</summary>
    public EnemyTargetingStrategy StrategyBeforeManual { get; set; } = EnemyTargetingStrategy.LowestHp;

    /// <summary>
    /// On remembers the strategy and selects <see cref="EnemyTargetingStrategy.CurrentTarget"/>; off
    /// restores it. A strategy picked in Settings meanwhile is left alone.
    /// </summary>
    public void SetManualTargeting(bool manual)
    {
        if (manual == (EnemyStrategy == EnemyTargetingStrategy.CurrentTarget))
            return;

        if (manual)
        {
            StrategyBeforeManual = EnemyStrategy;
            EnemyStrategy = EnemyTargetingStrategy.CurrentTarget;
        }
        else
        {
            EnemyStrategy = StrategyBeforeManual == EnemyTargetingStrategy.CurrentTarget
                ? EnemyTargetingStrategy.LowestHp
                : StrategyBeforeManual;
        }
    }

    /// <summary>Gap closers fire only on the player's explicit target, and not while the player is moving away from it.</summary>
    public bool SafeGapCloser { get; set; } = true;

    /// <summary>Window for the moving-away check, about one server tick.</summary>
    public int GapCloserMovementLookbackMs { get; set; } = 400;

    /// <summary>Yalms gained from the target within the lookback that count as moving away.</summary>
    public float GapCloserMovementAwayThresholdY { get; set; } = 1.0f;

    /// <summary>Auto-targeting drops enemies behind geometry, by BGCollision raycast.</summary>
    public bool EnableLineOfSightFiltering { get; set; } = true;

    /// <summary>Aggregate strategies skip enemies with a known invulnerability status; explicit targets are never filtered.</summary>
    public bool EnableInvulnerabilityFiltering { get; set; } = true;

    /// <summary>
    /// Aggregate targeting includes hostiles not in combat with you personally, for alliance raids where
    /// other parties tag mobs first. Only while you or your group are fighting.
    /// </summary>
    public bool IncludeHostilesWithoutPersonalCombatFlag { get; set; } = false;

    /// <summary>
    /// Uses the single-target line instead of an area attack that would hit a mob in no fight (no combat
    /// flag, no target). Turn off for mob farming. See <see cref="Daedalus.Services.Targeting.IdleSplashPolicy"/>.
    /// </summary>
    public bool AvoidSplashOnIdleEnemies { get; set; } = true;

    /// <summary>
    /// When a followed target (strict Current or Focus Target, or Tank Assist without fallback) has been
    /// out of reach for a short grace and another attackable hostile is in range, switches to that one
    /// and makes it the hard target. Covers bosses split into an unreachable upper and a lower part.
    /// </summary>
    public bool RetargetUnreachableTarget { get; set; } = true;
}

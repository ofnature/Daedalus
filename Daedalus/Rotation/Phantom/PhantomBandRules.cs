using System.Collections.Generic;
using Daedalus.Config;

namespace Daedalus.Rotation.Phantom;

/// <summary>Which body the phantom raise should take, if any.</summary>
public enum PhantomRaiseDecision
{
    None,
    RaiseHealer,
    RaiseOther,
}

/// <summary>Decision predicates for the phantom job layer, fed live values by <see cref="PhantomActionLayer"/>.</summary>
public static class PhantomBandRules
{
    /// <summary>Self HP fraction below which the self-mits (Phantom Guard, Defend) fire.</summary>
    public const float SelfMitHpPct = 0.45f;

    /// <summary>Self HP fraction below which Pray fires when configured as a heal.</summary>
    public const float PrayHpPct = 0.85f;

    /// <summary>
    /// The layer takes the GCD before the job's modules run, so it yields while the job has a raise to cast,
    /// or a healer's raise never goes out.
    /// </summary>
    public static bool ShouldYieldGcdForRaise(bool jobCanRaise, bool raisableCorpseInRange)
        => jobCanRaise && raisableCorpseInRange;

    /// <summary>
    /// Seconds a body is left to a living healer before the phantom raises it anyway: long enough for a
    /// Swiftcast raise or an 8s hardcast.
    /// </summary>
    public const float LivingHealerGraceSeconds = 10f;

    /// <summary>
    /// A dead healer is always raised; a dead DPS is left to a living healer, and raised only when no healer lives.
    /// </summary>
    public static PhantomRaiseDecision DecideRaise(
        PhantomConfig cfg, bool deadHealerPresent, bool deadOtherPresent, bool livingHealerPresent)
    {
        if (!cfg.UsePhantomRaise)
            return PhantomRaiseDecision.None;
        if (deadHealerPresent)
            return PhantomRaiseDecision.RaiseHealer;
        if (deadOtherPresent && !livingHealerPresent)
            return PhantomRaiseDecision.RaiseOther;
        return PhantomRaiseDecision.None;
    }

    public static bool ShouldUsePotion(PhantomConfig cfg, float selfHpPct, uint potionCount, bool inCombat)
        => inCombat && potionCount > 0 && selfHpPct < cfg.ChemistPotionHpPct;

    public static bool ShouldUseElixir(PhantomConfig cfg, float selfHpPct, uint elixirCount, bool inCombat)
        => inCombat && elixirCount > 0 && selfHpPct < cfg.ChemistElixirPartyHpPct;

    public static bool ShouldUseChakraForHp(PhantomConfig cfg, float selfHpPct, bool inCombat)
        => inCombat && selfHpPct < cfg.MonkChakraHpPct;

    public static bool ShouldUseChakraForMp(PhantomConfig cfg, uint currentMp, uint maxMp, bool inCombat)
        => inCombat && maxMp > 0 && currentMp < cfg.MonkChakraMpThreshold;

    /// <summary>From the Action sheet.</summary>
    public const float OccultPotionRangeYalms = 30f;

    public readonly record struct PotionCandidate(
        ulong GameObjectId, uint CurrentHp, uint MaxHp, float DistanceYalms, bool IsDead);

    /// <summary>
    /// The living candidate in range with the lowest HP fraction under the threshold, or null. Ties go to the
    /// earlier candidate; the caller lists the player first. Ignores the Ether reserve, which exists for this.
    /// </summary>
    public static ulong? PickPotionTarget(
        IEnumerable<PotionCandidate> candidates, float hpFraction, float rangeYalms = OccultPotionRangeYalms)
    {
        ulong? best = null;
        var bestFraction = float.MaxValue;
        foreach (var c in candidates)
        {
            if (c.IsDead || c.MaxHp == 0 || c.DistanceYalms > rangeYalms)
                continue;

            var fraction = (float)c.CurrentHp / c.MaxHp;
            if (fraction >= hpFraction)
                continue;

            if (fraction < bestFraction)
            {
                best = c.GameObjectId;
                bestFraction = fraction;
            }
        }

        return best;
    }

    /// <summary>From the Action sheet.</summary>
    public const float OccultEtherRangeYalms = 30f;

    /// <summary>A job without MP (max 0) never qualifies.</summary>
    public static bool NeedsEther(uint currentMp, uint maxMp, int mpThreshold)
        => maxMp > 0 && currentMp < mpThreshold;

    /// <summary>
    /// Occult Ether and Occult Potion use the same Occult Potion item, so Ether keeps the configured reserve
    /// back for HP. Only Ether checks it.
    /// </summary>
    public static bool HasPotionToSpareForEther(PhantomConfig cfg, uint potionCount)
        => potionCount > (uint)System.Math.Max(0, cfg.ChemistPotionReserve);

    public static bool ShouldUseEther(PhantomConfig cfg, uint currentMp, uint maxMp, uint potionCount, bool inCombat)
        => inCombat
           && HasPotionToSpareForEther(cfg, potionCount)
           && NeedsEther(currentMp, maxMp, cfg.ChemistEtherMpThreshold);

    public readonly record struct EtherCandidate(
        ulong GameObjectId, uint CurrentMp, uint MaxMp, float DistanceYalms, bool IsDead);

    /// <summary>
    /// The living candidate in range lowest on MP and under the threshold, or null. Ties go to the earlier
    /// candidate; the caller lists the player first.
    /// </summary>
    public static ulong? PickEtherTarget(
        IEnumerable<EtherCandidate> candidates, int mpThreshold, float rangeYalms = OccultEtherRangeYalms)
    {
        ulong? best = null;
        var bestMp = uint.MaxValue;
        foreach (var c in candidates)
        {
            if (c.IsDead || c.DistanceYalms > rangeYalms || !NeedsEther(c.CurrentMp, c.MaxMp, mpThreshold))
                continue;

            if (c.CurrentMp < bestMp)
            {
                best = c.GameObjectId;
                bestMp = c.CurrentMp;
            }
        }

        return best;
    }

    public static bool ShouldSelfMit(float selfHpPct, bool inCombat)
        => inCombat && selfHpPct < SelfMitHpPct;

    public static bool ShouldInterrupt(bool targetIsCasting, bool castInterruptible, float distanceYalms, float maxRangeYalms)
        => targetIsCasting && castInterruptible && distanceYalms <= maxRangeYalms;

    public static bool ShouldResuscitate(PhantomConfig cfg, float selfHpPct)
        => selfHpPct < cfg.FreelancerResuscitationHpPct;

    /// <summary>Occult Heal (Knight) costs only a weave slot, so its threshold is generous.</summary>
    public static bool ShouldOccultHeal(PhantomConfig cfg, float selfHpPct, bool inCombat)
        => inCombat && selfHpPct < cfg.KnightHealHpPct;

    /// <summary>Pledge (Knight) is a 10s invulnerability on a 120s recast: a death-saver, gated far below the heal.</summary>
    public static bool ShouldPledge(PhantomConfig cfg, float selfHpPct, bool inCombat)
        => inCombat && cfg.KnightPledgeSelf && selfHpPct < cfg.KnightPledgeHpPct;

    public static bool ShouldPray(PhantomConfig cfg, float selfHpPct)
        => cfg.KnightPrayAsHeal && selfHpPct < PrayHpPct;

    /// <summary>Thief Steal is an execute; it fires on low-HP targets regardless of burst.</summary>
    public const float StealTargetHpPct = 0.25f;

    public static bool ShouldSteal(float targetHpPct) => targetHpPct < StealTargetHpPct;

    /// <summary>
    /// Holds only once a burst window has been seen (<paramref name="secondsSinceLastBurstStart"/> is negative until
    /// then), so solo play with no raid buffs never starves the damage band.
    /// </summary>
    public static bool ShouldHoldDamage(bool saveForBurst, bool inBurstWindow, float secondsSinceLastBurstStart)
        => saveForBurst && !inBurstWindow && secondsSinceLastBurstStart >= 0f;

    /// <summary>Phantom Kick dashes to the target, so the distance is capped.</summary>
    public static bool ShouldPhantomKick(float distanceYalms, float maxRangeYalms)
        => distanceYalms <= maxRangeYalms;

    /// <summary>Deadly Blow spends Pent-up Rage within one GCD of it ending (as RSR's PlayerWillStatusEndGCD(1)).</summary>
    public const float PentUpRageSpendWindowSeconds = 2.5f;

    /// <summary>
    /// Rage grants Pent-up Rage for 10s, and Deadly Blow gains up to 2,000 potency from damage taken under it,
    /// so it waits until Pent-up Rage is about to end. Off-cycle (Deadly Blow's 30s recast is half of Rage's)
    /// it fires freely. Decided from the live status rather than a level gate.
    /// </summary>
    /// <param name="rageSlotted">
    /// Rage is on the duty bar and not held by <see cref="RageHoldReason"/>. A held or unslotted Rage never comes,
    /// and waiting for it would idle Deadly Blow.
    /// </param>
    /// <param name="rageCooldownRemaining">Seconds; 0 when ready.</param>
    /// <param name="pentUpRageRemaining">Seconds; 0 when not active.</param>
    /// <returns>Null to fire, otherwise the hold reason for the Duty tab.</returns>
    public static string? DeadlyBlowHoldReason(bool rageSlotted, float rageCooldownRemaining, float pentUpRageRemaining)
    {
        if (pentUpRageRemaining > 0f)
        {
            return pentUpRageRemaining > PentUpRageSpendWindowSeconds
                ? $"Deadly Blow held — soaking damage under Pent-up Rage ({pentUpRageRemaining:0.0}s left)"
                : null;
        }

        // Rage ready is about to open a window; a Deadly Blow now would be on cooldown through it.
        if (rageSlotted && rageCooldownRemaining <= 0f)
            return "Deadly Blow held — Rage is ready to open Pent-up Rage";

        return null;
    }

    /// <summary>Seconds without a dodge before Rage's 10s lock may start.</summary>
    public const float RageCalmSeconds = 10f;

    /// <summary>How far away an enemy's cast bar still counts as a mechanic that could reach the player.</summary>
    public const float RageCastWatchYalms = 30f;

    /// <summary>
    /// Rage takes control of the character for 10s (LockControl in the Status sheet). <see cref="RootSeconds"/> only
    /// sees AOEs already drawn, so it also waits while a nearby enemy is casting or the dodge engine moved us within
    /// <see cref="RageCalmSeconds"/>. Null means it may fire.
    /// </summary>
    /// <param name="secondsSinceEngineSteered">Seconds since the dodge engine last moved the character; huge when never.</param>
    public static string? RageHoldReason(bool enemyCasting, double secondsSinceEngineSteered)
    {
        if (enemyCasting)
            return "Rage held — an enemy is casting, and a mechanic could land inside the 10s lock";

        if (secondsSinceEngineSteered < RageCalmSeconds)
            return $"Rage held — dodged {secondsSinceEngineSteered:0}s ago, waiting for {RageCalmSeconds:0}s of calm";

        return null;
    }

    /// <summary>
    /// Phantom Red Mage's Dualcast trait level. The kit is Fire II (1), Cure II (2), Libra (3), Blizzard II (4),
    /// Thunder II (5); the trait comes at 6.
    /// </summary>
    public const byte DualcastTraitLevel = 6;

    public const int OccultCureIIMpCost = 1500;

    /// <summary>Default MP floor for priming: keeps enough for Cure II (1,500) and a raise (about 2,400).</summary>
    public const int DualcastPrimeMpFloor = 5000;

    public enum RedMagePlan
    {
        HardcastNuke,

        /// <summary>Dualcast is up: the nuke is instant, so fire it before a weaponskill uses it.</summary>
        SpendDualcast,

        /// <summary>Cast Occult Cure II to earn Dualcast for an instant matched nuke next GCD.</summary>
        PrimeWithCure,
    }

    /// <summary>
    /// Priming only pays when the follow-up is the weakness-matched nuke (390 potency instead of 300); otherwise
    /// it spends a GCD and 1,500 MP to save a cast.
    /// </summary>
    public static RedMagePlan PlanRedMage(
        bool hasDualcast, byte phantomLevel, bool weaknessKnown, bool nukeReady, bool cureReady,
        int currentMp, bool primeEnabled, int mpFloor)
    {
        if (hasDualcast)
            return RedMagePlan.SpendDualcast;

        if (primeEnabled
            && phantomLevel >= DualcastTraitLevel
            && weaknessKnown
            && nukeReady
            && cureReady
            && currentMp >= mpFloor)
        {
            return RedMagePlan.PrimeWithCure;
        }

        return RedMagePlan.HardcastNuke;
    }

    /// <summary>
    /// Why priming was skipped, or null. Only lasting reasons: Cure and nuke readiness are false on most frames
    /// while the GCD rolls.
    /// </summary>
    public static string? DescribePrimeBlock(
        byte phantomLevel, bool weaknessKnown, int currentMp, int mpFloor)
    {
        if (phantomLevel < DualcastTraitLevel)
            return $"needs phantom Lv.{DualcastTraitLevel} for Dualcast (you are {phantomLevel})";
        if (!weaknessKnown)
            return "target's element is unknown — Libra it first";
        if (currentMp < mpFloor)
            return $"MP {currentMp} is under the {mpFloor} floor";
        return null;
    }

    /// <summary>How close the GCD must be before it is worth stopping to hard-cast a phantom GCD.</summary>
    public const float CastHoldLeadSeconds = 0.8f;

    /// <summary>
    /// Keep moving while the GCD is further off than the lead. A stop sized only to the cast expires before a full
    /// GCD comes round, loses the window to the job, and loops without ever casting.
    /// </summary>
    public static bool ShouldKeepMovingUntilGcd(float gcdRemaining, bool isGcd, float leadSeconds = CastHoldLeadSeconds)
        => isGcd && gcdRemaining > leadSeconds;

    /// <summary>The wait for the GCD plus the cast; the safety check and the hold are both sized off this.</summary>
    public static float StillSecondsForCast(float gcdRemaining, bool isGcd, float castSeconds)
        => (isGcd && gcdRemaining > 0f ? gcdRemaining : 0f) + castSeconds;

    /// <summary>
    /// Seconds an instant action roots the character without a cast bar; the stand-still gate treats it as a hardcast.
    /// Rage's status has LockControl, so the game drives the character for the full 10s.
    /// </summary>
    public static float RootSeconds(uint actionId) => actionId switch
    {
        49077 => 2.0f,  // Occult Jump (Phantom Dragoon)
        41592 => 10.0f, // Rage (Phantom Berserker)
        _ => 0f,
    };

    /// <summary>
    /// Seconds before another Occult Dispel at the same target: the buff may take a moment to drop, and one that
    /// cannot be removed must not eat every GCD.
    /// </summary>
    public const double DispelRetrySeconds = 5.0;

    /// <summary>In combat, on a target with a dispellable buff, unless just tried or it had no effect before.</summary>
    public static bool ShouldDispel(
        PhantomConfig cfg, bool inCombat, bool targetHasDispellable, bool dispelledRecently, bool targetResisted)
        => inCombat
           && cfg.TimeMageUseDispel
           && targetHasDispellable
           && !dispelledRecently
           && !targetResisted;

    /// <summary>
    /// Occult Quick on self: not while another instant-cast buff is up, nor during a Red Mage's burst
    /// (Manafication, Embolden, Magicked Swordplay, Grand Impact).
    /// </summary>
    public static bool ShouldQuick(PhantomConfig cfg, bool inCombat, bool hasInstantCast, bool inRedMageBurst)
        => inCombat
           && cfg.TimeMageUseQuick
           && !hasInstantCast
           && !inRedMageBurst;

    /// <summary>Party average HP below which Occult Unicorn goes up even with the Ranger itself healthy.</summary>
    public const float UnicornPartyAvgHpPct = 0.70f;

    /// <summary>Occult Unicorn (Ranger) is a party barrier, so a hurt party is reason enough.</summary>
    public static bool ShouldUnicorn(bool inCombat, bool barrierUp, float selfHpPct, float partyAvgHpPct)
        => inCombat && !barrierUp && (selfHpPct < SelfMitHpPct || partyAvgHpPct < UnicornPartyAvgHpPct);

    public const float RejuvenationHpPct = 0.90f;

    /// <summary>
    /// Phantom Aim (Ranger, 30s) waits for the job's burst cooldown when it is at most 30s off, so the two overlap.
    /// With the burst ready (0) or further off, Aim goes now.
    /// </summary>
    public static bool HoldsAimForBurst(float burstCooldownSeconds)
        => burstCooldownSeconds > 0f && burstCooldownSeconds <= AimWaitsForBurstSeconds;

    public const float AimWaitsForBurstSeconds = 30f;

    /// <summary>The job's burst action that Phantom Aim is timed to, or 0 when none is listed.</summary>
    public static uint AimBurstAction(uint jobId, int level)
    {
        var burst = jobId switch
        {
            Daedalus.Data.JobRegistry.Samurai => Daedalus.Data.SAMActions.Ikishoten,
            Daedalus.Data.JobRegistry.Warrior => Daedalus.Data.WARActions.InnerRelease,
            Daedalus.Data.JobRegistry.Ninja => Daedalus.Data.NINActions.KunaisBane,
            Daedalus.Data.JobRegistry.Bard => Daedalus.Data.BRDActions.RagingStrikes,
            Daedalus.Data.JobRegistry.Pictomancer => Daedalus.Data.PCTActions.StarryMuse,
            Daedalus.Data.JobRegistry.Summoner => Daedalus.Data.SMNActions.SearingLight,
            _ => null,
        };
        return burst != null && level >= burst.MinLevel ? burst.ActionId : 0u;
    }

    /// <summary>
    /// Phantom Rejuvenation (Oracle) heals only when its 20s runs out, so it starts on any damage. Timed for Starfall,
    /// it is pressed when Predict's recast is within <see cref="RejuvenationBeforePredictSeconds"/>, so the heal lands
    /// just after a Starfall from the next prophecy's first cards.
    /// </summary>
    public static bool ShouldRejuvenate(
        bool inCombat, bool alreadyUp, float selfHpPct, float partyLowestHpPct, bool timedForStarfall = false,
        float predictRecastSeconds = 0f)
    {
        if (!inCombat || alreadyUp)
            return false;
        if (timedForStarfall && predictRecastSeconds > 0f)
            return predictRecastSeconds <= RejuvenationBeforePredictSeconds;
        return selfHpPct < RejuvenationHpPct || partyLowestHpPct < RejuvenationHpPct;
    }

    /// <summary>
    /// Predict comes round every 61-63s and Starfall resolves 1-6s into the prophecy; pressed 12s before Predict's
    /// recast ends, the 20s heal lands 5-7s in.
    /// </summary>
    public const float RejuvenationBeforePredictSeconds = 12f;

    /// <summary>Recuperation cleanses when its 20s runs out, so a shorter debuff is gone first.</summary>
    public const float RecuperationDelaySeconds = 20f;

    /// <summary>
    /// <paramref name="debuffSecondsLeft"/> is the cleansable debuff's remaining time, null when there is none; zero or
    /// less is a debuff with no timer.
    /// </summary>
    public static bool ShouldRecuperate(bool alreadyUp, float? debuffSecondsLeft)
        => !alreadyUp
           && debuffSecondsLeft is { } left
           && (left <= 0f || left > RecuperationDelaySeconds);

    /// <summary>Phantom Doom takes 8-60s to kill, so not on something dying sooner.</summary>
    public const float PhantomDoomMinTtkSeconds = 15f;

    /// <summary>Phantom Doom only has a chance to land, but an immune enemy fails every time, so tries are capped.</summary>
    public const int PhantomDoomMaxAttempts = 3;

    /// <summary>Not on critical-encounter or FATE enemies, as for Occult Missile.</summary>
    public static bool ShouldPhantomDoom(
        bool inCombat, bool targetDoomed, bool targetIsCriticalEncounterMob, bool targetIsFateMob,
        int attemptsOnTarget, float targetTtkSeconds)
        => inCombat
           && !targetDoomed
           && !targetIsCriticalEncounterMob
           && !targetIsFateMob
           && attemptsOnTarget < PhantomDoomMaxAttempts
           && targetTtkSeconds >= PhantomDoomMinTtkSeconds;

    /// <summary>How close the enemy has to be for Vigilance to count as "about to pull".</summary>
    public const float VigilancePullRangeYalms = 30f;

    /// <summary>
    /// Vigilance (Thief) is usable only out of combat and becomes Foreseen Offense when combat starts, so it goes up
    /// only with a targeted enemy close by, or it would be recast every 20s in camp.
    /// </summary>
    public static bool ShouldVigilance(
        bool inCombat, bool hasVigilance, bool hasForeseenOffense, bool hasLiveEnemyTarget, float enemyDistanceYalms)
        => !inCombat
           && !hasVigilance
           && !hasForeseenOffense
           && hasLiveEnemyTarget
           && enemyDistanceYalms <= VigilancePullRangeYalms;

    /// <summary>Paced well past the 10s recast: the coffer count changes slowly and each cast is a chat line.</summary>
    public const float TreasuresightIntervalSeconds = 60f;

    public static bool ShouldTreasuresight(bool enabled, bool inCombat, double secondsSinceLast)
        => enabled && !inCombat && secondsSinceLast >= TreasuresightIntervalSeconds;

    /// <summary>Mesmerized lasts 100s; not worth it on a target dying sooner than this.</summary>
    public const float MesmerizeMinTtkSeconds = 20f;

    /// <summary>
    /// Mesmerize (Dancer) leaves Mesmerized (+5% damage taken) for 100s. Not over Silver Sickness, which does not
    /// stack with it. Unknown time-to-kill counts as long.
    /// </summary>
    public static bool ShouldMesmerize(
        bool inCombat, bool targetHasMesmerized, bool targetHasSilverSickness, float targetTtkSeconds)
        => inCombat
           && !targetHasMesmerized
           && !targetHasSilverSickness
           && targetTtkSeconds >= MesmerizeMinTtkSeconds;

    /// <summary>The four steps Dance turns into and the status that allows each; all are weaponskills on an enemy within 30y.</summary>
    public static readonly (uint ActionId, uint ProcStatusId)[] DanceSteps =
    [
        (46599, Daedalus.Data.PhantomActions.StatusIds.PoisedToSwordDance),
        (46600, Daedalus.Data.PhantomActions.StatusIds.TemptedToTango),
        (46601, Daedalus.Data.PhantomActions.StatusIds.Jitterbugged),
        (46602, Daedalus.Data.PhantomActions.StatusIds.WillingToWaltz),
    ];

    /// <summary>Without a living enemy a step is refused and blocks the GCD.</summary>
    public static bool ShouldDanceStep(bool hasProc, bool enemyAlive) => hasProc && enemyAlive;

    public static bool ShouldOpenDance(bool anyProc, bool enemyAlive) => !anyProc && enemyAlive;

    /// <summary>Occult Mage Masher lasts 60s; not worth it on a target dying sooner than this.</summary>
    public const float MageMasherMinTtkSeconds = 10f;

    /// <summary>Only when the target lacks it from anyone and has not resisted it. Unknown time-to-kill counts as long.</summary>
    public static bool ShouldMageMasher(
        PhantomConfig cfg, bool inCombat, bool targetHasMageMasher, bool targetResisted, float targetTtkSeconds)
        => inCombat
           && cfg.TimeMageUseMageMasher
           && !targetHasMageMasher
           && !targetResisted
           && targetTtkSeconds >= MageMasherMinTtkSeconds;

    /// <summary>
    /// Occult Slowga deals no damage, so it waits out the 30s Slow. A target that resisted it never gets the status
    /// and is then left alone.
    /// </summary>
    public static bool ShouldSlowga(
        PhantomConfig cfg, bool inCombat, bool targetAlreadySlowed, bool targetIsCriticalEncounterMob,
        bool targetResistedSlowga = false)
        => inCombat
           && cfg.TimeMageUseSlowga
           && !targetAlreadySlowed
           && !targetIsCriticalEncounterMob
           && !targetResistedSlowga;

    /// <summary>
    /// Occult Missile (75% of current HP on a coin flip) is not used on critical-encounter or FATE enemies, as in RSR.
    /// The game files do not say which enemies resist it.
    /// </summary>
    public static bool ShouldMissile(bool targetIsCriticalEncounterMob, bool targetIsFateMob)
        => !targetIsCriticalEncounterMob && !targetIsFateMob;

    /// <summary>Necromancer elemental nukes, one shared 40s recast.</summary>
    public const uint DeepFreezeId = 49098;   // ice
    public const uint HellWindId = 49099;     // wind
    public const uint ChaosDriveId = 49100;   // lightning

    /// <summary>A matched weakness is 520 potency instead of 400 under Drain Touch; unknown or fire falls back to ice.</summary>
    public static uint SelectElementalNuke(Daedalus.Services.Occult.OccultElement? knownWeakness)
        => NecromancerNukeOrder(knownWeakness)[0];

    /// <summary>
    /// All three, best match first, so an unlearned pick (Deep Freeze Lv2, Hell Wind Lv3, Chaos Drive Lv4) falls
    /// through to the next. They share a recast, so the extra pushes cost nothing.
    /// </summary>
    public static uint[] NecromancerNukeOrder(Daedalus.Services.Occult.OccultElement? knownWeakness)
    {
        if (knownWeakness is { } w)
        {
            if ((w & Daedalus.Services.Occult.OccultElement.Ice) != 0)
                return [DeepFreezeId, HellWindId, ChaosDriveId];
            if ((w & Daedalus.Services.Occult.OccultElement.Wind) != 0)
                return [HellWindId, DeepFreezeId, ChaosDriveId];
            if ((w & Daedalus.Services.Occult.OccultElement.Lightning) != 0)
                return [ChaosDriveId, DeepFreezeId, HellWindId];
        }

        // Deep Freeze is the earliest unlock.
        return [DeepFreezeId, HellWindId, ChaosDriveId];
    }

    /// <summary>
    /// Occult White Wind heals the party for the caster's current HP, so a healthy caster is the best case; the self
    /// floor only stops a heal worth almost nothing.
    /// </summary>
    public const float WhiteWindPartyAvgHpPct = 0.80f;
    public const float WhiteWindSelfHpFloorPct = 0.40f;

    public static bool ShouldWhiteWind(float partyAvgHpPct, float selfHpPct, bool inCombat)
        => inCombat && partyAvgHpPct < WhiteWindPartyAvgHpPct && selfHpPct > WhiteWindSelfHpFloorPct;

    /// <summary>Phantom Blue Mage Aero grades, one button.</summary>
    public const uint OccultAeroId = 49085;
    public const uint OccultAeroIIId = 49089;
    public const uint OccultAeroIIIId = 49091;

    /// <summary>
    /// Blue Mage learns from enemies, so level says nothing about which grade is known: all are pushed best-first
    /// and the duty-bar gate picks the one on the bar.
    /// </summary>
    public static readonly uint[] AeroGradesDescending = [OccultAeroIIIId, OccultAeroIIId, OccultAeroId];

    public static bool ShouldOccultCure(PhantomConfig cfg, float selfHpPct, bool inCombat)
        => inCombat && selfHpPct < cfg.RedMageCureHpPct;

    /// <summary>
    /// Occult Cure III is a 3,000 MP area heal, and "injured" starts at 95%, so the party-average bar keeps it off
    /// chip damage.
    /// </summary>
    public const int CureIIIMinInjured = 2;
    public const float CureIIIPartyAvgHpPct = 0.80f;

    public static bool ShouldOccultCureIII(float partyAvgHpPct, int injuredCount, bool inCombat)
        => inCombat && injuredCount >= CureIIIMinInjured && partyAvgHpPct < CureIIIPartyAvgHpPct;

    /// <summary>Phantom Red Mage elemental nukes, one shared 30s recast.</summary>
    public const uint OccultFireIIId = 49092;
    public const uint OccultBlizzardIIId = 49095;
    public const uint OccultThunderIIId = 49096;

    /// <summary>300 potency, 390 on a matched weakness; unknown or wind falls back to Fire.</summary>
    public static uint SelectRedMageNuke(Daedalus.Services.Occult.OccultElement? knownWeakness)
        => RedMageNukeOrder(knownWeakness)[0];

    /// <summary>
    /// All three, best match first, so a refused pick (unlearned, not slotted, out of range) falls through to the
    /// next. They share a recast, so the extra pushes cost nothing.
    /// </summary>
    public static uint[] RedMageNukeOrder(Daedalus.Services.Occult.OccultElement? knownWeakness)
    {
        if (knownWeakness is { } w)
        {
            if ((w & Daedalus.Services.Occult.OccultElement.Fire) != 0)
                return [OccultFireIIId, OccultBlizzardIIId, OccultThunderIIId];
            if ((w & Daedalus.Services.Occult.OccultElement.Ice) != 0)
                return [OccultBlizzardIIId, OccultFireIIId, OccultThunderIIId];
            if ((w & Daedalus.Services.Occult.OccultElement.Lightning) != 0)
                return [OccultThunderIIId, OccultFireIIId, OccultBlizzardIIId];
        }

        // Fire is the earliest unlock.
        return [OccultFireIIId, OccultBlizzardIIId, OccultThunderIIId];
    }

    /// <summary>Phantom Summoner nukes, one shared 60s recast. Thunderstorm is wind.</summary>
    public const uint HellfireId = 49080;
    public const uint JudgmentBoltId = 49081;
    public const uint ThunderstormId = 49083;

    /// <summary>600 potency, 780 on a matched weakness; there is no ice nuke, so ice falls back to Hellfire.</summary>
    public static uint SelectSummonerNuke(Daedalus.Services.Occult.OccultElement? knownWeakness)
        => SummonerNukeOrder(knownWeakness)[0];

    /// <summary>
    /// All three, best match first, so an unlearned pick (Thunderstorm is Lv4) falls through to the next. They share
    /// a recast, so the extra pushes cost nothing.
    /// </summary>
    public static uint[] SummonerNukeOrder(Daedalus.Services.Occult.OccultElement? knownWeakness)
    {
        if (knownWeakness is { } w)
        {
            if ((w & Daedalus.Services.Occult.OccultElement.Fire) != 0)
                return [HellfireId, JudgmentBoltId, ThunderstormId];
            if ((w & Daedalus.Services.Occult.OccultElement.Lightning) != 0)
                return [JudgmentBoltId, HellfireId, ThunderstormId];
            if ((w & Daedalus.Services.Occult.OccultElement.Wind) != 0)
                return [ThunderstormId, HellfireId, JudgmentBoltId];
        }

        // Hellfire is the earliest unlock.
        return [HellfireId, JudgmentBoltId, ThunderstormId];
    }

    /// <summary>Phantom Black Mage III-tier nukes, each on its own 40s recast.</summary>
    public const uint OccultFireIIIId = 49072;
    public const uint OccultBlizzardIIIId = 49073;
    public const uint OccultThunderIIIId = 49074;

    /// <summary>
    /// Separate recasts, so the weakness decides which leads (520 potency on a match, 400 otherwise) and the
    /// others still fire.
    /// </summary>
    public static uint[] BlackMageNukeOrder(Daedalus.Services.Occult.OccultElement? knownWeakness)
    {
        var w = knownWeakness ?? Daedalus.Services.Occult.OccultElement.None;

        // An enemy can have more than one weakness: every matched element goes ahead of every unmatched one.
        var matched = new List<uint>();
        var rest = new List<uint>();
        void Place(uint id, Daedalus.Services.Occult.OccultElement element)
            => ((w & element) != 0 ? matched : rest).Add(id);

        Place(OccultFireIIIId, Daedalus.Services.Occult.OccultElement.Fire);
        Place(OccultBlizzardIIIId, Daedalus.Services.Occult.OccultElement.Ice);
        Place(OccultThunderIIIId, Daedalus.Services.Occult.OccultElement.Lightning);

        matched.AddRange(rest);
        return matched.ToArray();
    }

    /// <summary>Phantom Ninja scrolls, each on its own 60s recast.</summary>
    public const uint LightningScrollId = 49064;
    public const uint FlameScrollId = 49065;

    /// <summary>Which scroll goes first: the matched element is 195 potency instead of 150, and the other follows.</summary>
    public static uint PreferredScroll(Daedalus.Services.Occult.OccultElement? knownWeakness)
        => knownWeakness is { } w && (w & Daedalus.Services.Occult.OccultElement.Fire) != 0
            ? FlameScrollId
            : LightningScrollId;

    /// <summary>
    /// The Necromancer nukes cost 10% max HP and put Doom on the caster for 10s, cleared only by a heal to full.
    /// Opt-in; never with Doom already up; only above the HP floor; and with Drain Touch (HP cannot drop below 1)
    /// when required.
    /// </summary>
    public static bool ShouldFireDoomNuke(
        PhantomConfig cfg, float selfHpPct, bool hasDoom, bool hasDrainTouchBuff)
    {
        if (!cfg.NecromancerUseDeepFreeze)
            return false;
        if (hasDoom)
            return false;
        if (selfHpPct < cfg.NecromancerDeepFreezeMinHpPercent)
            return false;
        if (cfg.NecromancerDeepFreezeRequireDrainTouch && !hasDrainTouchBuff)
            return false;
        return true;
    }
}

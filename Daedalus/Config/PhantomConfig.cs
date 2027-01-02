using System.Collections.Generic;

namespace Daedalus.Config;

/// <summary>One recorded coffer spawn point. Position is stored flat rather than as a Vector3 for the config round trip.</summary>
public sealed class ChestLedgerEntry
{
    public ushort Zone { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float Z { get; set; }

    /// <summary>Most-observed tier at this spot, derived from <see cref="TierCounts"/>.</summary>
    public string Tier { get; set; } = "Unknown";

    /// <summary>
    /// Times each tier was seen at this spot, e.g. {"Bronze":3,"Silver":1}. A spot can produce different tiers on
    /// different spawns, and two toons can disagree.
    /// </summary>
    public Dictionary<string, int> TierCounts { get; set; } = [];

    public int TimesSeen { get; set; }

    /// <summary>
    /// Times a coffer at this spot was seen opened, by anyone: the Opened flag transition (or a nearby despawn)
    /// carries no owner, so other players' chests count too.
    /// </summary>
    public int TimesOpened { get; set; }

    /// <summary>
    /// Seen while "Cache Me if You Can" (the pot FATE treasure hunt) was up; a hunt coffer is otherwise
    /// indistinguishable from a world coffer. Sticky once true.
    /// </summary>
    public bool FoundDuringTreasureHunt { get; set; }

    /// <summary>
    /// <c>EventObj</c> coffers come from pots (the hidden hunt coffer); <c>Treasure</c> chests are rolled per player
    /// on entering the instance, so a spot's tier holds within a visit and re-rolls on the next. Never pool the two.
    /// </summary>
    public string Source { get; set; } = "Treasure";

    /// <summary>
    /// Object BaseId, to tell coffer types apart where name and kind match (carrot chests are expected to be
    /// EventObj too). Pot Gold Coffer = 2014741; carrot chest id unknown.
    /// </summary>
    public uint BaseId { get; set; }

    public long FirstSeenUnixSeconds { get; set; }
    public long LastSeenUnixSeconds { get; set; }
}

/// <summary>One remembered pot FATE spawn, in Unix seconds so the config round trip cannot lose the UTC kind.</summary>
public sealed class PotFateSighting
{
    public long LastSeenUnixSeconds { get; set; }

    /// <summary>Cycle measured from two observed spawns; null while only the default is known.</summary>
    public double? CycleSeconds { get; set; }
}

/// <summary>Occult Crescent phantom action settings. Thresholds default to RSR PhantomDefault's values.</summary>
public sealed class PhantomConfig
{
    /// <summary>Master toggle for the phantom action layer (in zone only).</summary>
    public bool EnablePhantomActions { get; set; } = true;

    /// <summary>
    /// Pot FATE sighting history, keyed "{territoryId}:{fateName}". Persisted because the countdown comes from
    /// observation and would be lost on every reload.
    /// </summary>
    public Dictionary<string, PotFateSighting> PotFateHistory { get; set; } = [];

    /// <summary>
    /// Hold phantom damage actions for the main job's burst window; survival and utility actions ignore it. Off by
    /// default: phantom potency scales with item level, so a phantom nuke out-damages the job GCD it displaces.
    /// </summary>
    public bool SaveDamageForBurst { get; set; } = false;

    /// <summary>
    /// Briefly stop moving so a phantom hard cast can land. The layer refuses cast-time actions while moving, and
    /// moving is forced true whenever BMR AI or vNav steers, which silences a hard-cast kit on melee. Pauses only
    /// when BossMod says the spot is safe and nothing lands within the cast; the hold releases when it turns dangerous.
    /// </summary>
    public bool PauseMovementForPhantomCasts { get; set; } = true;

    /// <summary>
    /// Self-HP fraction below which Phantom Knight fires Occult Heal. High because it is an instant oGCD on a 5s
    /// recast; Pray is a weaponskill and stays behind its own toggle.
    /// </summary>
    private float _knightHealHpPct = 0.85f;
    public float KnightHealHpPct
    {
        get => _knightHealHpPct;
        set => _knightHealHpPct = System.Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Self-HP fraction below which Phantom Knight uses Pledge: a 10s invulnerability on a 120s recast, so a last
    /// resort.
    /// </summary>
    private float _knightPledgeHpPct = 0.30f;
    public float KnightPledgeHpPct
    {
        get => _knightPledgeHpPct;
        set => _knightPledgeHpPct = System.Math.Clamp(value, 0f, 1f);
    }

    /// <summary>Open the compact zone HUD (consumables, currency, shard banner) on entering Occult Crescent.</summary>
    public bool ShowOccultHud { get; set; } = true;

    public float FreelancerResuscitationHpPct { get; set; } = 0.70f;

    /// <summary>
    /// Raise dead party members with the phantom job's raise (Chemist's Revive or Phantom White Mage's Occult
    /// Raise). Independent of Swiftcast, and Occult Raise is instant.
    /// </summary>
    public bool UsePhantomRaise { get; set; } = true;

    /// <summary>
    /// Also raise dead players outside the party; in a 72-player Critical Encounter most bodies are strangers.
    /// Party members always come first.
    /// </summary>
    public bool RaiseNonPartyPlayers { get; set; } = true;

    /// <summary>
    /// Every coffer spawn point seen in an Occult zone, with its tier; only counted so far. Not cleared on leaving
    /// the zone: spawn points belong to the map, not the instance.
    /// </summary>
    public List<ChestLedgerEntry> ChestLedger { get; set; } = [];

    public bool UseTreasuresight { get; set; } = false;

    // Phantom self-buffs last about 30 minutes and survive a job switch. Cast beside a Knowledge Crystal they reach
    // every party member in the zone.

    /// <summary>Knight's Pray: -10% damage taken.</summary>
    public bool BuffCycleKnight { get; set; } = true;

    /// <summary>Bard's Romeo's Ballad: +10% phantom EXP, useful only while levelling phantom jobs.</summary>
    public bool BuffCycleBard { get; set; } = true;

    /// <summary>Monk's Counterstance: movement speed. Needs Monk Lv3.</summary>
    public bool BuffCycleMonk { get; set; } = true;

    /// <summary>Dancer's Quickstep: +2% damage dealt.</summary>
    public bool BuffCycleDancer { get; set; } = true;

    /// <summary>
    /// Re-collect once the weakest buff drops below this many seconds. Only buffs this character can hold count, so
    /// a locked job cannot pin the minimum at zero.
    /// </summary>
    public float BuffCycleRefreshSeconds { get; set; } = 600f;

    /// <summary>Run the cycle when the threshold trips. It switches job four times.</summary>
    public bool BuffCycleAutoRefresh { get; set; } = false;


    public bool KnightPrayAsHeal { get; set; } = false;

    /// <summary>Pledge on yourself as an emergency invulnerability. Ally targeting is not implemented.</summary>
    public bool KnightPledgeSelf { get; set; } = true;

    /// <summary>
    /// Lead the weakness-matched nuke with Occult Cure II so Dualcast makes it instant. Needs the Lv6 Dualcast trait
    /// and a known target element. Costs a GCD and 1,500 MP.
    /// </summary>
    public bool RedMagePrimeDualcastWithCure { get; set; } = true;

    /// <summary>MP below which priming stops (Cure II costs 1,500 a cast).</summary>
    public int RedMagePrimeMpFloor { get; set; } = Rotation.Phantom.PhantomBandRules.DualcastPrimeMpFloor;

    /// <summary>
    /// Keep Slow on the pull with Occult Slowga: no damage, 1.5s cast, Slow +80% for 30s on the target and everything
    /// within 5y. The only action a Lv1 Time Mage has.
    /// </summary>
    public bool TimeMageUseSlowga { get; set; } = true;

    /// <summary>Occult Mage Masher: -10% magic attack for 60s, 30s-recast oGCD (Lv3).</summary>
    public bool TimeMageUseMageMasher { get; set; } = true;

    /// <summary>Strip an enemy's damage/evasion buff with Occult Dispel (Lv.4, GCD).</summary>
    public bool TimeMageUseDispel { get; set; } = true;

    /// <summary>Occult Quick on self in combat (Lv.5, 120s): faster casts and GCDs for 20s.</summary>
    public bool TimeMageUseQuick { get; set; } = true;

    public float MonkKickMaxRangeYalms { get; set; } = 5f;
    public int MonkChakraMpThreshold { get; set; } = 3000;
    public float MonkChakraHpPct { get; set; } = 0.30f;

    /// <summary>
    /// On: Occult Potion only ever targets the player. Off: it goes to whichever party member (the
    /// player included) has the lowest HP fraction below <see cref="ChemistPotionHpPct"/>, within 30y.
    /// </summary>
    public bool ChemistPotionSelfOnly { get; set; } = true;
    public float ChemistPotionHpPct { get; set; } = 0.50f;
    /// <summary>
    /// On: Occult Ether only ever targets the player. Off: it goes to whichever party member (the
    /// player included) is lowest on MP below <see cref="ChemistEtherMpThreshold"/>, within 30y.
    /// </summary>
    public bool ChemistEtherSelfOnly { get; set; } = true;
    public int ChemistEtherMpThreshold { get; set; } = 2000;

    /// <summary>
    /// Occult Potions Occult Ether will not dip into, kept back for HP. Both actions consume the same
    /// item, so without this an MP top-up can spend the last potion an HP emergency needed. Only
    /// Ether honours it; Occult Potion always may use the reserve.
    /// </summary>
    public int ChemistPotionReserve { get; set; } = 1;
    public float ChemistElixirPartyHpPct { get; set; } = 0.30f;

    public bool OracleUseJudgment { get; set; } = true;
    public bool OracleUseCleansing { get; set; } = true;
    public bool OracleUseBlessing { get; set; } = true;
    public bool OracleUseStarfall { get; set; } = true;
    public bool OracleSaveInvulnForStarfall { get; set; } = true;
    public float OracleJudgmentPartyHpPct { get; set; } = 0.70f;
    public float OracleBlessingPartyHpPct { get; set; } = 0.50f;

    /// <summary>Preferred cannon when the target takes both blind and paralysis.</summary>
    public bool CannoneerPreferDarkCannon { get; set; } = true;
    /// <summary>Cannon used when the target is immune to both debuffs.</summary>
    public bool CannoneerImmuneFallbackDark { get; set; } = true;

    public bool GeomancerSuspendInCombat { get; set; } = false;
    public bool GeomancerSuspendOutOfCombat { get; set; } = false;

    /// <summary>Self-HP fraction below which Occult Cure II is cast (40,000 potency, 1,500 MP, 1.5s cast).</summary>
    private float _redMageCureHpPct = 0.60f;
    public float RedMageCureHpPct
    {
        get => _redMageCureHpPct;
        set => _redMageCureHpPct = System.Math.Clamp(value, 0.10f, 1f);
    }

    /// <summary>
    /// Deep Freeze: 30y line nuke that costs 10% of max HP and dooms the caster for 10s; only a heal to full HP
    /// dispels the Doom. Turn on only when something reliably tops this toon to 100% in time.
    /// </summary>
    public bool NecromancerUseDeepFreeze { get; set; } = false;

    /// <summary>HP fraction needed before Deep Freeze may fire.</summary>
    private float _necromancerDeepFreezeMinHpPercent = 0.95f;
    public float NecromancerDeepFreezeMinHpPercent
    {
        get => _necromancerDeepFreezeMinHpPercent;
        set => _necromancerDeepFreezeMinHpPercent = System.Math.Clamp(value, 0.5f, 1f);
    }

    /// <summary>
    /// Require Drain Touch ("attacks cannot reduce own HP below 1") before Deep Freeze; it also raises the potency
    /// (300 to 400, 390 to 520 on ice-weak targets).
    /// </summary>
    public bool NecromancerDeepFreezeRequireDrainTouch { get; set; } = true;

    /// <summary>
    /// Hold Deep Freeze on enemies learned not to be ice-weak. Enemies with unknown weakness are allowed, so this
    /// never locks the action out before anything is learned.
    /// </summary>
    public bool NecromancerMatchElementalWeakness { get; set; } = true;

    /// <summary>
    /// Doomsday: unaspected (350, or 500 under Drain Touch), own 120s recast, strips one beneficial status under
    /// Drain Touch. Dooms the caster like the elemental nukes.
    /// </summary>
    public bool NecromancerUseDoomsday { get; set; } = false;
}

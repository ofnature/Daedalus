using System.Collections.Generic;
using Daedalus.Models.Action;

namespace Daedalus.Data;

/// <summary>
/// Instinctual affinity. Each instinctual weaponskill has one and grants the matching
/// "&lt;affinity&gt; Heart" buff for 7s; chaining into the successor completes an intentional combo.
/// The cycle is Volant, Rampant, Durant, Eldritch, then back to Volant.
/// </summary>
public enum InstinctAffinity : byte
{
    None = 0,

    // Tier 1, the four Hearts.
    Volant = 1,
    Rampant = 2,
    Durant = 3,
    Eldritch = 4,

    // Tier 2, carried by the upgraded skills. The game also uses these names for the tier-1
    // combos (see IntentionalCombo).
    Sunstrider = 5,
    Moonstalker = 6,
}

/// <summary>Which rung of the instinct ladder an affinity sits on.</summary>
public enum InstinctTier : byte
{
    None = 0,

    /// <summary>Volant, Rampant, Durant, Eldritch.</summary>
    Hearts = 1,

    /// <summary>Sunstrider and Moonstalker, carried by the upgraded instinctual skills.</summary>
    Upgraded = 2,
}

/// <summary>Which combo a transition completes; the two tier-1 combos alternate around the cycle.</summary>
public enum IntentionalCombo : byte
{
    None = 0,

    /// <summary>Tier 1: Volant to Rampant, Durant to Eldritch.</summary>
    Sunstrider = 1,

    /// <summary>Tier 1: Rampant to Durant, Eldritch to Volant.</summary>
    Moonstalker = 2,

    /// <summary>Tier 2 (the game calls it an infinitive combo): Sunstrider into Moonstalker or back.</summary>
    Universality = 3,
}

/// <summary>
/// Familiar classification. Borrow turns it into the matching Kinship, which decides what Beast
/// Mode does.
/// </summary>
public enum BeastClassification : byte
{
    Unknown = 0,
    Beastkin = 1,
    Wavekin = 2,
    Vilekin = 3,
    Scalekin = 4,
    Cloudkin = 5,
    Soulkin = 6,
    Seedkin = 7,
    Ashkin = 8,
}

/// <summary>What kind of thing a Beastmaster action is.</summary>
public enum BstArchetype : byte
{
    Unknown = 0,

    /// <summary>The Smash Axe, Axeblade Bite, Shieldsplitter chain.</summary>
    ComboWeaponskill = 1,

    /// <summary>Carries an <see cref="InstinctAffinity"/> and spends TP.</summary>
    Instinctual = 2,

    /// <summary>Summons a familiar. Three separate actions, one per Battlehorn slot.</summary>
    Battlehorn = 3,

    /// <summary>Orders the familiar's Aetheric Burst; the familiar then retreats.</summary>
    PartingBlow = 4,

    /// <summary>Orders the familiar's instinctual skill; grants one of the four Hearts.</summary>
    Trick = 5,

    /// <summary>Familiar-unique, requires One with Nature.</summary>
    TemperedRelease = 6,

    /// <summary>Grants Kinship from the familiar's classification; requires One with Nature.</summary>
    Borrow = 7,

    /// <summary>Changes according to the Kinship granted by Borrow.</summary>
    BeastMode = 8,

    /// <summary>Out-of-combat capture flow: Gauge checks odds, Capture applies Interest Captured.</summary>
    Capture = 9,

    /// <summary>Spends Instinct stacks to refill a TP gauge.</summary>
    Rally = 10,

    /// <summary>Shield Charge. A dash, so it goes through the same leap safety checks as other gap closers.</summary>
    GapCloser = 11,

    /// <summary>Everything else.</summary>
    Other = 12,
}

/// <summary>
/// Beastmaster (ClassJob 43) action data from the client's sheets. Covers actions up to level 40;
/// Trick's id (47093) sits outside the 448xx block, so later actions may be keyed differently.
/// The familiar's own skills are not here.
/// </summary>
public static class BSTActions
{
    /// <param name="ActionId">Row id.</param>
    /// <param name="Name">Display name.</param>
    /// <param name="MinLevel">Unlock level.</param>
    /// <param name="Archetype">Which kind of action this is.</param>
    /// <param name="Potency">Base potency; 0 where the sheet does not state one.</param>
    /// <param name="UpgradedPotency">
    /// Potency from <paramref name="UpgradeLevel"/> on; 0 when the action has one potency at every level.
    /// Read through <see cref="PotencyAt"/>.
    /// </param>
    /// <param name="UpgradeLevel">The level <paramref name="UpgradedPotency"/> applies from.</param>
    /// <param name="ComboPotency">Potency when the combo condition is met; 0 if not a combo action.</param>
    /// <param name="Affinity">Instinct affinity for <see cref="BstArchetype.Instinctual"/>.</param>
    /// <param name="RecastSeconds">Recast from the sheet.</param>
    /// <param name="ComboTpGain">
    /// Player TP gained when the combo condition is met; 0 if none. The combos are the job's TP source,
    /// and instinctual skills need <see cref="InstinctualMinTpCost"/> before they can be pressed.
    /// </param>
    /// <param name="RangeYalms">Range from the tooltip.</param>
    /// <param name="EffectRadiusYalms">AoE radius around the target; 0 for single target.</param>
    /// <param name="IndependentRecast">
    /// The recast is the action's own and does not consume the GCD. True for the instinctual skills,
    /// which are weaponskills that must be dispatched like oGCDs.
    /// </param>
    public readonly record struct BstActionDef(
        uint ActionId,
        string Name,
        byte MinLevel,
        BstArchetype Archetype,
        int Potency = 0,
        int ComboPotency = 0,
        InstinctAffinity Affinity = InstinctAffinity.None,
        float RecastSeconds = 0f,
        int ComboTpGain = 0,
        float RangeYalms = 0f,
        float EffectRadiusYalms = 0f,
        bool IndependentRecast = false,
        int UpgradedPotency = 0,
        byte UpgradeLevel = 0)
    {
        /// <summary>The potency at <paramref name="level"/>, which may be a synced level.</summary>
        public int PotencyAt(byte level) => UpgradedPotency > 0 && level >= UpgradeLevel ? UpgradedPotency : Potency;
    }

    public const byte LevelCap = 50;

    /// <summary>
    /// Instinctual skills spend the whole TP gauge and scale with it: 400 at the 100 minimum,
    /// rising to 1,000 as TP nears maximum.
    /// </summary>
    public const int InstinctualMinPotency = 400;

    /// <summary>Potency at a full TP gauge.</summary>
    public const int InstinctualMaxPotency = 1000;

    /// <summary>
    /// Flat TP cost of the upgraded instinctual skills (Brutal Rage, Hawkish Talons, Risen Fall,
    /// Calamity). The gauge maximum is therefore between 250 and 999.
    /// </summary>
    public const int UpgradedInstinctualTpCost = 250;

    /// <summary>All four upgraded skills: 1,200 in a 6y burst.</summary>
    public const int UpgradedInstinctualPotency = 1200;

    /// <summary>
    /// Minimum TP for the instinctual skills (player gauge) and for Trick (familiar gauge).
    /// </summary>
    public const int InstinctualMinTpCost = 100;

    /// <summary>Familiar TP that Parting Blow grants; a different gauge from the player's ComboTpGain.</summary>
    public const int PartingBlowFamiliarTpGain = 24;

    /// <summary>Rally's base player-TP refill, before Mastered Instinct stacks.</summary>
    public const int RallyBaseTpGain = 40;

    /// <summary>Rallying Cheer's base familiar-TP refill, before Natural Instinct stacks.</summary>
    public const int RallyingCheerBaseTpGain = 30;

    /// <summary>TP per Mastered Instinct (Rally) or Natural Instinct (Rallying Cheer) stack.</summary>
    public const int InstinctStackTpGain = 70;

    /// <summary>Borrow's Kinship; the timer is paused while the familiar is summoned.</summary>
    public const float KinshipDurationSeconds = 90f;

    /// <summary>What Beast Mode does under the Kinship Borrow grants for this classification.</summary>
    public static string KinshipEffectFor(BeastClassification classification) => classification switch
    {
        BeastClassification.Beastkin => "reduces physical vulnerability",
        BeastClassification.Vilekin => "increases block rate",
        BeastClassification.Cloudkin => "bolsters movement",
        BeastClassification.Seedkin => "inflicts poison and weakening effects",
        BeastClassification.Wavekin => "deals ranged magic damage to a single target",
        BeastClassification.Scalekin => "absorbs magic damage",
        BeastClassification.Soulkin => "interrupts a single target",
        BeastClassification.Ashkin => "removes a detrimental effect",
        _ => "unknown",
    };

    public const float HeartDurationSeconds = 7f;

    public static readonly IReadOnlyList<BstActionDef> All =
    [
        new(44879, "Smash Axe", 1, BstArchetype.ComboWeaponskill, Potency: 100, RecastSeconds: 2.5f, RangeYalms: 3f, UpgradedPotency: 160, UpgradeLevel: 38),
        new(44883, "Axeblade Bite", 2, BstArchetype.ComboWeaponskill, Potency: 260, ComboPotency: 500, RecastSeconds: 2.5f, ComboTpGain: 13, RangeYalms: 3f),
        new(44885, "Shieldsplitter", 12, BstArchetype.ComboWeaponskill, Potency: 280, ComboPotency: 600, RecastSeconds: 2.5f, ComboTpGain: 15, RangeYalms: 3f),

        new(44884, "Avalanche Axe", 4, BstArchetype.Instinctual, Potency: InstinctualMinPotency, Affinity: InstinctAffinity.Rampant, RecastSeconds: 5f, RangeYalms: 3f, IndependentRecast: true),
        new(44887, "Mistral Axe", 8, BstArchetype.Instinctual, Potency: InstinctualMinPotency, Affinity: InstinctAffinity.Durant, RecastSeconds: 5f, RangeYalms: 3f, IndependentRecast: true),
        new(44888, "Spinning Axe", 14, BstArchetype.Instinctual, Potency: InstinctualMinPotency, Affinity: InstinctAffinity.Eldritch, RecastSeconds: 5f, RangeYalms: 3f, IndependentRecast: true),
        new(44889, "Gale Axe", 16, BstArchetype.Instinctual, Potency: InstinctualMinPotency, Affinity: InstinctAffinity.Volant, RecastSeconds: 5f, RangeYalms: 3f, IndependentRecast: true),

        new(44881, "First Battlehorn", 1, BstArchetype.Battlehorn, RecastSeconds: 2f),
        new(44892, "Second Battlehorn", 10, BstArchetype.Battlehorn, RecastSeconds: 2f),
        new(44894, "Third Battlehorn", 20, BstArchetype.Battlehorn, RecastSeconds: 2f),
        // The Heart Trick grants depends on the familiar, so it has no fixed affinity.
        new(47093, "Trick", 8, BstArchetype.Trick, RecastSeconds: 3f, RangeYalms: 30f),
        new(44891, "Parting Blow", 6, BstArchetype.PartingBlow, Potency: 1000, RecastSeconds: 10f, RangeYalms: 25f, EffectRadiusYalms: 8f),
        new(44890, "Tempered Release", 18, BstArchetype.TemperedRelease, RecastSeconds: 30f),
        new(44895, "Borrow", 22, BstArchetype.Borrow, RecastSeconds: 30f),
        new(44886, "Beast Mode", 22, BstArchetype.BeastMode, RecastSeconds: 2.5f),

        new(44882, "Gauge", 1, BstArchetype.Capture, RecastSeconds: 3f),
        new(44880, "Capture", 1, BstArchetype.Capture, Potency: 100, RecastSeconds: 2.5f),

        // Cannot be used while bound. Three charges from level 36.
        new(44893, "Shield Charge", 24, BstArchetype.GapCloser, Potency: 220, RecastSeconds: 60f, RangeYalms: 20f, EffectRadiusYalms: 6f, UpgradedPotency: 300, UpgradeLevel: 38),
        new(44905, "Rally", 28, BstArchetype.Rally, RecastSeconds: 120f),
        new(44904, "Rallying Cheer", 40, BstArchetype.Rally, RecastSeconds: 120f),
    ];

    /// <summary>The affinity that completes an intentional combo after <paramref name="previous"/>.</summary>
    public static InstinctAffinity NextInCycle(InstinctAffinity previous) => previous switch
    {
        InstinctAffinity.Volant => InstinctAffinity.Rampant,
        InstinctAffinity.Rampant => InstinctAffinity.Durant,
        InstinctAffinity.Durant => InstinctAffinity.Eldritch,
        InstinctAffinity.Eldritch => InstinctAffinity.Volant,

        // Tier 2: the two upgraded affinities alternate.
        InstinctAffinity.Sunstrider => InstinctAffinity.Moonstalker,
        InstinctAffinity.Moonstalker => InstinctAffinity.Sunstrider,

        _ => InstinctAffinity.None,
    };

    /// <summary>
    /// The Heart that sets <paramref name="next"/> up to complete an intentional combo. None for
    /// anything but the four Hearts.
    /// </summary>
    public static InstinctAffinity PreviousInCycle(InstinctAffinity next) => next switch
    {
        InstinctAffinity.Rampant => InstinctAffinity.Volant,
        InstinctAffinity.Durant => InstinctAffinity.Rampant,
        InstinctAffinity.Eldritch => InstinctAffinity.Durant,
        InstinctAffinity.Volant => InstinctAffinity.Eldritch,
        _ => InstinctAffinity.None,
    };

    public static InstinctTier TierOf(InstinctAffinity affinity) => affinity switch
    {
        InstinctAffinity.Volant or InstinctAffinity.Rampant
            or InstinctAffinity.Durant or InstinctAffinity.Eldritch => InstinctTier.Hearts,
        InstinctAffinity.Sunstrider or InstinctAffinity.Moonstalker => InstinctTier.Upgraded,
        _ => InstinctTier.None,
    };

    /// <summary>Which intentional combo the transition scores, or None when it is not a valid one.</summary>
    public static IntentionalCombo ComboFor(InstinctAffinity previous, InstinctAffinity next)
    {
        if (next == InstinctAffinity.None || NextInCycle(previous) != next)
            return IntentionalCombo.None;

        return previous switch
        {
            InstinctAffinity.Volant => IntentionalCombo.Sunstrider,
            InstinctAffinity.Durant => IntentionalCombo.Sunstrider,
            InstinctAffinity.Rampant => IntentionalCombo.Moonstalker,
            InstinctAffinity.Eldritch => IntentionalCombo.Moonstalker,

            InstinctAffinity.Sunstrider or InstinctAffinity.Moonstalker => IntentionalCombo.Universality,

            _ => IntentionalCombo.None,
        };
    }

    #region ActionDefinitions the rotation fires

    // The same actions as All, in the scheduler's shape. ArtemisCatalogTests keeps the two in step.

    /// <summary>Combo starter.</summary>
    public static readonly ActionDefinition SmashAxe = new()
    {
        ActionId = 44879, Name = "Smash Axe", MinLevel = 1,
        Category = ActionCategory.GCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 2.5f, Range = 3f, DamagePotency = 100,
    };

    /// <summary>Combo from Smash Axe; +13 player TP.</summary>
    public static readonly ActionDefinition AxebladeBite = new()
    {
        ActionId = 44883, Name = "Axeblade Bite", MinLevel = 2,
        Category = ActionCategory.GCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 2.5f, Range = 3f, DamagePotency = 260,
    };

    /// <summary>Combo from Axeblade Bite; +15 player TP.</summary>
    public static readonly ActionDefinition Shieldsplitter = new()
    {
        ActionId = 44885, Name = "Shieldsplitter", MinLevel = 12,
        Category = ActionCategory.GCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 2.5f, Range = 3f, DamagePotency = 280,
    };

    // The instinctual skills are weaponskills, but their recast is independent of the GCD, so they
    // are oGCD here to be woven.

    /// <summary>Rampant.</summary>
    public static readonly ActionDefinition AvalancheAxe = new()
    {
        ActionId = 44884, Name = "Avalanche Axe", MinLevel = 4,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 5f, Range = 3f, DamagePotency = InstinctualMinPotency,
    };

    /// <summary>Durant.</summary>
    public static readonly ActionDefinition MistralAxe = new()
    {
        ActionId = 44887, Name = "Mistral Axe", MinLevel = 8,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 5f, Range = 3f, DamagePotency = InstinctualMinPotency,
    };

    /// <summary>Eldritch.</summary>
    public static readonly ActionDefinition SpinningAxe = new()
    {
        ActionId = 44888, Name = "Spinning Axe", MinLevel = 14,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 5f, Range = 3f, DamagePotency = InstinctualMinPotency,
    };

    /// <summary>Volant.</summary>
    public static readonly ActionDefinition GaleAxe = new()
    {
        ActionId = 44889, Name = "Gale Axe", MinLevel = 16,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 5f, Range = 3f, DamagePotency = InstinctualMinPotency,
    };

    /// <summary>Orders the familiar's instinctual skill; spends familiar TP.</summary>
    public static readonly ActionDefinition Trick = new()
    {
        ActionId = 47093, Name = "Trick", MinLevel = 8,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 3f, Range = 30f,
    };

    /// <summary>The familiar's Aetheric Burst; the familiar then retreats.</summary>
    public static readonly ActionDefinition PartingBlow = new()
    {
        ActionId = 44891, Name = "Parting Blow", MinLevel = 6,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 10f, Range = 25f, Radius = 8f, DamagePotency = 1000,
    };

    /// <summary>
    /// Orders the familiar's signature move; combat only, under One with Nature, so once per summon.
    /// Sent at the enemy: the sheet row reads self-targeted, but sent at the player the game answers
    /// "Invalid target." The game falls back to the player for party-buff releases.
    /// </summary>
    public static readonly ActionDefinition TemperedRelease = new()
    {
        ActionId = 44890, Name = "Tempered Release", MinLevel = 18,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 30f, Range = 30f,
    };

    /// <summary>Spends Mastered Instinct for player TP: 40, plus 70 per stack. Combat only.</summary>
    public static readonly ActionDefinition Rally = new()
    {
        ActionId = 44905, Name = "Rally", MinLevel = 28,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
        RecastTime = 120f,
    };

    /// <summary>Spends Natural Instinct for familiar TP: 30, plus 70 per stack.</summary>
    public static readonly ActionDefinition RallyingCheer = new()
    {
        ActionId = 44904, Name = "Rallying Cheer", MinLevel = 40,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
        RecastTime = 120f,
    };

    /// <summary>Rushes the target and hits everything within 6y of it.</summary>
    public static readonly ActionDefinition ShieldCharge = new()
    {
        ActionId = 44893, Name = "Shield Charge", MinLevel = 24,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 60f, Range = 20f, Radius = 6f, DamagePotency = 220,
    };

    /// <summary>Takes the familiar's Kinship, which turns Beast Mode into that kin's action. Needs One with Nature.</summary>
    public static readonly ActionDefinition Borrow = new()
    {
        ActionId = 44895, Name = "Borrow", MinLevel = 22,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
        RecastTime = 30f,
    };

    /// <summary>
    /// Crucible duty action: the familiar takes top enmity (15s) and covers the beastmaster, taking all
    /// damage meant for them (45s). Only usable while the duty has put it on the duty bar.
    /// </summary>
    public static readonly ActionDefinition Snarl = new()
    {
        ActionId = 46751, Name = "Snarl", MinLevel = 1,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        RecastTime = 15f, Range = 25f,
    };

    /// <summary>
    /// Crucible duty action: the beastmaster takes top enmity (30s) and the familiar's Cover ends. Only
    /// usable while the duty has put it on the duty bar.
    /// </summary>
    public static readonly ActionDefinition Challenge = new()
    {
        ActionId = 46750, Name = "Challenge", MinLevel = 1,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        RecastTime = 15f, Range = 25f,
    };

    /// <summary>"Covered": on the beastmaster while the familiar takes their damage (Snarl).</summary>
    public const uint CoveredStatusId = 4352;

    /// <summary>The button Borrow transforms. Pressed by its base id; the game substitutes.</summary>
    public static readonly ActionDefinition BeastMode = new()
    {
        ActionId = 44886, Name = "Beast Mode", MinLevel = 22,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
        RecastTime = 2.5f,
    };

    /// <summary>The same button aimed at the enemy, for the one Kinship action that hits something (Soul Crush).</summary>
    public static readonly ActionDefinition BeastModeAtEnemy = new()
    {
        ActionId = 44886, Name = "Beast Mode", MinLevel = 22,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 2.5f, Range = 3f,
    };

    /// <summary>
    /// The same button aimed at an enemy at range, for Quelling Wave. No range of its own: the game's action status
    /// (asked before pushing) is what says the enemy is in reach.
    /// </summary>
    public static readonly ActionDefinition BeastModeRanged = new()
    {
        ActionId = 44886, Name = "Beast Mode", MinLevel = 22,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 2.5f,
    };

    // What Beast Mode becomes, one per Kinship. None can sit on a hotbar.
    public const uint BeastskinId = 44896;    // Beastkin: -25% physical damage taken, +5% crit, 30s
    public const uint VileskinId = 44897;     // Vilekin: 100% block, 15s
    public const uint CloudSkimId = 44898;    // Cloudkin: a 10y dash
    public const uint SeedsowerId = 44899;    // Seedkin: -10% damage dealt and a DoT within 6y, 60s
    public const uint QuellingWaveId = 44900; // Wavekin: 350-potency ranged spell (on the GCD) that strips a buff
    public const uint ScaleskinId = 44901;    // Scalekin: magic barrier, 8% of max HP
    public const uint SoulCrushId = 44902;    // Soulkin: 300 in melee and an interrupt
    public const uint ScouringAshId = 44903;  // Ashkin: cleanse, +10% HP when it removes something

    /// <summary>
    /// The three Battlehorns in slot order. In combat a horn's cooldown starts when its beast retreats;
    /// only the game's action status reports that.
    /// </summary>
    public static readonly ActionDefinition[] Battlehorns =
    [
        new()
        {
            ActionId = 44881, Name = "First Battlehorn", MinLevel = 1,
            Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
            CastTime = 1f, RecastTime = 2f,
        },
        new()
        {
            ActionId = 44892, Name = "Second Battlehorn", MinLevel = 10,
            Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
            CastTime = 1f, RecastTime = 2f,
        },
        new()
        {
            ActionId = 44894, Name = "Third Battlehorn", MinLevel = 20,
            Category = ActionCategory.oGCD, TargetType = ActionTargetType.Self,
            CastTime = 1f, RecastTime = 2f,
        },
    ];

    /// <summary>Scans a beast's capture odds. Out of combat only.</summary>
    public static readonly ActionDefinition Gauge = new()
    {
        ActionId = 44882, Name = "Gauge", MinLevel = 1,
        Category = ActionCategory.oGCD, TargetType = ActionTargetType.SingleEnemy,
        RecastTime = 3f, Range = 25f,
    };

    /// <summary>Applies Interest Captured; the capture succeeds if the beast dies while it is up.</summary>
    public static readonly ActionDefinition Capture = new()
    {
        ActionId = 44880, Name = "Capture", MinLevel = 1,
        Category = ActionCategory.GCD, TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        RecastTime = 2.5f, Range = 3f, DamagePotency = 100,
    };

    /// <summary>How long Interest Captured lasts; the kill must land inside it.</summary>
    public const float CaptureWindowSeconds = 120f;

    /// <summary>The instinctual skill carrying each affinity, or null for None.</summary>
    public static ActionDefinition? InstinctualFor(InstinctAffinity affinity) => affinity switch
    {
        InstinctAffinity.Volant => GaleAxe,
        InstinctAffinity.Rampant => AvalancheAxe,
        InstinctAffinity.Durant => MistralAxe,
        InstinctAffinity.Eldritch => SpinningAxe,
        _ => null,
    };

    /// <summary>The affinity an instinctual action id carries, or None.</summary>
    public static InstinctAffinity AffinityOf(uint actionId) => actionId switch
    {
        44889 => InstinctAffinity.Volant,
        44884 => InstinctAffinity.Rampant,
        44887 => InstinctAffinity.Durant,
        44888 => InstinctAffinity.Eldritch,

        // What the four become at 250 TP (level 50, Instinctual Mastery).
        44930 => InstinctAffinity.Sunstrider,   // Brutal Rage      (Avalanche Axe), rushes 25y
        44931 => InstinctAffinity.Moonstalker,  // Hawkish Talons   (Mistral Axe), rushes 25y
        44932 => InstinctAffinity.Sunstrider,   // Risen Fall       (Spinning Axe), 25y, no rush
        44933 => InstinctAffinity.Moonstalker,  // Calamity         (Gale Axe), 10y line, no rush
        _ => InstinctAffinity.None,
    };

    #endregion

    /// <summary>Find a definition by id, or null.</summary>
    public static BstActionDef? ById(uint actionId)
    {
        foreach (var a in All)
        {
            if (a.ActionId == actionId)
                return a;
        }

        return null;
    }
}

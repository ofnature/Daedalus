using Daedalus.Models.Action;

namespace Daedalus.Data;

/// <summary>
/// Blue Mage core kit, values from the game sheets. Availability is not level-based: a spell must be
/// learned and slotted. The scheduler's dispatch gate checks slotting; modules gate on
/// <c>IsActionLearned</c>. The full spell table is <see cref="BLUSpellbook"/>.
/// </summary>
public static partial class BLUActions
{
    // Fixed; BLU GCDs do not scale with spell speed.
    private const float BluRecast = 2.5f;

    /// <summary>#1: granted at job unlock; hardcast single-target fallback.</summary>
    public static readonly ActionDefinition WaterCannon = new()
    {
        ActionId = 11385,
        Name = "Water Cannon",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 100,
        DamagePotency = 200
    };

    /// <summary>#63: main single-target filler.</summary>
    public static readonly ActionDefinition SonicBoom = new()
    {
        ActionId = 18308,
        Name = "Sonic Boom",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 210
    };

    /// <summary>#105: tank-role filler, instant melee.</summary>
    public static readonly ActionDefinition GoblinPunch = new()
    {
        ActionId = 34563,
        Name = "Goblin Punch",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = BluRecast,
        Range = 3f,
        MpCost = 200,
        DamagePotency = 220 // 400 when a tank-mimicry stance is active
    };

    /// <summary>#11: AoE filler around the caster, so count targets around the player.</summary>
    public static readonly ActionDefinition Plaincracker = new()
    {
        ActionId = 11391,
        Name = "Plaincracker",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 0f,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#9: applies Bleeding (status 1714, 30s).</summary>
    public static readonly ActionDefinition SongOfTorment = new()
    {
        ActionId = 11386,
        Name = "Song of Torment",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 50 // plus Bleeding 50p per tick
    };

    /// <summary>#90: own recast group, so IsActionReady is safe.</summary>
    public static readonly ActionDefinition TheRoseOfDestruction = new()
    {
        ActionId = 23275,
        Name = "The Rose of Destruction",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 30f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 400
    };

    /// <summary>#30: tank stance (status 1719), -40% damage dealt.</summary>
    public static readonly ActionDefinition MightyGuard = new()
    {
        ActionId = 11417,
        Name = "Mighty Guard",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 700
    };

    /// <summary>#29: about 90% reduction for 10s and locks movement (status 1722).</summary>
    public static readonly ActionDefinition Diamondback = new()
    {
        ActionId = 11424,
        Name = "Diamondback",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Shield,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 3000
    };

    /// <summary>#13: heals the party for about the caster's current HP.</summary>
    public static readonly ActionDefinition WhiteWind = new()
    {
        ActionId = 11406,
        Name = "White Wind",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 15f,
        MpCost = 1500
    };

    /// <summary>
    /// #77: copies the target's role, Tank (2124), DPS (2125) or Healer (2126). Lasts until recast,
    /// through death and zoning. The Proteus role setting decides which role to look for.
    /// </summary>
    public static readonly ActionDefinition AethericMimicry = new()
    {
        ActionId = 18322,
        Name = "Aetheric Mimicry",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 300
    };

    /// <summary>#39: +50% damage for 15s, then 15s with no actions. Not used by the rotation.</summary>
    public static readonly ActionDefinition MoonFlute = new()
    {
        ActionId = 11415,
        Name = "Moon Flute",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 500
    };

    /// <summary>#12: next offensive magic spell +50% (Boost 1716); DoTs snapshot it.</summary>
    public static readonly ActionDefinition Bristle = new()
    {
        ActionId = 11393,
        Name = "Bristle",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        MpCost = 200
    };

    /// <summary>#109: 120p per tick, 60s DoT (own status 3712), cone from the caster.</summary>
    public static readonly ActionDefinition BreathOfMagic = new()
    {
        ActionId = 34567,
        Name = "Breath of Magic",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 10f,
        MpCost = 300
    };

    /// <summary>#121: 40p DoT with no end (status 3643). Cast once per target; a recast replaces the snapshot.</summary>
    public static readonly ActionDefinition MortalFlame = new()
    {
        ActionId = 34579,
        Name = "Mortal Flame",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 500
    };

    /// <summary>#100: 8 hits of 50p. Shares its recast with Dragon Force and Angel's Snack, so gate on GetCooldownRemaining, not IsActionReady.</summary>
    public static readonly ActionDefinition MatraMagic = new()
    {
        ActionId = 23285,
        Name = "Matra Magic",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 120f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 400
    };

    /// <summary>#44: ground-placed at the target.</summary>
    public static readonly ActionDefinition FeatherRain = new()
    {
        ActionId = 11426,
        Name = "Feather Rain",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 30f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 220
    };

    /// <summary>#48: AoE around the caster.</summary>
    public static readonly ActionDefinition GlassDance = new()
    {
        ActionId = 11430,
        Name = "Glass Dance",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 90f,
        Radius = 12f,
        MpCost = 500,
        DamagePotency = 350
    };

    /// <summary>#102: line AoE from the caster.</summary>
    public static readonly ActionDefinition BothEnds = new()
    {
        ActionId = 23287,
        Name = "Both Ends",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 20f,
        MpCost = 300,
        DamagePotency = 600
    };

    /// <summary>
    /// #78: 4 charges. Each press buffs the next (Surpanakha's Fury 2130) and any other action drops
    /// the stack, so use all 4 back to back.
    /// </summary>
    public static readonly ActionDefinition Surpanakha = new()
    {
        ActionId = 18323,
        Name = "Surpanakha",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f,
        Radius = 16f,
        MpCost = 200,
        DamagePotency = 200
    };

    /// <summary>#84: a hit taken within 5s (2493) grants Touch of Frost (2494, 15s), which enables White Death.</summary>
    public static readonly ActionDefinition ColdFog = new()
    {
        ActionId = 23267,
        Name = "Cold Fog",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = 90f,
        MpCost = 300
    };

    /// <summary>#84b: Cold Fog's follow-up while Touch of Frost is up.</summary>
    public static readonly ActionDefinition WhiteDeath = new()
    {
        ActionId = 23268,
        Name = "White Death",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 400
    };

    /// <summary>#28: cone that applies Slow, Blind, Paralysis, Poison and Malodorous (1715).</summary>
    public static readonly ActionDefinition BadBreath = new()
    {
        ActionId = 11388,
        Name = "Bad Breath",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 8f,
        MpCost = 500,
        DamagePotency = 220
    };

    /// <summary>#91: permanent buff (2498), +100% damage while not in a party.</summary>
    public static readonly ActionDefinition BasicInstinct = new()
    {
        ActionId = 23276,
        Name = "Basic Instinct",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 500
    };

    /// <summary>#32: +20% evasion for 180s (1737).</summary>
    public static readonly ActionDefinition ToadOil = new()
    {
        ActionId = 11410,
        Name = "Toad Oil",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 500
    };

    /// <summary>#58: 100p heal, 500p under Mimicry: Healer.</summary>
    public static readonly ActionDefinition PomCure = new()
    {
        ActionId = 18303,
        Name = "Pom Cure",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = BluRecast,
        Range = 30f,
        MpCost = 200
    };

    /// <summary>#59: party barrier (2114), 100p or 250p under Mimicry: Healer. Does not stack with SCH or SGE shields.</summary>
    public static readonly ActionDefinition Gobskin = new()
    {
        ActionId = 18304,
        Name = "Gobskin",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Shield,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 20f,
        MpCost = 200
    };

    /// <summary>#73: AoE heal (50p, 300p under Mimicry: Healer) that removes one detrimental effect from each nearby member.</summary>
    public static readonly ActionDefinition Exuviation = new()
    {
        ActionId = 18318,
        Name = "Exuviation",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Cleanse,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 6f,
        MpCost = 200
    };

    /// <summary>#33: applies Deep Freeze (1731, 12s); the freeze before Ultravibration.</summary>
    public static readonly ActionDefinition TheRamsVoice = new()
    {
        ActionId = 11419,
        Name = "The Ram's Voice",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#92: kills frozen or petrified enemies. Recast-group GCD, so gate on GetCooldownRemaining, not IsActionReady.</summary>
    public static readonly ActionDefinition Ultravibration = new()
    {
        ActionId = 23277,
        Name = "Ultravibration",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 120f,
        Radius = 6f,
        MpCost = 500
    };

    /// <summary>
    /// #35: deals 50% of the target's current HP. Shares one immunity flag with Tail Screw, Launcher,
    /// Level 5 Death and Ultravibration.
    /// </summary>
    public static readonly ActionDefinition Missile = new()
    {
        ActionId = 11405,
        Name = "Missile",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 300
    };

    /// <summary>#8: melee execute that kills the caster and applies Brush with Death (2127, 10 min lockout).</summary>
    public static readonly ActionDefinition FinalSting = new()
    {
        ActionId = 11407,
        Name = "Final Sting",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 3f,
        DamagePotency = 2000
    };

    /// <summary>
    /// #70: 5% damage reduction on an ally, 15% when the caster has Mimicry: Tank. The coordinator
    /// casts it on the tank when BMR forecasts a tankbuster.
    /// </summary>
    public static readonly ActionDefinition Cactguard = new()
    {
        ActionId = 18315,
        Name = "Cactguard",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 200
    };

    /// <summary>#72: the BLU raise; Swiftcast works, own recast group.</summary>
    public static readonly ActionDefinition AngelWhisper = new()
    {
        ActionId = 18317,
        Name = "Angel Whisper",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Raise,
        CastTime = 10.0f,
        RecastTime = 300f,
        Range = 25f,
        MpCost = 1000
    };

    /// <summary>Coil utility spells the coordinator assigns but never casts; ids from <see cref="BLUSpellbook"/>.</summary>
    public static class UtilityIds
    {
        /// <summary>#67: T5 adds and tornado, T13 add spawns (2 carriers).</summary>
        public const uint Level5Death = 18312;
        /// <summary>#31: T9 golem drag, exactly 2 carriers.</summary>
        public const uint StickyTongue = 11412;
        /// <summary>#61: T13 Earth Shaker redirect.</summary>
        public const uint Avail = 18306;
    }

    /// <summary>Ids from the Status sheet.</summary>
    public static class StatusIds
    {
        public const uint MightyGuard = 1719;
        public const uint Diamondback = 1722;
        /// <summary>Song of Torment's DoT, shared with Nightbloom and Aetherial Spark.</summary>
        public const uint Bleeding = 1714;
        public const uint AethericMimicryTank = 2124;
        public const uint AethericMimicryDps = 2125;
        public const uint AethericMimicryHealer = 2126;

        /// <summary>Bristle: next offensive spell +50%.</summary>
        public const uint Boost = 1716;
        /// <summary>Moon Flute +50% window (15s).</summary>
        public const uint WaxingNocturne = 1718;
        /// <summary>Moon Flute lockout (15s): no actions at all.</summary>
        public const uint WaningNocturne = 1727;
        /// <summary>Ram's Voice freeze (12s, breaks on damage); Ultravibration's trigger.</summary>
        public const uint DeepFreeze = 1731;
        public const uint ToadOil = 1737;
        public const uint Gobskin = 2114;
        /// <summary>Any other action drops the stack.</summary>
        public const uint SurpanakhasFury = 2130;
        public const uint BasicInstinct = 2498;
        /// <summary>Armed window (5s): take a hit to gain Touch of Frost.</summary>
        public const uint ColdFog = 2493;
        /// <summary>Enables White Death (15s).</summary>
        public const uint TouchOfFrost = 2494;
        /// <summary>Bad Breath's damage-down debuff, the once-per-pack marker.</summary>
        public const uint Malodorous = 1715;
        /// <summary>Breath of Magic DoT (60s, own status).</summary>
        public const uint BreathOfMagic = 3712;
        /// <summary>Mortal Flame's infinite DoT; the module also keeps a per-target once-latch.</summary>
        public const uint MortalFlame = 3643;
        /// <summary>After Final Sting or Self-destruct: 10 min reuse lockout.</summary>
        public const uint BrushWithDeath = 2127;

        /// <summary>Whistle: next physical spell +80% (30s). Cannot stack with Boost.</summary>
        public const uint Harmonized = 2118;
        /// <summary>Tingle: next physical spell +100 potency per hit (15s).</summary>
        public const uint Tingling = 2492;
        /// <summary>The 4th cast converts the stacks.</summary>
        public const uint WingedReprobation = 3640;
        /// <summary>10s: Conviction Marcato hits for 440p.</summary>
        public const uint WingedRedemption = 3641;
        /// <summary>5s channel; any other action or movement ends it.</summary>
        public const uint PhantomFlurry = 2502;
        /// <summary>10s stance; any action or movement ends it.</summary>
        public const uint ChelonianGate = 2496;
        /// <summary>Chelonian Gate absorbed 30% max HP; Divine Cataract is castable.</summary>
        public const uint AuspiciousTrance = 2497;
        public const uint DragonForce = 2500;
        /// <summary>Devour's +20% max HP (Cactguard is 2119).</summary>
        public const uint DevourHpBoost = 2120;
        public const uint OffGuard = 1717;
        public const uint PeculiarLight = 1721;
        /// <summary>The Blue Mage Ice Spikes row (198 / 1307 / 2528 are other sources).</summary>
        public const uint IceSpikes = 1720;
        public const uint VeilOfTheWhorl = 1724;
        public const uint Schiltron = 3631;
    }
}

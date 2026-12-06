using Daedalus.Models.Action;

namespace Daedalus.Data;

/// <summary>
/// The rest of the Blue Mage spellbook that Proteus casts (spellbook wave, 2026-12-06). Every id,
/// cast time, recast, range, radius and MP cost below was read from the installed client's Action
/// sheet (game 2026.11.25, patch 7.58 hotfix 1) and generated, not typed. Self-anchored spells carry
/// no Range (nothing to range-gate at dispatch) and their effect radius in Radius.
/// </summary>
public static partial class BLUActions
{
    /// <summary>#124 — instant 120s oGCD, 800p self-anchored 10y AoE. Shares its recast with Apokalypsis.</summary>
    public static readonly ActionDefinition BeingMortal = new()
    {
        ActionId = 34582,
        Name = "Being Mortal",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 120f,
        Radius = 10f,
        MpCost = 300,
        DamagePotency = 800
    };

    /// <summary>#122 — instant 120s oGCD, 500p self-anchored 10y water AoE (1,000p in rain).</summary>
    public static readonly ActionDefinition SeaShanty = new()
    {
        ActionId = 34580,
        Name = "Sea Shanty",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 120f,
        Radius = 10f,
        MpCost = 300,
        DamagePotency = 500
    };

    /// <summary>#47 — instant 60s oGCD, 400p on the target + 3y splash. Shares its recast with Mountain Buster.</summary>
    public static readonly ActionDefinition ShockStrike = new()
    {
        ActionId = 11429,
        Name = "Shock Strike",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 60f,
        Range = 25f,
        Radius = 3f,
        MpCost = 400,
        DamagePotency = 400
    };

    /// <summary>#46 — instant 60s oGCD, 400p PHYSICAL 6y self-anchored cone. Shares its recast with Shock Strike.</summary>
    public static readonly ActionDefinition MountainBuster = new()
    {
        ActionId = 11428,
        Name = "Mountain Buster",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 60f,
        Radius = 6f,
        MpCost = 400,
        DamagePotency = 400
    };

    /// <summary>#80 — instant 60s oGCD, 300p PHYSICAL jump onto the target (6y splash). Shares its recast with Quasar.</summary>
    public static readonly ActionDefinition JKick = new()
    {
        ActionId = 18325,
        Name = "J Kick",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 60f,
        Range = 25f,
        Radius = 6f,
        MpCost = 300,
        DamagePotency = 300
    };

    /// <summary>#79 — instant 60s oGCD, 300p self-anchored 15y AoE. Shares its recast with J Kick.</summary>
    public static readonly ActionDefinition Quasar = new()
    {
        ActionId = 18324,
        Name = "Quasar",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 60f,
        Radius = 15f,
        MpCost = 300,
        DamagePotency = 300
    };

    /// <summary>#104 — instant 120s oGCD, 400p self-anchored 10y AoE + 75p/60s bleed (shared status 1714). Shares its recast with Both Ends.</summary>
    public static readonly ActionDefinition Nightbloom = new()
    {
        ActionId = 23290,
        Name = "Nightbloom",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0.0f,
        RecastTime = 120f,
        Radius = 10f,
        MpCost = 300,
        DamagePotency = 400
    };

    /// <summary>#45 — instant 30s oGCD, 300p GROUND-PLACED 5y fire AoE. Shares its recast with Feather Rain.</summary>
    public static readonly ActionDefinition Eruption = new()
    {
        ActionId = 11427,
        Name = "Eruption",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 30f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 300
    };

    /// <summary>#49 — instant 90s oGCD self buff (1724, 30s): 50p counter on every hit taken. Shares its recast with Glass Dance.</summary>
    public static readonly ActionDefinition VeilOfTheWhorl = new()
    {
        ActionId = 11431,
        Name = "Veil of the Whorl",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0.0f,
        RecastTime = 90f,
        MpCost = 500,
        DamagePotency = 50
    };

    /// <summary>#103 — instant 120s oGCD: 5s CHANNEL (status 2502), 200p/tick PHYSICAL 8y cone. Any other action or movement ends it.</summary>
    public static readonly ActionDefinition PhantomFlurry = new()
    {
        ActionId = 23288,
        Name = "Phantom Flurry",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = 120f,
        Radius = 8f,
        MpCost = 300,
        DamagePotency = 200
    };

    /// <summary>#103b — the second press while the channel (2502) is up: 600p PHYSICAL 16y cone, ends the channel.</summary>
    public static readonly ActionDefinition PhantomFlurryFinisher = new()
    {
        ActionId = 23289,
        Name = "Phantom Flurry",
        MinLevel = 1,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = BluRecast,
        Radius = 16f,
        DamagePotency = 600
    };

    /// <summary>#64 — 1.0s self buff (Harmonized 2118, 30s): next PHYSICAL spell +80%. Cannot stack with Boost.</summary>
    public static readonly ActionDefinition Whistle = new()
    {
        ActionId = 18309,
        Name = "Whistle",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        MpCost = 200
    };

    /// <summary>#82 — 2.0s 100p lightning AoE + Tingling (2492, 15s): next PHYSICAL spell +100 potency per hit.</summary>
    public static readonly ActionDefinition Tingle = new()
    {
        ActionId = 23265,
        Name = "Tingle",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 100
    };

    /// <summary>#81 — 2.0s cast, 90s recast, 3y MELEE, 3×150p PHYSICAL. The Whistle + Tingle consumer.</summary>
    public static readonly ActionDefinition TripleTrident = new()
    {
        ActionId = 23264,
        Name = "Triple Trident",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 90f,
        Range = 3f,
        MpCost = 300,
        DamagePotency = 450
    };

    /// <summary>#118 — 1.0s 300p PHYSICAL line. Each cast adds a stack (3640) and RESETS its 90s recast; the 4th (400p) does not, and turns the stacks into Winged Redemption (3641, 10s).</summary>
    public static readonly ActionDefinition WingedReprobation = new()
    {
        ActionId = 34576,
        Name = "Winged Reprobation",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.0f,
        RecastTime = 90f,
        Range = 25f,
        Radius = 25f,
        MpCost = 200,
        DamagePotency = 300
    };

    /// <summary>#116 — 2.0s 220p line; 440p under Winged Redemption (3641).</summary>
    public static readonly ActionDefinition ConvictionMarcato = new()
    {
        ActionId = 34574,
        Name = "Conviction Marcato",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 25f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#20 — 1.0s cast, 60s recast: target takes +5% damage for 15s (1717). Shares its recast with Peculiar Light.</summary>
    public static readonly ActionDefinition OffGuard = new()
    {
        ActionId = 11411,
        Name = "Off-guard",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Debuff,
        CastTime = 1.0f,
        RecastTime = 60f,
        Range = 25f,
        MpCost = 100
    };

    /// <summary>#43 — 1.0s cast, 60s recast: enemies within 6y take +5% MAGIC damage for 15s (1721). Shares its recast with Off-guard.</summary>
    public static readonly ActionDefinition PeculiarLight = new()
    {
        ActionId = 11421,
        Name = "Peculiar Light",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Debuff,
        CastTime = 1.0f,
        RecastTime = 60f,
        Radius = 6f,
        MpCost = 500
    };

    /// <summary>#60 — 1.0s cast, 90s recast: 250p 8y splash + restores 10% max MP. Shares its recast with Candy Cane.</summary>
    public static readonly ActionDefinition MagicHammer = new()
    {
        ActionId = 18305,
        Name = "Magic Hammer",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 1.0f,
        RecastTime = 90f,
        Range = 25f,
        Radius = 8f,
        MpCost = 400,
        DamagePotency = 250
    };

    /// <summary>#120 — 1.0s cast, 90s recast: 250p 5y splash + restores 10% max MP. Shares its recast with Magic Hammer.</summary>
    public static readonly ActionDefinition CandyCane = new()
    {
        ActionId = 34578,
        Name = "Candy Cane",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 1.0f,
        RecastTime = 90f,
        Range = 25f,
        Radius = 5f,
        MpCost = 400,
        DamagePotency = 250
    };

    /// <summary>#17 — 2.0s 50p + restores MP. The no-cooldown MP button.</summary>
    public static readonly ActionDefinition BloodDrain = new()
    {
        ActionId = 11395,
        Name = "Blood Drain",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 100,
        DamagePotency = 50
    };

    /// <summary>#114 — 2.0s 100p 15y self-anchored cone + restores MP.</summary>
    public static readonly ActionDefinition DivinationRune = new()
    {
        ActionId = 34572,
        Name = "Divination Rune",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 15f,
        MpCost = 200,
        DamagePotency = 100
    };

    /// <summary>#75 — 1.0s cast, 60s recast, 3y MELEE: 250p, heals for the damage dealt, +20% max HP (2120) for 15s — 70s under Mimicry: Tank.</summary>
    public static readonly ActionDefinition Devour = new()
    {
        ActionId = 18320,
        Name = "Devour",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Heal,
        CastTime = 1.0f,
        RecastTime = 60f,
        Range = 3f,
        MpCost = 300,
        DamagePotency = 250
    };

    /// <summary>#95 — 2.0s cast, 120s recast: 20% damage reduction for 15s (2500), 40% under Mimicry: Tank. Shares its recast with Matra Magic and Angel's Snack.</summary>
    public static readonly ActionDefinition DragonForce = new()
    {
        ActionId = 23280,
        Name = "Dragon Force",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = 120f,
        MpCost = 300
    };

    /// <summary>#89 — 2.0s cast, 30s recast: 20% damage reduction for 10s (2496); ends on ANY action or movement. Taking 30% max HP grants Auspicious Trance (2497) → Divine Cataract. Shares its recast with The Rose of Destruction.</summary>
    public static readonly ActionDefinition ChelonianGate = new()
    {
        ActionId = 23273,
        Name = "Chelonian Gate",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = 30f,
        MpCost = 300
    };

    /// <summary>#89b — Chelonian Gate's payoff while Auspicious Trance (2497) is up: instant 500p 10y self AoE, 1,000p under Mimicry: Tank.</summary>
    public static readonly ActionDefinition DivineCataract = new()
    {
        ActionId = 23274,
        Name = "Divine Cataract",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = BluRecast,
        Radius = 10f,
        DamagePotency = 500
    };

    /// <summary>#117 — 2.0s cast, 120s recast: 50% physical OR magic damage reduction (random; 3638/3639) for 10s.</summary>
    public static readonly ActionDefinition ForceField = new()
    {
        ActionId = 34575,
        Name = "Force Field",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = 120f,
        MpCost = 300
    };

    /// <summary>#16 — 2.0s self buff (1720, 15s): 40p counter on physical hits taken. Does not stack with Schiltron / Veil of the Whorl.</summary>
    public static readonly ActionDefinition IceSpikes = new()
    {
        ActionId = 11418,
        Name = "Ice Spikes",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 500,
        DamagePotency = 40
    };

    /// <summary>#107 — 2.0s self buff (3631, 15s): 50p counter on physical hits taken, 100p under Mimicry: Tank.</summary>
    public static readonly ActionDefinition Schiltron = new()
    {
        ActionId = 34565,
        Name = "Schiltron",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        MpCost = 200,
        DamagePotency = 50
    };

    /// <summary>#85 — 2.0s 15y self AoE: 140p damage, or a 300-potency party heal under Mimicry: Healer.</summary>
    public static readonly ActionDefinition Stotram = new()
    {
        ActionId = 23269,
        Name = "Stotram",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Heal,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 15f,
        MpCost = 300,
        DamagePotency = 140
    };

    /// <summary>#88 — 2.0s cast, 120s recast: 400-potency 20y party heal (+200p/15s regen 2495 under Mimicry: Healer). Shares its recast with Matra Magic and Dragon Force.</summary>
    public static readonly ActionDefinition AngelsSnack = new()
    {
        ActionId = 23272,
        Name = "Angel's Snack",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.HoT,
        CastTime = 2.0f,
        RecastTime = 120f,
        Radius = 20f,
        MpCost = 400
    };

    /// <summary>#108 — 5.0s cast: 600-potency self heal.</summary>
    public static readonly ActionDefinition Rehydration = new()
    {
        ActionId = 34566,
        Name = "Rehydration",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 5.0f,
        RecastTime = BluRecast,
        MpCost = 200
    };

    /// <summary>#36 — 6.0s cast: a FIXED 1,000 damage split between every enemy within 4y of the caster.</summary>
    public static readonly ActionDefinition ThousandNeedles = new()
    {
        ActionId = 11397,
        Name = "1000 Needles",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 6.0f,
        RecastTime = BluRecast,
        Radius = 4f,
        MpCost = 300
    };

    /// <summary>#71 — 2.0s 3y MELEE PHYSICAL: 50p, 500p while own HP is below 20%.</summary>
    public static readonly ActionDefinition RevengeBlast = new()
    {
        ActionId = 18316,
        Name = "Revenge Blast",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 3f,
        MpCost = 200,
        DamagePotency = 50
    };

    /// <summary>#110 — 5.0s cast, 500p PHYSICAL 10y self AoE; costs 50% of max HP.</summary>
    public static readonly ActionDefinition WildRage = new()
    {
        ActionId = 34568,
        Name = "Wild Rage",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 5.0f,
        RecastTime = BluRecast,
        Radius = 10f,
        DamagePotency = 500
    };

    /// <summary>#97 — 2.0s 220p 15y self AoE + DRAW-IN: the gather before a freeze.</summary>
    public static readonly ActionDefinition HydroPull = new()
    {
        ActionId = 23282,
        Name = "Hydro Pull",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 15f,
        MpCost = 300,
        DamagePotency = 220
    };

    /// <summary>#24 — INSTANT 10p, 25y: interrupts the target.</summary>
    public static readonly ActionDefinition FlyingSardine = new()
    {
        ActionId = 11423,
        Name = "Flying Sardine",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 10
    };

    /// <summary>#96 — 2.0s 50p line + 50p/15s bleed (shared status 1714). Bleed upkeep when Song of Torment is not slotted.</summary>
    public static readonly ActionDefinition AetherialSpark = new()
    {
        ActionId = 23281,
        Name = "Aetherial Spark",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 400,
        DamagePotency = 50
    };

    /// <summary>#2 — 2.0s 220p 8y self-anchored cone.</summary>
    public static readonly ActionDefinition FlameThrower = new()
    {
        ActionId = 11402,
        Name = "Flame Thrower",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 8f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#3 — 2.0s 140p 8y self-anchored cone + Dropsy (20p/12s).</summary>
    public static readonly ActionDefinition AquaBreath = new()
    {
        ActionId = 11390,
        Name = "Aqua Breath",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 8f,
        MpCost = 200,
        DamagePotency = 140
    };

    /// <summary>#4 — 1.0s 150p PHYSICAL jump onto the target (6y splash).</summary>
    public static readonly ActionDefinition FlyingFrenzy = new()
    {
        ActionId = 11389,
        Name = "Flying Frenzy",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 150
    };

    /// <summary>#5 — 2.0s 200p PHYSICAL 20y line (600p on a petrified target).</summary>
    public static readonly ActionDefinition DrillCannons = new()
    {
        ActionId = 11398,
        Name = "Drill Cannons",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 200,
        DamagePotency = 200
    };

    /// <summary>#6 — 2.0s 180p 12y self AoE + Paralysis.</summary>
    public static readonly ActionDefinition HighVoltage = new()
    {
        ActionId = 11387,
        Name = "High Voltage",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 12f,
        MpCost = 200,
        DamagePotency = 180
    };

    /// <summary>#10 — 2.0s 220p 15y line + Paralysis.</summary>
    public static readonly ActionDefinition Glower = new()
    {
        ActionId = 11404,
        Name = "Glower",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 15f,
        Radius = 15f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#15 — 1.0s 220p 3y MELEE PHYSICAL (450p on a stunned target).</summary>
    public static readonly ActionDefinition SharpenedKnife = new()
    {
        ActionId = 11400,
        Name = "Sharpened Knife",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Range = 3f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#27 — 2.0s 220p 6y self-anchored cone + enmity.</summary>
    public static readonly ActionDefinition TheLook = new()
    {
        ActionId = 11399,
        Name = "the Look",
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

    /// <summary>#37 — 2.0s 200p 6y self-anchored cone + Blind.</summary>
    public static readonly ActionDefinition InkJet = new()
    {
        ActionId = 11422,
        Name = "Ink Jet",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Radius = 6f,
        MpCost = 400,
        DamagePotency = 200
    };

    /// <summary>#38 — 1.0s 200p PHYSICAL fire, 4y splash on the target.</summary>
    public static readonly ActionDefinition FireAngon = new()
    {
        ActionId = 11425,
        Name = "Fire Angon",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 4f,
        MpCost = 200,
        DamagePotency = 200
    };

    /// <summary>#41 — 1.0s 200p 6y self AoE + Paralysis.</summary>
    public static readonly ActionDefinition MindBlast = new()
    {
        ActionId = 11394,
        Name = "Mind Blast",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.0f,
        RecastTime = BluRecast,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 200
    };

    /// <summary>#50 — 2.0s 220p 20y wind line.</summary>
    public static readonly ActionDefinition AlpineDraft = new()
    {
        ActionId = 18295,
        Name = "Alpine Draft",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#52 — 2.0s 220p 6y self-anchored ice cone.</summary>
    public static readonly ActionDefinition Northerlies = new()
    {
        ActionId = 18297,
        Name = "Northerlies",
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

    /// <summary>#53 — 2.0s 220p lightning, 6y splash on the target.</summary>
    public static readonly ActionDefinition Electrogenesis = new()
    {
        ActionId = 18298,
        Name = "Electrogenesis",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#54 — 2.0s 220p PHYSICAL 6y self-anchored cone.</summary>
    public static readonly ActionDefinition Kaltstrahl = new()
    {
        ActionId = 18299,
        Name = "Kaltstrahl",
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

    /// <summary>#55 — 2.0s 220p PHYSICAL single target + Paralysis.</summary>
    public static readonly ActionDefinition AbyssalTransfixion = new()
    {
        ActionId = 18300,
        Name = "Abyssal Transfixion",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#65 — 2.0s 200p 20y line + Slow (400p on bound targets).</summary>
    public static readonly ActionDefinition WhiteKnightsTour = new()
    {
        ActionId = 18310,
        Name = "White Knight's Tour",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 300,
        DamagePotency = 200
    };

    /// <summary>#66 — 2.0s 200p 20y line + Bind (400p on slowed targets).</summary>
    public static readonly ActionDefinition BlackKnightsTour = new()
    {
        ActionId = 18311,
        Name = "Black Knight's Tour",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 300,
        DamagePotency = 200
    };

    /// <summary>#69 — 3.0s 220p single target + 1s Stun.</summary>
    public static readonly ActionDefinition PerpetualRay = new()
    {
        ActionId = 18314,
        Name = "Perpetual Ray",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 220
    };

    /// <summary>#74 — 2.0s 220p lightning single target + Heavy.</summary>
    public static readonly ActionDefinition Reflux = new()
    {
        ActionId = 18319,
        Name = "Reflux",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#83 — 2.0s 220p 20y line + 3s Stun.</summary>
    public static readonly ActionDefinition TatamiGaeshi = new()
    {
        ActionId = 23266,
        Name = "Tatami-gaeshi",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#87 — 2.0s 220p 20y earth line.</summary>
    public static readonly ActionDefinition FeculentFlood = new()
    {
        ActionId = 23271,
        Name = "Feculent Flood",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#93 — 2.0s 220p ice, 6y splash on the target.</summary>
    public static readonly ActionDefinition Blaze = new()
    {
        ActionId = 23278,
        Name = "Blaze",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#94 — 2.0s 220p fire, 6y splash on the target.</summary>
    public static readonly ActionDefinition MustardBomb = new()
    {
        ActionId = 23279,
        Name = "Mustard Bomb",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 6f,
        MpCost = 300,
        DamagePotency = 220
    };

    /// <summary>#99 — 2.0s 200p, 8y splash on the target (300p with your chocobo out).</summary>
    public static readonly ActionDefinition ChocoMeteor = new()
    {
        ActionId = 23284,
        Name = "Choco Meteor",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 8f,
        MpCost = 200,
        DamagePotency = 200
    };

    /// <summary>#101 — 2.0s 220p PHYSICAL 20y line + Lightheaded.</summary>
    public static readonly ActionDefinition PeripheralSynthesis = new()
    {
        ActionId = 23286,
        Name = "Peripheral Synthesis",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 20f,
        Radius = 20f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#112 — 2.0s 220p PHYSICAL, 6y splash on the target.</summary>
    public static readonly ActionDefinition DeepClean = new()
    {
        ActionId = 34570,
        Name = "Deep Clean",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = BluRecast,
        Range = 25f,
        Radius = 6f,
        MpCost = 200,
        DamagePotency = 220
    };

    /// <summary>#113 — 2.0s cast, 30s recast: 220p PHYSICAL 12y self-anchored cone. Shares its recast with The Rose of Destruction.</summary>
    public static readonly ActionDefinition RubyDynamics = new()
    {
        ActionId = 34571,
        Name = "Ruby Dynamics",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 30f,
        Radius = 12f,
        MpCost = 300,
        DamagePotency = 220
    };
}

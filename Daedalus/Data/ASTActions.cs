using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class ASTActions
{
    #region GCD Heals

    public static readonly ActionDefinition Benefic = new()
    {
        ActionId = 3594,
        Name = "Benefic",
        MinLevel = 2,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 400,
        HealPotency = 500
    };

    public static readonly ActionDefinition BeneficII = new()
    {
        ActionId = 3610,
        Name = "Benefic II",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 700,
        HealPotency = 800
    };

    public static readonly ActionDefinition AspectedBenefic = new()
    {
        ActionId = 3595,
        Name = "Aspected Benefic",
        MinLevel = 34,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 400,
        HealPotency = 250,
        AppliedStatusId = 835,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Helios = new()
    {
        ActionId = 3600,
        Name = "Helios",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 20f,
        MpCost = 700,
        HealPotency = 400
    };

    public static readonly ActionDefinition AspectedHelios = new()
    {
        ActionId = 3601,
        Name = "Aspected Helios",
        MinLevel = 40,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.HoT,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 20f,
        MpCost = 800,
        HealPotency = 250,
        AppliedStatusId = 836,
        AppliedStatusDuration = 15f
    };

    /// <summary>Replaces Aspected Helios at level 96.</summary>
    public static readonly ActionDefinition HeliosConjunction = new()
    {
        ActionId = 37030,
        Name = "Helios Conjunction",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.HoT,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 20f,
        MpCost = 800,
        HealPotency = 250,
        AppliedStatusId = 3894, // 3988 is the Neutral Sect variant
        AppliedStatusDuration = 15f
    };

    #endregion

    #region GCD Damage

    public static readonly ActionDefinition Malefic = new()
    {
        ActionId = 3596,
        Name = "Malefic",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 150
    };

    public static readonly ActionDefinition MaleficII = new()
    {
        ActionId = 3598,
        Name = "Malefic II",
        MinLevel = 54,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 170
    };

    public static readonly ActionDefinition MaleficIII = new()
    {
        ActionId = 7442,
        Name = "Malefic III",
        MinLevel = 64,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 220
    };

    public static readonly ActionDefinition MaleficIV = new()
    {
        ActionId = 16555,
        Name = "Malefic IV",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 270
    };

    public static readonly ActionDefinition FallMalefic = new()
    {
        ActionId = 25871,
        Name = "Fall Malefic",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 310
    };

    public static readonly ActionDefinition Gravity = new()
    {
        ActionId = 3615,
        Name = "Gravity",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy, // Target-centered AoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 8f,
        MpCost = 400,
        DamagePotency = 120
    };

    public static readonly ActionDefinition GravityII = new()
    {
        ActionId = 25872,
        Name = "Gravity II",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy, // Target-centered AoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 8f,
        MpCost = 400,
        DamagePotency = 130
    };

    #endregion

    #region GCD DoTs

    public static readonly ActionDefinition Combust = new()
    {
        ActionId = 3599,
        Name = "Combust",
        MinLevel = 4,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 0,
        AppliedStatusId = 838,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition CombustII = new()
    {
        ActionId = 3608,
        Name = "Combust II",
        MinLevel = 46,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 0,
        AppliedStatusId = 843,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition CombustIII = new()
    {
        ActionId = 16554,
        Name = "Combust III",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 0,
        AppliedStatusId = 1881,
        AppliedStatusDuration = 30f
    };

    #endregion

    #region oGCD Heals

    public static readonly ActionDefinition EssentialDignity = new()
    {
        ActionId = 3614,
        Name = "Essential Dignity",
        MinLevel = 15,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 40f, // 2 charges from level 78
        Range = 30f,
        MpCost = 0,
        HealPotency = 400 // up to 1100 at low target HP
    };

    public static readonly ActionDefinition CelestialIntersection = new()
    {
        ActionId = 16556,
        Name = "Celestial Intersection",
        MinLevel = 74,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Shield,
        CastTime = 0f,
        RecastTime = 30f, // 2 charges
        Range = 30f,
        MpCost = 0,
        HealPotency = 200,
        ShieldPotency = 200
    };

    public static readonly ActionDefinition CelestialOpposition = new()
    {
        ActionId = 16553,
        Name = "Celestial Opposition",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        HealPotency = 200,
        AppliedStatusId = 1879,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Exaltation = new()
    {
        ActionId = 25873,
        Name = "Exaltation",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 30f,
        MpCost = 0,
        HealPotency = 500, // heals when the buff ends after 8 s
        AppliedStatusId = 2717, // 10% damage reduction
        AppliedStatusDuration = 8f
    };

    public static readonly ActionDefinition Horoscope = new()
    {
        ActionId = 16557,
        Name = "Horoscope",
        MinLevel = 76,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        AppliedStatusId = 1890,
        AppliedStatusDuration = 10f
    };

    /// <summary>Detonates Horoscope.</summary>
    public static readonly ActionDefinition HoroscopeEnd = new()
    {
        ActionId = 16558,
        Name = "Horoscope",
        MinLevel = 76,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        HealPotency = 400 // 200, or 400 after Helios upgraded Horoscope
    };

    public static readonly ActionDefinition Macrocosmos = new()
    {
        ActionId = 25874,
        Name = "Macrocosmos",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy, // Target-centered AoE
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 180f,
        Range = 25f,
        Radius = 20f,
        MpCost = 0,
        DamagePotency = 250,
        AppliedStatusId = 2718, // on the party
        AppliedStatusDuration = 15f
    };

    /// <summary>Detonates Macrocosmos.</summary>
    public static readonly ActionDefinition Microcosmos = new()
    {
        ActionId = 25875,
        Name = "Microcosmos",
        MinLevel = 90,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        HealPotency = 200 // plus 50% of the damage taken under Macrocosmos
    };

    #endregion

    #region Earthly Star

    public static readonly ActionDefinition EarthlyStar = new()
    {
        ActionId = 7439,
        Name = "Earthly Star",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 30f,
        Radius = 20f,
        MpCost = 0,
        AppliedStatusDuration = 20f // detonates by itself after 20 s
    };

    /// <summary>Potencies are for Giant Dominance (mature after 10 s); Earthly Dominance heals 540.</summary>
    public static readonly ActionDefinition StellarDetonation = new()
    {
        ActionId = 8324,
        Name = "Stellar Detonation",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 8f,
        MpCost = 0,
        HealPotency = 720,
        DamagePotency = 310
    };

    #endregion

    #region Card Actions

    /// <summary>Alternates with Umbral Draw.</summary>
    public static readonly ActionDefinition AstralDraw = new()
    {
        ActionId = 37017,
        Name = "Astral Draw",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 55f,
        MpCost = 0
    };

    public static readonly ActionDefinition UmbralDraw = new()
    {
        ActionId = 37018,
        Name = "Umbral Draw",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 55f,
        MpCost = 0
    };

    /// <summary>Base slot that becomes The Balance or The Spear; use those definitions instead.</summary>
    public static readonly ActionDefinition PlayI = new()
    {
        ActionId = 37019,
        Name = "Play I",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3887,
        AppliedStatusDuration = 15f
    };

    /// <summary>Base slot that becomes The Arrow or The Bole.</summary>
    public static readonly ActionDefinition PlayII = new()
    {
        ActionId = 37020,
        Name = "Play II",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3888,
        AppliedStatusDuration = 15f
    };

    /// <summary>6% damage for melee and tanks, 3% for others.</summary>
    public static readonly ActionDefinition TheBalance = new()
    {
        ActionId = 37023,
        Name = "The Balance",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3887,
        AppliedStatusDuration = 15f
    };

    /// <summary>6% damage for ranged and healers, 3% for others.</summary>
    public static readonly ActionDefinition TheSpear = new()
    {
        ActionId = 37026,
        Name = "The Spear",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3889,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition TheBole = new()
    {
        ActionId = 37027,
        Name = "The Bole",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3890,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition TheArrow = new()
    {
        ActionId = 37024,
        Name = "The Arrow",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3888,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition TheEwer = new()
    {
        ActionId = 37028,
        Name = "The Ewer",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3891,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition TheSpire = new()
    {
        ActionId = 37025,
        Name = "The Spire",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 3892,
        AppliedStatusDuration = 15f
    };

    /// <summary>Plays Lord of Crowns.</summary>
    public static readonly ActionDefinition PlayIII = new()
    {
        ActionId = 37021,
        Name = "Play III",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 30f,
        MpCost = 0,
        // Lord of Crowns deals damage and applies no status.
        AppliedStatusDuration = 0f
    };

    public static readonly ActionDefinition MinorArcana = new()
    {
        ActionId = 37022,
        Name = "Minor Arcana",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        MpCost = 0
    };

    public static readonly ActionDefinition LadyOfCrowns = new()
    {
        ActionId = 7445,
        Name = "Lady of Crowns",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.PartyAoE,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        HealPotency = 400
    };

    public static readonly ActionDefinition LordOfCrowns = new()
    {
        ActionId = 7444,
        Name = "Lord of Crowns",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        DamagePotency = 400
    };

    /// <summary>Consumes 3 seals; the effect depends on how many seal types differ.</summary>
    public static readonly ActionDefinition Astrodyne = new()
    {
        ActionId = 25870,
        Name = "Astrodyne",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 0f,
        Radius = 20f,
        MpCost = 0,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Divination = new()
    {
        ActionId = 16552,
        Name = "Divination",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 0f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = 1878,
        AppliedStatusDuration = 20f
    };

    /// <summary>Needs the Divining status granted by Divination.</summary>
    public static readonly ActionDefinition Oracle = new()
    {
        ActionId = 37029,
        Name = "Oracle",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy, // Target-centered AoE
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 25f,
        MpCost = 0,
        DamagePotency = 860
    };

    #endregion

    #region Buffs

    public static readonly ActionDefinition Lightspeed = new()
    {
        ActionId = 3606,
        Name = "Lightspeed",
        MinLevel = 6,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 90f, // 2 charges
        MpCost = 0,
        AppliedStatusId = 841,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Synastry = new()
    {
        ActionId = 3612,
        Name = "Synastry",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 30f,
        MpCost = 0,
        AppliedStatusId = 845,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition NeutralSect = new()
    {
        ActionId = 16559,
        Name = "Neutral Sect",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = 1892,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition CollectiveUnconscious = new()
    {
        ActionId = 3613,
        Name = "Collective Unconscious",
        MinLevel = 58,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff | ActionEffectType.HoT,
        CastTime = 0f, // channeled
        RecastTime = 60f,
        Range = 0f,
        Radius = 30f,
        MpCost = 0,
        HealPotency = 100, // per tick
        AppliedStatusId = 956, // Wheel of Fortune, the regen after the channel
        AppliedStatusDuration = 15f
    };

    /// <summary>Follow-up to Neutral Sect.</summary>
    public static readonly ActionDefinition SunSign = new()
    {
        ActionId = 37031,
        Name = "Sun Sign",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Heal | ActionEffectType.Shield,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 30f,
        MpCost = 0,
        HealPotency = 500,
        ShieldPotency = 500
    };

    #endregion

    #region Lookup Helpers

    /// <summary>Highest level first, as are the other arrays here.</summary>
    public static readonly ActionDefinition[] DamageGcds =
    {
        FallMalefic, MaleficIV, MaleficIII, MaleficII, Malefic
    };

    public static readonly ActionDefinition[] DotGcds =
    {
        CombustIII, CombustII, Combust
    };

    public static readonly ActionDefinition[] SingleHealGcds =
    {
        BeneficII, Benefic
    };

    public static readonly ActionDefinition[] AoEHealGcds =
    {
        HeliosConjunction, AspectedHelios, Helios
    };

    public static readonly ActionDefinition[] AoEDamageGcds =
    {
        GravityII, Gravity
    };

    public static ActionDefinition GetDamageGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, DamageGcds, Malefic);

    public static ActionDefinition GetDotForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, DotGcds, Combust);

    public static ActionDefinition GetSingleHealGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, SingleHealGcds, Benefic);

    public static ActionDefinition GetAoEHealGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, AoEHealGcds, Helios);

    /// <summary>Null below Gravity (level 45).</summary>
    public static ActionDefinition? GetAoEDamageGcdForLevel(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailableOrNull(level, actionService, AoEDamageGcds);

    public static ActionDefinition? GetAoEDamageForLevel(byte level, IActionService? actionService = null)
        => GetAoEDamageGcdForLevel(level, actionService);

    public static uint GetDotStatusId(byte level)
    {
        if (level >= CombustIII.MinLevel)
            return CombustIII.AppliedStatusId ?? 1881;
        if (level >= CombustII.MinLevel)
            return CombustII.AppliedStatusId ?? 843;
        return Combust.AppliedStatusId ?? 838;
    }

    #endregion

    #region Status IDs

    public const ushort AspectedBeneficStatusId = 835;

    public const ushort AspectedHeliosStatusId = 836;

    public const ushort HeliosConjunctionStatusId = 3894;

    public const ushort CombustStatusId = 838;

    public const ushort CombustIIStatusId = 843;

    public const ushort CombustIIIStatusId = 1881;

    public const ushort LightspeedStatusId = 841;

    public const ushort SynastryStatusId = 845;

    public const ushort DivinationStatusId = 1878;

    /// <summary>Granted by Divination; enables Oracle.</summary>
    public const ushort DiviningStatusId = 3893;

    public const ushort NeutralSectStatusId = 1892;

    public const ushort HoroscopeStatusId = 1890;

    /// <summary>Horoscope upgraded by a Helios cast.</summary>
    public const ushort HoroscopeHeliosStatusId = 1891;

    public const ushort MacrocosmosStatusId = 2718;

    public const ushort CelestialOppositionStatusId = 1879;

    public const ushort ExaltationStatusId = 2717;

    /// <summary>Mitigation while channeling.</summary>
    public const ushort CollectiveUnconsciousStatusId = 849;

    /// <summary>Regen after the Collective Unconscious channel.</summary>
    public const ushort WheelOfFortuneStatusId = 956;

    /// <summary>Immature star.</summary>
    public const ushort EarthlyDominanceStatusId = 1224;

    /// <summary>Mature star.</summary>
    public const ushort GiantDominanceStatusId = 1248;

    public const ushort TheBalanceStatusId = 3887;

    public const ushort TheSpearStatusId = 3889;

    /// <summary>Lord of Crowns applies no status; do not detect it by status.</summary>
    public const ushort LordOfCrownsStatusId = 0;

    /// <summary>Lady of Crowns applies no status.</summary>
    public const ushort LadyOfCrownsStatusId = 0;

    public const ushort TheBoleStatusId = 3890;
    public const ushort TheArrowStatusId = 3888;
    public const ushort TheEwerStatusId = 3891;
    public const ushort TheSpireStatusId = 3892;

    public const ushort SunSignStatusId = 3896;

    /// <summary>Neutral Sect follow-up proc required for Sun Sign.</summary>
    public const ushort SuntouchedStatusId = 3895;

    #endregion

    #region Card Types

    public enum CardType : byte
    {
        None = 0,
        TheBalance = 1,
        TheSpear = 2,
        Lord = 3,
        Lady = 4
    }

    public enum SealType : byte
    {
        None = 0,
        Lunar = 1,
        Solar = 2,
        Celestial = 3
    }

    #endregion
}

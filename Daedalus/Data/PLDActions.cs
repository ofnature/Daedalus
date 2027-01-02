using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class PLDActions
{
    #region Combo Actions (GCD)

    public static readonly ActionDefinition FastBlade = new()
    {
        ActionId = 9,
        Name = "Fast Blade",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 200
    };

    public static readonly ActionDefinition RiotBlade = new()
    {
        ActionId = 15,
        Name = "Riot Blade",
        MinLevel = 4,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 140, // 300 when combo
    };

    public static readonly ActionDefinition RoyalAuthority = new()
    {
        ActionId = 3539,
        Name = "Royal Authority",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 140, // 440 when combo
        AppliedStatusId = 1902, // Sword Oath (3 stacks)
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition RageOfHalone = new()
    {
        ActionId = 21,
        Name = "Rage of Halone",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 100, // 330 when combo
    };

    #endregion

    #region DoT Actions (GCD)

    public static readonly ActionDefinition GoringBlade = new()
    {
        ActionId = 3538,
        Name = "Goring Blade",
        MinLevel = 54,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 700,
        AppliedStatusId = 725, // Goring Blade DoT
        AppliedStatusDuration = 21f
    };

    /// <summary>
    /// Replaces the Imperator slot when ready and has no reliable status id: detect it with
    /// GetAdjustedActionId(Imperator) == BladeOfHonor.
    /// </summary>
    public static readonly ActionDefinition BladeOfHonor = new()
    {
        ActionId = 36922,
        Name = "Blade of Honor",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 1000,
        Radius = 5f
    };

    #endregion

    #region Atonement Actions (GCD)

    public static readonly ActionDefinition Atonement = new()
    {
        ActionId = 16460,
        Name = "Atonement",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 440
    };

    public static readonly ActionDefinition Supplication = new()
    {
        ActionId = 36918,
        Name = "Supplication",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 460
    };

    public static readonly ActionDefinition Sepulchre = new()
    {
        ActionId = 36919,
        Name = "Sepulchre",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 480
    };

    #endregion

    #region AoE Combo Actions (GCD)

    public static readonly ActionDefinition TotalEclipse = new()
    {
        ActionId = 7381,
        Name = "Total Eclipse",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition Prominence = new()
    {
        ActionId = 16457,
        Name = "Prominence",
        MinLevel = 40,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.MpRestore,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100, // 170 when combo
    };

    #endregion

    #region Magic Phase Actions (GCD)

    public static readonly ActionDefinition HolySpirit = new()
    {
        ActionId = 7384,
        Name = "Holy Spirit",
        MinLevel = 64,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f, // Instant during Requiescat
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 1000, // 0 during Requiescat
        DamagePotency = 400
    };

    public static readonly ActionDefinition HolyCircle = new()
    {
        ActionId = 16458,
        Name = "Holy Circle",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.5f, // Instant during Requiescat
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 1000, // 0 during Requiescat
        DamagePotency = 200
    };

    public static readonly ActionDefinition Confiteor = new()
    {
        ActionId = 16459,
        Name = "Confiteor",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0, // Requiescat only
        DamagePotency = 940
    };

    public static readonly ActionDefinition BladeOfFaith = new()
    {
        ActionId = 25748,
        Name = "Blade of Faith",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 740,
    };

    public static readonly ActionDefinition BladeOfTruth = new()
    {
        ActionId = 25749,
        Name = "Blade of Truth",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 840,
    };

    public static readonly ActionDefinition BladeOfValor = new()
    {
        ActionId = 25750,
        Name = "Blade of Valor",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 940,
    };

    #endregion

    #region oGCD Damage

    public static readonly ActionDefinition CircleOfScorn = new()
    {
        ActionId = 23,
        Name = "Circle of Scorn",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 25f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 140,
        AppliedStatusId = 248, // Circle of Scorn DoT
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Expiacion = new()
    {
        ActionId = 25747,
        Name = "Expiacion",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 25f,
        Range = 3f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 450
    };

    public static readonly ActionDefinition SpiritsWithin = new()
    {
        ActionId = 29,
        Name = "Spirits Within",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 270
    };

    public static readonly ActionDefinition Intervene = new()
    {
        ActionId = 16461,
        Name = "Intervene",
        MinLevel = 74,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 30f, // Per charge
        Range = 20f,
        MpCost = 0,
        DamagePotency = 150
    };

    #endregion

    #region Buff Actions (oGCD)

    public static readonly ActionDefinition FightOrFlight = new()
    {
        ActionId = 20,
        Name = "Fight or Flight",
        MinLevel = 2,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        AppliedStatusId = 76, // Fight or Flight
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition Requiescat = new()
    {
        ActionId = 7383,
        Name = "Requiescat",
        MinLevel = 68,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400,
        AppliedStatusId = 1368, // Requiescat
        AppliedStatusDuration = 30f
    };

    /// <summary>
    /// Defined for the Blade of Honor probe. Dispatch goes through Requiescat, which the game
    /// upgrades to Imperator at Lv.96.
    /// </summary>
    public static readonly ActionDefinition Imperator = new()
    {
        ActionId = 36921,
        Name = "Imperator",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 580,
        AppliedStatusId = 1368, // Requiescat / Confiteor Ready window
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition IronWill = new()
    {
        ActionId = 28,
        Name = "Iron Will",
        MinLevel = 10,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2f,
        MpCost = 0,
        AppliedStatusId = 79 // Iron Will
    };

    #endregion

    #region Defensive Actions (oGCD)

    public static readonly ActionDefinition Sheltron = new()
    {
        ActionId = 3542,
        Name = "Sheltron",
        MinLevel = 35,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Shield,
        CastTime = 0f,
        RecastTime = 5f,
        MpCost = 0,
        AppliedStatusId = 1856, // Sheltron
        AppliedStatusDuration = 6f
    };

    public static readonly ActionDefinition HolySheltron = new()
    {
        ActionId = 25746,
        Name = "Holy Sheltron",
        MinLevel = 82,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Shield | ActionEffectType.HoT,
        CastTime = 0f,
        RecastTime = 5f,
        MpCost = 0,
        AppliedStatusId = 2674, // Holy Sheltron
        AppliedStatusDuration = 8f
    };

    public static readonly ActionDefinition Sentinel = new()
    {
        ActionId = 17,
        Name = "Sentinel",
        MinLevel = 38,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = 74, // Sentinel
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Guardian = new()
    {
        ActionId = 36920,
        Name = "Guardian",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = 3835, // Guardian
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Bulwark = new()
    {
        ActionId = 22,
        Name = "Bulwark",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 90f,
        MpCost = 0,
        AppliedStatusId = 77, // Bulwark
        AppliedStatusDuration = 10f
    };

    public static readonly ActionDefinition HallowedGround = new()
    {
        ActionId = 30,
        Name = "Hallowed Ground",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 420f,
        MpCost = 0,
        AppliedStatusId = 82, // Hallowed Ground
        AppliedStatusDuration = 10f
    };

    public static readonly ActionDefinition DivineVeil = new()
    {
        ActionId = 3540,
        Name = "Divine Veil",
        MinLevel = 56,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 90f,
        MpCost = 0,
        Radius = 15f,
        AppliedStatusId = 727, // Divine Veil
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition PassageOfArms = new()
    {
        ActionId = 7385,
        Name = "Passage of Arms",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = 1175, // Passage of Arms
        AppliedStatusDuration = 18f
    };

    public static readonly ActionDefinition Cover = new()
    {
        ActionId = 27,
        Name = "Cover",
        MinLevel = 45,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Range = 10f,
        MpCost = 0,
        AppliedStatusId = 80, // Covered
        AppliedStatusDuration = 12f
    };

    public static readonly ActionDefinition Clemency = new()
    {
        ActionId = 3541,
        Name = "Clemency",
        MinLevel = 58,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 1.5f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 2000,
        HealPotency = 1200
    };

    #endregion

    #region Role Actions (oGCD)

    public static readonly ActionDefinition ShieldLob = new()
    {
        ActionId = 24,
        Name = "Shield Lob",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 20f,
        MpCost = 0,
        DamagePotency = 150
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint IronWill = 79;
        public const uint FightOrFlight = 76;
        public const uint Requiescat = 1368;
        public const uint SwordOath = 1902; // same id as AtonementReady
        public const uint AtonementReady = 1902;
        public const uint DivineMight = 2673; // Granted by Royal Authority; makes next Holy Spirit instant
        public const uint GoringBladeDot = 725;
        public const uint GoringBladeReady = 3847; // Granted by Fight or Flight from Lv.54; enables Goring Blade
        public const uint CircleOfScornDot = 248;
        public const uint Sheltron = 1856;
        public const uint HolySheltron = 2674;
        public const uint Sentinel = 74;
        public const uint Guardian = 3835;
        public const uint Bulwark = 77;
        public const uint HallowedGround = 82;
        public const uint DivineVeil = 727;
        public const uint PassageOfArms = 1175;
        public const uint Rampart = 1191;
        public const uint Reprisal = 1193;
        public const uint ArmsLength = 1209;
        public const uint Covered = 80;
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetComboFinisher(byte level, IActionService? actionService = null)
    {
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, RoyalAuthority))
            return RoyalAuthority;
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, RageOfHalone))
            return RageOfHalone;
        return RiotBlade;
    }

    public static ActionDefinition GetSheltronAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, HolySheltron, Sheltron);

    public static ActionDefinition GetSentinelAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Guardian, Sentinel);

    #endregion
}

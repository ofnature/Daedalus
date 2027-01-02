using Daedalus.Models.Action;

namespace Daedalus.Data;

public static class RPRActions
{
    #region Basic Combo GCDs

    public static readonly ActionDefinition Slice = new()
    {
        ActionId = 24373,
        Name = "Slice",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 320
    };

    public static readonly ActionDefinition WaxingSlice = new()
    {
        ActionId = 24374,
        Name = "Waxing Slice",
        MinLevel = 5,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 400
    };

    public static readonly ActionDefinition InfernalSlice = new()
    {
        ActionId = 24375,
        Name = "Infernal Slice",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    #endregion

    #region AoE Combo GCDs

    public static readonly ActionDefinition SpinningScythe = new()
    {
        ActionId = 24376,
        Name = "Spinning Scythe",
        MinLevel = 25,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 140
    };

    public static readonly ActionDefinition NightmareScythe = new()
    {
        ActionId = 24377,
        Name = "Nightmare Scythe",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 180
    };

    #endregion

    #region Death's Design (DoT/Debuff)

    public static readonly ActionDefinition ShadowOfDeath = new()
    {
        ActionId = 24378,
        Name = "Shadow of Death",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 300,
        AppliedStatusId = StatusIds.DeathsDesign,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition WhorlOfDeath = new()
    {
        ActionId = 24379,
        Name = "Whorl of Death",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Debuff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100,
        AppliedStatusId = StatusIds.DeathsDesign,
        AppliedStatusDuration = 30f
    };

    #endregion

    #region Soul Reaver GCDs (Gibbet/Gallows/Guillotine)

    public static readonly ActionDefinition Gibbet = new()
    {
        ActionId = 24382,
        Name = "Gibbet",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 460,
        AppliedStatusId = StatusIds.EnhancedGallows,
        AppliedStatusDuration = 60f
    };

    public static readonly ActionDefinition Gallows = new()
    {
        ActionId = 24383,
        Name = "Gallows",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 460,
        AppliedStatusId = StatusIds.EnhancedGibbet,
        AppliedStatusDuration = 60f
    };

    public static readonly ActionDefinition Guillotine = new()
    {
        ActionId = 24384,
        Name = "Guillotine",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 0f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 200
    };

    public static readonly ActionDefinition VoidReaping = new()
    {
        ActionId = 24395,
        Name = "Void Reaping",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1.5f, // Reduced GCD during Enshroud
        Range = 3f,
        MpCost = 0,
        DamagePotency = 460,
        AppliedStatusId = StatusIds.EnhancedCrossReaping,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition CrossReaping = new()
    {
        ActionId = 24396,
        Name = "Cross Reaping",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1.5f, // Reduced GCD during Enshroud
        Range = 3f,
        MpCost = 0,
        DamagePotency = 460,
        AppliedStatusId = StatusIds.EnhancedVoidReaping,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition GrimReaping = new()
    {
        ActionId = 24397,
        Name = "Grim Reaping",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f, // Reduced GCD during Enshroud
        Range = 0f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 200
    };

    #endregion

    #region Enshroud Finishers

    public static readonly ActionDefinition Communio = new()
    {
        ActionId = 24398,
        Name = "Communio",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.3f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 1100
    };

    public static readonly ActionDefinition Perfectio = new()
    {
        ActionId = 36973,
        Name = "Perfectio",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 1300
    };

    public static readonly ActionDefinition ExecutionersGibbet = new()
    {
        ActionId = 36970,
        Name = "Executioner's Gibbet",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition ExecutionersGallows = new()
    {
        ActionId = 36971,
        Name = "Executioner's Gallows",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition ExecutionersGuillotine = new()
    {
        ActionId = 36972,
        Name = "Executioner's Guillotine",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 8f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 340
    };

    #endregion

    #region Soul Spenders (oGCD)

    public static readonly ActionDefinition BloodStalk = new()
    {
        ActionId = 24389,
        Name = "Blood Stalk",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 340
    };

    public static readonly ActionDefinition GrimSwathe = new()
    {
        ActionId = 24392,
        Name = "Grim Swathe",
        MinLevel = 55,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 140
    };

    public static readonly ActionDefinition Gluttony = new()
    {
        ActionId = 24393,
        Name = "Gluttony",
        MinLevel = 76,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 3f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 520
    };

    public static readonly ActionDefinition UnveiledGibbet = new()
    {
        ActionId = 24390,
        Name = "Unveiled Gibbet",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 440
    };

    public static readonly ActionDefinition UnveiledGallows = new()
    {
        ActionId = 24391,
        Name = "Unveiled Gallows",
        MinLevel = 70,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 440
    };

    #endregion

    #region Enshroud Actions

    public static readonly ActionDefinition Enshroud = new()
    {
        ActionId = 24394,
        Name = "Enshroud",
        MinLevel = 80,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 15f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Enshrouded,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition LemuresSlice = new()
    {
        ActionId = 24399,
        Name = "Lemure's Slice",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 280
    };

    public static readonly ActionDefinition LemuresScythe = new()
    {
        ActionId = 24400,
        Name = "Lemure's Scythe",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition Sacrificium = new()
    {
        ActionId = 36969,
        Name = "Sacrificium",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 530
    };

    #endregion

    #region Party Buff

    public static readonly ActionDefinition ArcaneCircle = new()
    {
        ActionId = 24405,
        Name = "Arcane Circle",
        MinLevel = 72,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.ArcaneCircle,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition PlentifulHarvest = new()
    {
        ActionId = 24385,
        Name = "Plentiful Harvest",
        MinLevel = 88,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 15f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 1000 // Base potency, scales with stacks
    };

    #endregion

    #region Utility Actions

    public static readonly ActionDefinition SoulSlice = new()
    {
        ActionId = 24380,
        Name = "Soul Slice",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f, // 30s per charge
        Range = 3f,
        MpCost = 0,
        DamagePotency = 460
    };

    public static readonly ActionDefinition SoulScythe = new()
    {
        ActionId = 24381,
        Name = "Soul Scythe",
        MinLevel = 65,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 30f, // 30s per charge
        Range = 0f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 180
    };

    public static readonly ActionDefinition HarvestMoon = new()
    {
        ActionId = 24388,
        Name = "Harvest Moon",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 800
    };

    public static readonly ActionDefinition Soulsow = new()
    {
        ActionId = 24387,
        Name = "Soulsow",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 5f,
        RecastTime = 2.5f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Soulsow,
        AppliedStatusDuration = 3600f
    };

    public static readonly ActionDefinition HellsIngress = new()
    {
        ActionId = 24401,
        Name = "Hell's Ingress",
        MinLevel = 20,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Movement | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 15f,
        MpCost = 0
    };

    public static readonly ActionDefinition HellsEgress = new()
    {
        ActionId = 24402,
        Name = "Hell's Egress",
        MinLevel = 20,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Movement | ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 20f,
        Range = 15f,
        MpCost = 0
    };

    public static readonly ActionDefinition Regress = new()
    {
        ActionId = 24403,
        Name = "Regress",
        MinLevel = 74,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Movement,
        CastTime = 0f,
        RecastTime = 1f,
        MpCost = 0
    };

    public static readonly ActionDefinition Harpe = new()
    {
        ActionId = 24386,
        Name = "Harpe",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 1.3f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition ArcaneCrest = new()
    {
        ActionId = 24404,
        Name = "Arcane Crest",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 30f,
        MpCost = 0
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint DeathsDesign = 2586;

        public const uint SoulReaver = 2587;

        public const uint EnhancedGibbet = 2588;
        public const uint EnhancedGallows = 2589;

        public const uint EnhancedVoidReaping = 2590;
        public const uint EnhancedCrossReaping = 2591;

        public const uint Enshrouded = 2593;

        public const uint ArcaneCircle = 2599;
        public const uint CircleOfSacrifice = 2600; // party members near Arcane Circle
        public const uint ImmortalSacrifice = 2592;
        public const uint BloodsownCircle = 2972; // self-buff from Arcane Circle; grants Immortal Sacrifice stacks on expiry

        public const uint Soulsow = 2594;

        public const uint PerfectioParata = 3860;

        public const uint Executioner = 3858; // granted by Plentiful Harvest at Lv.96+
        public const uint PerfectioOcculta = 3859; // precedes PerfectioParata

        public const uint Oblatio = 3857;

        public const uint IdealHost = 3905;

        public const uint EnhancedHarpe = 2845;

        // Arcane Crest barrier
        public const uint Threshold = 2595;
        public const uint CrestOfTimeBorrowed = 2597;
        public const uint CrestOfTimeReturned = 2598;

        public const uint TrueNorth = 1250;
        public const uint Bloodbath = 84;
        public const uint ArmsLength = 1209;
        public const uint Feint = 1195;
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetSoulReaverAction(bool hasEnhancedGibbet, bool hasEnhancedGallows, bool isAoe)
    {
        if (isAoe)
            return Guillotine;

        if (hasEnhancedGibbet)
            return Gibbet;
        if (hasEnhancedGallows)
            return Gallows;

        return Gibbet;
    }

    public static ActionDefinition GetEnshroudGcd(bool hasEnhancedVoidReaping, bool hasEnhancedCrossReaping, bool isAoe)
    {
        if (isAoe)
            return GrimReaping;

        if (hasEnhancedVoidReaping)
            return VoidReaping;
        if (hasEnhancedCrossReaping)
            return CrossReaping;

        return VoidReaping;
    }

    public static ActionDefinition GetSoulSpender(bool hasEnhancedGibbet, bool hasEnhancedGallows, bool gluttonyReady, bool isAoe)
    {
        if (isAoe)
            return GrimSwathe;

        if (gluttonyReady)
            return Gluttony;

        if (hasEnhancedGibbet)
            return UnveiledGibbet;
        if (hasEnhancedGallows)
            return UnveiledGallows;

        return BloodStalk;
    }

    #endregion
}

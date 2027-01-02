using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class RDMActions
{
    #region Filler GCDs (Hardcast)

    public static readonly ActionDefinition Jolt = new()
    {
        ActionId = 7503,
        Name = "Jolt",
        MinLevel = 2,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 170
    };

    public static readonly ActionDefinition Jolt2 = new()
    {
        ActionId = 7524,
        Name = "Jolt II",
        MinLevel = 62,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 280
    };

    public static readonly ActionDefinition Jolt3 = new()
    {
        ActionId = 37004,
        Name = "Jolt III",
        MinLevel = 84,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 360
    };

    #endregion

    #region Long Spells (Dualcast Consumers)

    public static readonly ActionDefinition Verthunder = new()
    {
        ActionId = 7505,
        Name = "Verthunder",
        MinLevel = 4,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 5.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 360
    };

    public static readonly ActionDefinition Veraero = new()
    {
        ActionId = 7507,
        Name = "Veraero",
        MinLevel = 10,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 5.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 360
    };

    public static readonly ActionDefinition Verthunder3 = new()
    {
        ActionId = 25855,
        Name = "Verthunder III",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 5.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 440
    };

    public static readonly ActionDefinition Veraero3 = new()
    {
        ActionId = 25856,
        Name = "Veraero III",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 5.0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 300,
        DamagePotency = 440
    };

    #endregion

    #region Proc Spells (Instant)

    public static readonly ActionDefinition Verfire = new()
    {
        ActionId = 7510,
        Name = "Verfire",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 380
    };

    public static readonly ActionDefinition Verstone = new()
    {
        ActionId = 7511,
        Name = "Verstone",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 380
    };

    #endregion

    #region Melee Combo GCDs

    public static readonly ActionDefinition Riposte = new()
    {
        ActionId = 7504,
        Name = "Riposte",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 130
    };

    public static readonly ActionDefinition EnchantedRiposte = new()
    {
        ActionId = 7527,
        Name = "Enchanted Riposte",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f, // Weaponskill recast
        Range = 3f,
        MpCost = 0,
        DamagePotency = 300
    };

    public static readonly ActionDefinition Zwerchhau = new()
    {
        ActionId = 7512,
        Name = "Zwerchhau",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition EnchantedZwerchhau = new()
    {
        ActionId = 7528,
        Name = "Enchanted Zwerchhau",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 360
    };

    public static readonly ActionDefinition Redoublement = new()
    {
        ActionId = 7516,
        Name = "Redoublement",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 100
    };

    public static readonly ActionDefinition EnchantedRedoublement = new()
    {
        ActionId = 7529,
        Name = "Enchanted Redoublement",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.2f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 500
    };

    #endregion

    #region Finisher GCDs

    public static readonly ActionDefinition Verflare = new()
    {
        ActionId = 7525,
        Name = "Verflare",
        MinLevel = 68,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 620
    };

    public static readonly ActionDefinition Verholy = new()
    {
        ActionId = 7526,
        Name = "Verholy",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 620
    };

    public static readonly ActionDefinition Scorch = new()
    {
        ActionId = 16530,
        Name = "Scorch",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition Resolution = new()
    {
        ActionId = 25858,
        Name = "Resolution",
        MinLevel = 90,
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

    public static readonly ActionDefinition GrandImpact = new()
    {
        ActionId = 37006,
        Name = "Grand Impact",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 600
    };

    #endregion

    #region AoE GCDs

    public static readonly ActionDefinition Verthunder2 = new()
    {
        ActionId = 16524,
        Name = "Verthunder II",
        MinLevel = 18,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 200,
        DamagePotency = 140
    };

    public static readonly ActionDefinition Veraero2 = new()
    {
        ActionId = 16525,
        Name = "Veraero II",
        MinLevel = 22,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 200,
        DamagePotency = 140
    };

    public static readonly ActionDefinition Impact = new()
    {
        ActionId = 16526,
        Name = "Impact",
        MinLevel = 66,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 5.0f, // Instant with Dualcast
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 300,
        DamagePotency = 210
    };

    /// <summary>
    /// Base Moulinet hotbar id. Only this id morphs via GetAdjustedActionId (7513, then 7530 at
    /// 20|20 mana, 37002 Deux, 37003 Trois); probing 7530 always returns itself.
    /// </summary>
    public const uint MoulinetHotbarBaseId = 7513;

    public static readonly ActionDefinition EnchantedMoulinet = new()
    {
        ActionId = 7530,
        Name = "Enchanted Moulinet",
        MinLevel = 52,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 130
    };

    public static readonly ActionDefinition EnchantedMoulinetDeux = new()
    {
        ActionId = 37002,
        Name = "Enchanted Moulinet Deux",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 140
    };

    public static readonly ActionDefinition EnchantedMoulinetTrois = new()
    {
        ActionId = 37003,
        Name = "Enchanted Moulinet Trois",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1.5f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 150
    };

    #endregion

    #region oGCDs - Damage

    public static readonly ActionDefinition Fleche = new()
    {
        ActionId = 7517,
        Name = "Fleche",
        MinLevel = 45,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 25f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 480
    };

    public static readonly ActionDefinition ContreSixte = new()
    {
        ActionId = 7519,
        Name = "Contre Sixte",
        MinLevel = 56,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 45f,
        Range = 25f,
        Radius = 6f,
        MpCost = 0,
        DamagePotency = 420
    };

    public static readonly ActionDefinition CorpsACorps = new()
    {
        ActionId = 7506,
        Name = "Corps-a-corps",
        MinLevel = 6,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 35f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 130
    };

    public static readonly ActionDefinition Engagement = new()
    {
        ActionId = 16527,
        Name = "Engagement",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 35f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 180
    };

    public static readonly ActionDefinition Displacement = new()
    {
        ActionId = 7515,
        Name = "Displacement",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 35f,
        Range = 3f,
        MpCost = 0,
        DamagePotency = 180
    };

    public static readonly ActionDefinition ViceOfThorns = new()
    {
        ActionId = 37005,
        Name = "Vice of Thorns",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 700
    };

    public static readonly ActionDefinition Prefulgence = new()
    {
        ActionId = 37007,
        Name = "Prefulgence",
        MinLevel = 100,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 900
    };

    #endregion

    #region oGCDs - Buffs

    public static readonly ActionDefinition Embolden = new()
    {
        ActionId = 7520,
        Name = "Embolden",
        MinLevel = 58,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Embolden,
        AppliedStatusDuration = 20f
    };

    public static readonly ActionDefinition Manafication = new()
    {
        ActionId = 7521,
        Name = "Manafication",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 110f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Manafication,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition Acceleration = new()
    {
        ActionId = 7518,
        Name = "Acceleration",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 55f, // 2 charges at Lv.88
        MpCost = 0,
        AppliedStatusId = StatusIds.Acceleration,
        AppliedStatusDuration = 20f
    };

    #endregion

    #region Utility

    public static readonly ActionDefinition Vercure = new()
    {
        ActionId = 7514,
        Name = "Vercure",
        MinLevel = 54,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Heal,
        CastTime = 2.0f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 500,
        HealPotency = 350
    };

    public static readonly ActionDefinition Verraise = new()
    {
        CanTargetDead = true,
        ActionId = 7523,
        Name = "Verraise",
        MinLevel = 64,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Raise,
        CastTime = 10f,
        RecastTime = 2.5f,
        Range = 30f,
        MpCost = 2400
    };

    public static readonly ActionDefinition MagickBarrier = new()
    {
        ActionId = 25857,
        Name = "Magick Barrier",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.MagickBarrier,
        AppliedStatusDuration = 10f
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint Swiftcast = 167;
        public const uint LucidDreaming = 1204;
        public const uint Surecast = 160;

        public const uint Dualcast = 1249;
        public const uint VerfireReady = 1234;
        public const uint VerstoneReady = 1235;
        public const uint Acceleration = 1238;
        public const uint Embolden = 1239;          // self
        public const uint EmboldenParty = 1297;     // party members
        public const uint Manafication = 1971;
        public const uint MagickBarrier = 2707;

        public const uint MagickedSwordplay = 3875; // 3 free enchanted melee GCDs from Manafication
        public const uint ThornedFlourish = 3876;
        public const uint GrandImpactReady = 3877;
        public const uint PrefulgenceReady = 3878;  // 4322 is the PvP row

        public const uint Addle = 1203;
    }

    #endregion

    #region Lookup Helpers

    /// <summary>Highest level first.</summary>
    public static readonly ActionDefinition[] JoltGcds =
    {
        Jolt3, Jolt2, Jolt
    };

    public static ActionDefinition GetJoltSpell(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, JoltGcds, Jolt);

    public static ActionDefinition GetVerthunderSpell(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Verthunder3, Verthunder);

    public static ActionDefinition GetVeraeroSpell(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Veraero3, Veraero);

    public static ActionDefinition GetBalancedLongSpell(byte level, int blackMana, int whiteMana)
    {
        var imbalance = blackMana - whiteMana;
        if (imbalance >= 25)
            return GetVeraeroSpell(level);
        if (imbalance <= -25)
            return GetVerthunderSpell(level);

        if (blackMana <= whiteMana)
            return GetVerthunderSpell(level);
        return GetVeraeroSpell(level);
    }

    public static ActionDefinition? GetProcSpell(byte level, bool hasVerfire, bool hasVerstone,
        float verfireRemaining, float verstoneRemaining, int blackMana, int whiteMana)
    {
        if (!hasVerfire && !hasVerstone)
            return null;

        if (hasVerfire && !hasVerstone && level >= Verfire.MinLevel)
            return Verfire;
        if (hasVerstone && !hasVerfire && level >= Verstone.MinLevel)
            return Verstone;

        if (verfireRemaining < verstoneRemaining && verfireRemaining < 5f && level >= Verfire.MinLevel)
            return Verfire;
        if (verstoneRemaining < verfireRemaining && verstoneRemaining < 5f && level >= Verstone.MinLevel)
            return Verstone;

        var imbalance = blackMana - whiteMana;
        if (imbalance >= 0 && level >= Verstone.MinLevel)
            return Verstone;
        if (level >= Verfire.MinLevel)
            return Verfire;

        return null;
    }

    public static ActionDefinition GetFinisher(byte level, int blackMana, int whiteMana)
    {
        if (level < Verholy.MinLevel)
            return Verflare;

        if (blackMana <= whiteMana)
            return Verflare;
        return Verholy;
    }

    public static ActionDefinition GetAoeHardcast(byte level, int blackMana, int whiteMana)
    {
        if (level < Verthunder2.MinLevel)
            return GetJoltSpell(level);

        var imbalance = blackMana - whiteMana;
        if (imbalance >= 0 && level >= Veraero2.MinLevel)
            return Veraero2;
        return Verthunder2;
    }

    public static bool IsManaBalanced(int blackMana, int whiteMana)
    {
        var imbalance = System.Math.Abs(blackMana - whiteMana);
        return imbalance < 30;
    }

    #endregion
}

using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

/// <summary>Bard action definitions.</summary>
public static class BRDActions
{
    #region Single-Target GCDs

    /// <summary>35% chance to grant Hawk's Eye. Becomes Burst Shot at 76.</summary>
    public static readonly ActionDefinition HeavyShot = new()
    {
        ActionId = 97,
        Name = "Heavy Shot",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 160
    };

    /// <summary>35% chance to grant Hawk's Eye.</summary>
    public static readonly ActionDefinition BurstShot = new()
    {
        ActionId = 16495,
        Name = "Burst Shot",
        MinLevel = 76,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 220
    };

    /// <summary>Spends Hawk's Eye. Becomes Refulgent Arrow at 70.</summary>
    public static readonly ActionDefinition StraightShot = new()
    {
        ActionId = 98,
        Name = "Straight Shot",
        MinLevel = 2,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 200
    };

    /// <summary>Spends Hawk's Eye.</summary>
    public static readonly ActionDefinition RefulgentArrow = new()
    {
        ActionId = 7409,
        Name = "Refulgent Arrow",
        MinLevel = 70,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 280
    };

    #endregion

    #region DoT Actions

    /// <summary>Becomes Caustic Bite at 64.</summary>
    public static readonly ActionDefinition VenomousBite = new()
    {
        ActionId = 100,
        Name = "Venomous Bite",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 100,
        AppliedStatusId = StatusIds.VenomousBite,
        AppliedStatusDuration = 45f
    };

    public static readonly ActionDefinition CausticBite = new()
    {
        ActionId = 7406,
        Name = "Caustic Bite",
        MinLevel = 64,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 150,
        AppliedStatusId = StatusIds.CausticBite,
        AppliedStatusDuration = 45f
    };

    /// <summary>Becomes Stormbite at 64.</summary>
    public static readonly ActionDefinition Windbite = new()
    {
        ActionId = 113,
        Name = "Windbite",
        MinLevel = 30,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 60,
        AppliedStatusId = StatusIds.Windbite,
        AppliedStatusDuration = 45f
    };

    public static readonly ActionDefinition Stormbite = new()
    {
        ActionId = 7407,
        Name = "Stormbite",
        MinLevel = 64,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 100,
        AppliedStatusId = StatusIds.Stormbite,
        AppliedStatusDuration = 45f
    };

    /// <summary>Refreshes both DoTs with the current buffs.</summary>
    public static readonly ActionDefinition IronJaws = new()
    {
        ActionId = 3560,
        Name = "Iron Jaws",
        MinLevel = 56,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 100
    };

    #endregion

    #region Soul Voice GCDs

    /// <summary>Spends 20 to 100 Soul Voice; at 80 or more grants Blast Arrow Ready.</summary>
    public static readonly ActionDefinition ApexArrow = new()
    {
        ActionId = 16496,
        Name = "Apex Arrow",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 500 // at 100 gauge
    };

    /// <summary>Needs Blast Arrow Ready.</summary>
    public static readonly ActionDefinition BlastArrow = new()
    {
        ActionId = 25784,
        Name = "Blast Arrow",
        MinLevel = 86,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 600
    };

    #endregion

    #region Proc GCDs

    /// <summary>Needs Resonant Arrow Ready from Barrage.</summary>
    public static readonly ActionDefinition ResonantArrow = new()
    {
        ActionId = 36976,
        Name = "Resonant Arrow",
        MinLevel = 96,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 600
    };

    /// <summary>Needs Radiant Encore Ready from Radiant Finale; scales with the Coda spent.</summary>
    public static readonly ActionDefinition RadiantEncore = new()
    {
        ActionId = 36977,
        Name = "Radiant Encore",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 900 // at 3 Coda
    };

    #endregion

    #region AoE GCDs

    /// <summary>35% chance to grant Hawk's Eye. Becomes Ladonsbite at 82.</summary>
    public static readonly ActionDefinition QuickNock = new()
    {
        ActionId = 106,
        Name = "Quick Nock",
        MinLevel = 18,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 12f,
        Radius = 12f,
        MpCost = 0,
        DamagePotency = 110
    };

    /// <summary>35% chance to grant Hawk's Eye.</summary>
    public static readonly ActionDefinition Ladonsbite = new()
    {
        ActionId = 25783,
        Name = "Ladonsbite",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 12f,
        Radius = 12f,
        MpCost = 0,
        DamagePotency = 130
    };

    /// <summary>AoE Hawk's Eye spender; replaces Wide Volley.</summary>
    public static readonly ActionDefinition Shadowbite = new()
    {
        ActionId = 16494,
        Name = "Shadowbite",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 170
    };

    /// <summary>AoE Hawk's Eye spender.</summary>
    public static readonly ActionDefinition WideVolley = new()
    {
        ActionId = 36974,
        Name = "Wide Volley",
        MinLevel = 25,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 140
    };

    #endregion

    #region Songs (oGCD)

    /// <summary>+1% party damage; Repertoire procs reset Bloodletter.</summary>
    public static readonly ActionDefinition MagesBallad = new()
    {
        ActionId = 114,
        Name = "Mage's Ballad",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.MagesBallad,
        AppliedStatusDuration = 45f
    };

    /// <summary>+3% party direct hit; Repertoire stacks give a speed buff.</summary>
    public static readonly ActionDefinition ArmysPaeon = new()
    {
        ActionId = 116,
        Name = "Army's Paeon",
        MinLevel = 40,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.ArmysPaeon,
        AppliedStatusDuration = 45f
    };

    /// <summary>+2% party crit; Repertoire stacks feed Pitch Perfect.</summary>
    public static readonly ActionDefinition WanderersMinuet = new()
    {
        ActionId = 3559,
        Name = "The Wanderer's Minuet",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.WanderersMinuet,
        AppliedStatusDuration = 45f
    };

    #endregion

    #region oGCD Damage

    /// <summary>3 charges. Becomes Heartbreak Shot at 92.</summary>
    public static readonly ActionDefinition Bloodletter = new()
    {
        ActionId = 110,
        Name = "Bloodletter",
        MinLevel = 12,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 15f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 130
    };

    /// <summary>3 charges.</summary>
    public static readonly ActionDefinition HeartbreakShot = new()
    {
        ActionId = 36975,
        Name = "Heartbreak Shot",
        MinLevel = 92,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 15f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 180
    };

    /// <summary>Shares its 3 charges with Bloodletter.</summary>
    public static readonly ActionDefinition RainOfDeath = new()
    {
        ActionId = 117,
        Name = "Rain of Death",
        MinLevel = 45,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 15f,
        Range = 25f,
        Radius = 8f,
        MpCost = 0,
        DamagePotency = 100
    };

    /// <summary>Always grants Repertoire during a song.</summary>
    public static readonly ActionDefinition EmpyrealArrow = new()
    {
        ActionId = 3558,
        Name = "Empyreal Arrow",
        MinLevel = 54,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 15f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 260
    };

    public static readonly ActionDefinition Sidewinder = new()
    {
        ActionId = 3562,
        Name = "Sidewinder",
        MinLevel = 60,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 60f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 400
    };

    /// <summary>Spends 1 to 3 Repertoire stacks; only during Wanderer's Minuet.</summary>
    public static readonly ActionDefinition PitchPerfect = new()
    {
        ActionId = 7404,
        Name = "Pitch Perfect",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 1f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 360 // at 3 stacks
    };

    #endregion

    #region Buff oGCDs

    /// <summary>+15% damage for 20s.</summary>
    public static readonly ActionDefinition RagingStrikes = new()
    {
        ActionId = 101,
        Name = "Raging Strikes",
        MinLevel = 4,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.RagingStrikes,
        AppliedStatusDuration = 20f
    };

    /// <summary>+20% party direct hit rate for 15s.</summary>
    public static readonly ActionDefinition BattleVoice = new()
    {
        ActionId = 118,
        Name = "Battle Voice",
        MinLevel = 50,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.BattleVoice,
        AppliedStatusDuration = 15f
    };

    /// <summary>+2% to +6% party damage by Coda count; grants Radiant Encore Ready.</summary>
    public static readonly ActionDefinition RadiantFinale = new()
    {
        ActionId = 25785,
        Name = "Radiant Finale",
        MinLevel = 90,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 110f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.RadiantFinale,
        AppliedStatusDuration = 20f
    };

    /// <summary>Next single-target GCD hits 3 times; grants Resonant Arrow Ready from 96.</summary>
    public static readonly ActionDefinition Barrage = new()
    {
        ActionId = 107,
        Name = "Barrage",
        MinLevel = 38,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Barrage,
        AppliedStatusDuration = 10f
    };

    #endregion

    #region Utility oGCDs

    /// <summary>Party takes 15% less damage for 15s.</summary>
    public static readonly ActionDefinition Troubadour = new()
    {
        ActionId = 7405,
        Name = "Troubadour",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 90f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Troubadour,
        AppliedStatusDuration = 15f
    };

    /// <summary>Party gets 15% more healing for 15s.</summary>
    public static readonly ActionDefinition NaturesMinne = new()
    {
        ActionId = 7408,
        Name = "Nature's Minne",
        MinLevel = 66,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 30f,
        MpCost = 0,
        AppliedStatusId = StatusIds.NaturesMinne,
        AppliedStatusDuration = 15f
    };

    /// <summary>Removes one cleansable debuff, or blocks the next one.</summary>
    public static readonly ActionDefinition WardensPaean = new()
    {
        ActionId = 3561,
        Name = "The Warden's Paean",
        MinLevel = 35,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.SingleAlly,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 45f,
        Range = 30f,
        MpCost = 0
    };

    /// <summary>Jumps 10y backwards.</summary>
    public static readonly ActionDefinition RepellingShot = new()
    {
        ActionId = 112,
        Name = "Repelling Shot",
        MinLevel = 15,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 30f,
        MpCost = 0
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        public const uint StraightShotReady = 3861;  // Hawk's Eye
        public const uint RagingStrikes = 125;
        public const uint BattleVoice = 141;
        public const uint Barrage = 128;
        public const uint RadiantFinale = 2964;
        public const uint BlastArrowReady = 2692;
        public const uint ResonantArrowReady = 3862;
        public const uint RadiantEncoreReady = 3863;

        // Songs, on self.
        public const uint MagesBallad = 135;
        public const uint ArmysPaeon = 137;
        public const uint WanderersMinuet = 2009;

        // DoTs, on the target.
        public const uint VenomousBite = 124;
        public const uint Windbite = 129;
        public const uint CausticBite = 1200;
        public const uint Stormbite = 1201;

        public const uint Troubadour = 1934;
        public const uint NaturesMinne = 1202;

        public const uint ArmsLength = 1209;
        public const uint Peloton = 1199;
    }

    #endregion

    #region Song Enum

    /// <summary>Song values as the game gauge reports them.</summary>
    public enum Song : byte
    {
        None = 0,
        MagesBallad = 1,
        ArmysPaeon = 2,
        WanderersMinuet = 3
    }

    #endregion

    #region Lookup Helpers

    public static ActionDefinition GetFiller(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, BurstShot, HeavyShot);

    public static ActionDefinition GetProcAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, RefulgentArrow, StraightShot);

    public static ActionDefinition GetCausticBite(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, CausticBite, VenomousBite);

    public static ActionDefinition GetStormbite(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Stormbite, Windbite);

    public static ActionDefinition GetAoeFiller(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Ladonsbite, QuickNock);

    /// <summary>Shadowbite or Wide Volley. Below 25 there is none; spend the proc on the single-target shot.</summary>
    public static ActionDefinition GetAoeProcAction(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Shadowbite, WideVolley);

    public static ActionDefinition GetBloodletter(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, HeartbreakShot, Bloodletter);

    public static uint GetCausticBiteStatusId(byte level)
    {
        if (level >= CausticBite.MinLevel)
            return StatusIds.CausticBite;
        return StatusIds.VenomousBite;
    }

    public static uint GetStormbiteStatusId(byte level)
    {
        if (level >= Stormbite.MinLevel)
            return StatusIds.Stormbite;
        return StatusIds.Windbite;
    }

    #endregion
}

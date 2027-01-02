using Daedalus.Models.Action;
using Daedalus.Services.Action;

namespace Daedalus.Data;

public static class BLMActions
{
    #region Fire Phase GCDs

    /// <summary>Grants Astral Fire or removes Umbral Ice.</summary>
    public static readonly ActionDefinition Fire = new()
    {
        ActionId = 141,
        Name = "Fire",
        MinLevel = 2,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 800,
        DamagePotency = 180
    };

    /// <summary>Grants Astral Fire III.</summary>
    public static readonly ActionDefinition Fire3 = new()
    {
        ActionId = 152,
        Name = "Fire III",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 2000,
        DamagePotency = 280
    };

    /// <summary>Does not refresh the Astral Fire timer.</summary>
    public static readonly ActionDefinition Fire4 = new()
    {
        ActionId = 3577,
        Name = "Fire IV",
        MinLevel = 60,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.8f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 800,
        DamagePotency = 640
    };

    /// <summary>Spends all remaining MP and grants Astral Fire III.</summary>
    public static readonly ActionDefinition Despair = new()
    {
        ActionId = 16505,
        Name = "Despair",
        MinLevel = 72,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.0f, // instant at level 100 (Enhanced Astral Fire)
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 800, // minimum; spends all remaining MP
        DamagePotency = 380
    };

    /// <summary>Replaces Fire II.</summary>
    public static readonly ActionDefinition HighFire2 = new()
    {
        ActionId = 25794,
        Name = "High Fire II",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 1500,
        DamagePotency = 140
    };

    public static readonly ActionDefinition Fire2 = new()
    {
        ActionId = 147,
        Name = "Fire II",
        MinLevel = 18,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 1500,
        DamagePotency = 80
    };

    /// <summary>Spends all remaining MP.</summary>
    public static readonly ActionDefinition Flare = new()
    {
        ActionId = 162,
        Name = "Flare",
        MinLevel = 50,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 4.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 800, // minimum; spends all remaining MP
        DamagePotency = 240
    };

    /// <summary>Needs 6 Astral Soul stacks.</summary>
    public static readonly ActionDefinition FlareStar = new()
    {
        ActionId = 36989,
        Name = "Flare Star",
        MinLevel = 100,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 400
    };

    #endregion

    #region Ice Phase GCDs

    /// <summary>Grants Umbral Ice or removes Astral Fire.</summary>
    public static readonly ActionDefinition Blizzard = new()
    {
        ActionId = 142,
        Name = "Blizzard",
        MinLevel = 1,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 180
    };

    /// <summary>Grants Umbral Ice III.</summary>
    public static readonly ActionDefinition Blizzard3 = new()
    {
        ActionId = 154,
        Name = "Blizzard III",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 800,
        DamagePotency = 280
    };

    /// <summary>Grants Umbral Hearts; needs Umbral Ice III.</summary>
    public static readonly ActionDefinition Blizzard4 = new()
    {
        ActionId = 3576,
        Name = "Blizzard IV",
        MinLevel = 58,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 800,
        DamagePotency = 320
    };

    /// <summary>Replaces Blizzard II; grants Umbral Hearts.</summary>
    public static readonly ActionDefinition HighBlizzard2 = new()
    {
        ActionId = 25795,
        Name = "High Blizzard II",
        MinLevel = 82,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 800,
        DamagePotency = 140
    };

    public static readonly ActionDefinition Blizzard2 = new()
    {
        ActionId = 25793,
        Name = "Blizzard II",
        MinLevel = 12,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 3.0f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 800,
        DamagePotency = 80
    };

    /// <summary>Grants Umbral Hearts in Umbral Ice.</summary>
    public static readonly ActionDefinition Freeze = new()
    {
        ActionId = 159,
        Name = "Freeze",
        MinLevel = 40,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.8f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 1000,
        DamagePotency = 120
    };

    /// <summary>Usable only in Umbral Ice; refreshes the element timer.</summary>
    public static readonly ActionDefinition UmbralSoul = new()
    {
        ActionId = 16506,
        Name = "Umbral Soul",
        MinLevel = 35,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 2.5f,
        MpCost = 0
    };

    #endregion

    #region Thunder GCDs

    public static readonly ActionDefinition Thunder = new()
    {
        ActionId = 144,
        Name = "Thunder",
        MinLevel = 6,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 200,
        DamagePotency = 30,
        AppliedStatusId = StatusIds.Thunder,
        AppliedStatusDuration = 21f
    };

    public static readonly ActionDefinition Thunder3 = new()
    {
        ActionId = 153,
        Name = "Thunder III",
        MinLevel = 45,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 400,
        DamagePotency = 50,
        AppliedStatusId = StatusIds.Thunder3,
        AppliedStatusDuration = 27f
    };

    /// <summary>Replaces Thunder III.</summary>
    public static readonly ActionDefinition HighThunder = new()
    {
        ActionId = 36986,
        Name = "High Thunder",
        MinLevel = 92,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f, // instant with Thunderhead
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 150,
        AppliedStatusId = StatusIds.HighThunder,
        AppliedStatusDuration = 30f
    };

    public static readonly ActionDefinition Thunder2 = new()
    {
        ActionId = 7447,
        Name = "Thunder II",
        MinLevel = 26,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 400,
        DamagePotency = 30,
        AppliedStatusId = StatusIds.Thunder2,
        AppliedStatusDuration = 18f
    };

    public static readonly ActionDefinition Thunder4 = new()
    {
        ActionId = 7420,
        Name = "Thunder IV",
        MinLevel = 64,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 2.5f,
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 400,
        DamagePotency = 50,
        AppliedStatusId = StatusIds.Thunder4,
        AppliedStatusDuration = 18f
    };

    /// <summary>Replaces Thunder IV.</summary>
    public static readonly ActionDefinition HighThunder2 = new()
    {
        ActionId = 36987,
        Name = "High Thunder II",
        MinLevel = 92,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage | ActionEffectType.DoT,
        CastTime = 0f, // instant with Thunderhead
        RecastTime = 2.5f,
        Range = 25f,
        Radius = 5f,
        MpCost = 0,
        DamagePotency = 100,
        AppliedStatusId = StatusIds.HighThunder2,
        AppliedStatusDuration = 24f
    };

    #endregion

    #region Polyglot GCDs

    /// <summary>Consumes 1 Polyglot.</summary>
    public static readonly ActionDefinition Xenoglossy = new()
    {
        ActionId = 16507,
        Name = "Xenoglossy",
        MinLevel = 80,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 0,
        DamagePotency = 880
    };

    /// <summary>Consumes 1 Polyglot.</summary>
    public static readonly ActionDefinition Foul = new()
    {
        ActionId = 7422,
        Name = "Foul",
        MinLevel = 70,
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

    #region Special GCDs

    /// <summary>Refreshes the element timer.</summary>
    public static readonly ActionDefinition Paradox = new()
    {
        ActionId = 25797,
        Name = "Paradox",
        MinLevel = 90,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 2.5f, // instant in Umbral Ice
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 1600,
        DamagePotency = 520
    };

    /// <summary>Swaps Astral Fire and Umbral Ice.</summary>
    public static readonly ActionDefinition Transpose = new()
    {
        ActionId = 149,
        Name = "Transpose",
        MinLevel = 4,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 5f,
        MpCost = 0
    };

    /// <summary>Last-resort movement filler.</summary>
    public static readonly ActionDefinition Scathe = new()
    {
        ActionId = 156,
        Name = "Scathe",
        MinLevel = 15,
        Category = ActionCategory.GCD,
        TargetType = ActionTargetType.SingleEnemy,
        EffectTypes = ActionEffectType.Damage,
        CastTime = 0f,
        RecastTime = 2.5f,
        Range = 25f,
        MpCost = 800,
        DamagePotency = 100
    };

    #endregion

    #region oGCDs

    /// <summary>2 charges from level 86.</summary>
    public static readonly ActionDefinition Triplecast = new()
    {
        ActionId = 7421,
        Name = "Triplecast",
        MinLevel = 66,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 60f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Triplecast,
        AppliedStatusDuration = 15f
    };

    public static readonly ActionDefinition Manafont = new()
    {
        ActionId = 158,
        Name = "Manafont",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0
    };

    public static readonly ActionDefinition Amplifier = new()
    {
        ActionId = 25796,
        Name = "Amplifier",
        MinLevel = 86,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0
    };

    /// <summary>
    /// TargetArea in the game data, so dispatch it with a position (PushGroundTargetedOgcd). RecastTime is
    /// per charge, 2 charges; readiness comes from IsActionReady (current charges above 0).
    /// </summary>
    public static readonly ActionDefinition LeyLines = new()
    {
        ActionId = 3573,
        Name = "Ley Lines",
        MinLevel = 52,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        Radius = 3f,
        MpCost = 0,
        AppliedStatusId = StatusIds.LeyLines,
        AppliedStatusDuration = 20f
    };

    /// <summary>Teleports to the Ley Lines circle.</summary>
    public static readonly ActionDefinition BetweenTheLines = new()
    {
        ActionId = 7419,
        Name = "Between the Lines",
        MinLevel = 62,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 3f,
        MpCost = 0
    };

    /// <summary>Moves the existing Ley Lines circle to your feet without resetting its duration; only while Ley Lines is up.</summary>
    public static readonly ActionDefinition Retrace = new()
    {
        ActionId = 36988,
        Name = "Retrace",
        MinLevel = 96,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.GroundAoE,
        EffectTypes = ActionEffectType.None,
        CastTime = 0f,
        RecastTime = 40f,
        Radius = 3f,
        MpCost = 0
    };

    public static readonly ActionDefinition Manaward = new()
    {
        ActionId = 157,
        Name = "Manaward",
        MinLevel = 30,
        Category = ActionCategory.oGCD,
        TargetType = ActionTargetType.Self,
        EffectTypes = ActionEffectType.Buff,
        CastTime = 0f,
        RecastTime = 120f,
        MpCost = 0,
        AppliedStatusId = StatusIds.Manaward,
        AppliedStatusDuration = 20f
    };

    #endregion

    #region Status IDs

    public static class StatusIds
    {
        // Element state is on the gauge, not a status.
        public const uint AstralFire = 0;
        public const uint UmbralIce = 0;

        public const uint Firestarter = 165;   // instant Fire III
        public const uint Thunderhead = 3870;  // instant Thunder

        // Ley Lines (737) only means a circle exists; Circle of Power (738) means standing in it with the haste.
        public const uint LeyLines = 737;
        public const uint CircleOfPower = 738;
        public const uint Triplecast = 1211;
        public const uint Sharpcast = 867;     // removed in Dawntrail
        public const uint Manaward = 168;
        public const uint Swiftcast = 167;
        public const uint Surecast = 160;
        public const uint LucidDreaming = 1204;

        public const uint Thunder = 161;
        public const uint Thunder3 = 163;
        public const uint HighThunder = 3871;
        public const uint Thunder2 = 162;
        public const uint Thunder4 = 1210;
        public const uint HighThunder2 = 3872;

        public const uint Addle = 1203;
        public const uint Sleep = 3;
    }

    #endregion

    #region Lookup Helpers

    /// <summary>Highest level first, as are the other arrays here.</summary>
    public static readonly ActionDefinition[] ThunderSTGcds =
    {
        HighThunder, Thunder3, Thunder
    };

    public static readonly ActionDefinition[] ThunderAoeGcds =
    {
        HighThunder2, Thunder4, Thunder2
    };

    public static readonly ActionDefinition[] FireAoeGcds =
    {
        HighFire2, Fire2
    };

    public static readonly ActionDefinition[] IceAoeGcds =
    {
        HighBlizzard2, Freeze, Blizzard2
    };

    public static ActionDefinition GetFireSpell(byte level, bool inAstralFire, IActionService? actionService = null)
    {
        if (inAstralFire && ActionAvailability.MeetsLevelAndLearned(level, actionService, Fire4))
            return Fire4;

        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Fire3))
            return Fire3;

        return Fire;
    }

    public static ActionDefinition GetIceTransition(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Blizzard3, Blizzard);

    public static ActionDefinition GetFireTransition(byte level, IActionService? actionService = null)
        => ActionAvailability.Pick(level, actionService, Fire3, Fire);

    public static ActionDefinition GetThunderST(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, ThunderSTGcds, Thunder);

    public static ActionDefinition GetThunderAoe(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, ThunderAoeGcds, Thunder);

    public static ActionDefinition GetFireAoe(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, FireAoeGcds, Fire);

    public static ActionDefinition GetIceAoe(byte level, IActionService? actionService = null)
        => ActionAvailability.FirstAvailable(level, actionService, IceAoeGcds, Blizzard);

    public static ActionDefinition GetPolyglotSpender(byte level, bool useAoe, IActionService? actionService = null)
    {
        if (useAoe && ActionAvailability.MeetsLevelAndLearned(level, actionService, Foul))
            return Foul;
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Xenoglossy))
            return Xenoglossy;
        if (ActionAvailability.MeetsLevelAndLearned(level, actionService, Foul))
            return Foul;
        return Scathe; // no Polyglot exists before Foul
    }

    /// <summary>Xenoglossy, then Paradox in Umbral Ice III, then Scathe.</summary>
    public static ActionDefinition GetMovementFiller(byte level, bool hasPolyglot, bool inUmbralIce3, IActionService? actionService = null)
    {
        if (hasPolyglot && ActionAvailability.MeetsLevelAndLearned(level, actionService, Xenoglossy))
            return Xenoglossy;

        if (inUmbralIce3 && ActionAvailability.MeetsLevelAndLearned(level, actionService, Paradox))
            return Paradox;

        return Scathe;
    }

    #endregion
}

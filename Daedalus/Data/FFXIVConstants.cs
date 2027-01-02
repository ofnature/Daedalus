using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>FFXIV game mechanic constants.</summary>
public static class FFXIVConstants
{
    /// <summary>SubKind value for Trust NPC party members.</summary>
    public const int TrustNpcSubKind = 9;

    // The hostile flag is StatusFlags.Hostile; bit 128 is StatusFlags.IsCasting.

    /// <summary>Paladin/Gladiator ClassJob IDs.</summary>
    public const uint PaladinJobId = 19;
    public const uint GladiatorJobId = 1;

    /// <summary>Warrior/Marauder ClassJob IDs.</summary>
    public const uint WarriorJobId = 21;
    public const uint MarauderJobId = 3;

    public const uint DarkKnightJobId = 32;

    public const uint GunbreakerJobId = 37;

    /// <summary>Valid range of the healing formula's calibration factor.</summary>
    public const float MinCalibrationFactor = 0.8f;

    public const float MaxCalibrationFactor = 1.5f;

    /// <summary>The game's "no target" object ID.</summary>
    public const uint InvalidTargetId = 0xE0000000;

    /// <summary>HP percentage below which to consider applying Regen to tanks.</summary>
    public const float RegenHpThreshold = 0.90f;

    /// <summary>HP percentage below which to consider applying Regen to non-tanks.</summary>
    public const float RegenNonTankHpThreshold = 0.80f;

    /// <summary>Time remaining on DoT before refreshing (seconds).</summary>
    public const float DotRefreshThreshold = 3f;

    /// <summary>Time remaining on Regen before refreshing (seconds).</summary>
    public const float RegenRefreshThreshold = 3f;

    /// <summary>HP percentage for "injured" party member threshold.</summary>
    public const float InjuredHpThreshold = 0.95f;

    /// <summary>HP percentage for "critical" party member threshold (needs emergency healing).</summary>
    public const float CriticalHpThreshold = 0.40f;

    public const float WeaveWindowBuffer = 0.1f;

    /// <summary>
    /// Melee action range (3y) plus player hitbox (~0.5y); call sites add the enemy hitbox.
    /// </summary>
    public const float MeleeTargetingRange = 3.5f;

    /// <summary>Center-to-center range of most ranged physical actions.</summary>
    public const float RangedTargetingRange = 25f;

    /// <summary>Center-to-center range of most caster spells.</summary>
    public const float CasterTargetingRange = 25f;

    public const float CureIIIClusterRadius = 10f;

    /// <summary>PLD=19, WAR=21, DRK=32, GNB=37.</summary>
    public static readonly uint[] TankJobIds = [19, 21, 32, 37];

    /// <summary>
    /// Status IDs that leave the player alive but unable to act; ActionTracker counts that downtime as explained.
    /// </summary>
    public static readonly HashSet<uint> IncapacitationStatusIds = new()
    {
        18,    // Stun
        3,     // Sleep
        1,     // Petrification
        4,     // Bind (rooted; can still cast but movement-gated jobs lose uptime)
        149,   // Deep Freeze
        2656,  // Stun (boss-applied)
        // Transcendent does not lock actions; it is here because we hold actions through it on purpose.
        418,   // Transcendent
    };

    /// <summary>
    /// Transcendent (418): up to 10s of damage immunity after a raise that ends when the character acts. It does not
    /// prevent acting. Status 2648 shares the name but grants no immunity.
    /// </summary>
    public static readonly HashSet<uint> PostReviveInvulnerabilityStatusIds = new()
    {
        418,   // Transcendent
    };

    /// <summary>
    /// Status IDs that make an enemy immune to damage. Auto-targeting skips these; an explicit target or focus target
    /// is never filtered.
    /// </summary>
    public static readonly HashSet<uint> EnemyInvulnerabilityStatusIds = new()
    {
        151,   // Invincibility (legacy ARR)
        325,   // Invincibility (used across all content)
        394,   // Invincibility (variant)
        529,   // Invincibility (variant, various duties)
        656,   // Invincibility (trials, e.g. Thordan)
        671,   // Invincibility (variant, widely used)
        775,   // Invincibility (HW content)
        969,   // Invincibility (SB+ content)
        981,   // Invincibility (variant)
        1570,  // Invincibility (ShB content)
        1697,  // Invincibility (ShB/EW raids)
        1829,  // Invincibility (EW content)
        2882,  // Invincibility (EW/DT content)
    };

    /// <summary>
    /// Enemies (BNpcName) never to attack, though targetable: the Zu's eggs on the Crucible Third Board. Each one broken
    /// before it hatches buffs the Zu for good.
    /// </summary>
    public static readonly HashSet<uint> NeverAttackNameIds = new() { 14575, 14576 };

    /// <summary>
    /// The march-setup debuffs (Forward March 2161, About Face 2162, Left Face 2163, Right Face 2164) and Forced March
    /// (1257). Facing decides where the march walks the character, so nothing of ours may turn it meanwhile.
    /// </summary>
    public static readonly HashSet<uint> MarchFacingStatusIds = new() { 1257, 2161, 2162, 2163, 2164 };

    /// <summary>
    /// Involuntary movement: cast-time GCDs fail, so damage modules stand down. PvE fights reuse these PvP statuses.
    /// </summary>
    public static readonly HashSet<uint> ForcedMovementStatusIds = new()
    {
        1140,  // Forward March
        1141,  // Backward March
        1142,  // Leftward March
        1143,  // Rightward March
    };

    /// <summary>Pyretic and relatives: any action while these are up is lethal, so rotation and healing halt.</summary>
    public static readonly HashSet<uint> StandStillPunisherStatusIds = new()
    {
        960,   // Pyretic
        5191,  // Motion Tracker (The Clyteum, Eye of the Scorpion). The scanner beam's earlier punish comes
               // through Minerva's MustNotAct gate, which this list cannot see.
    };

    /// <summary>
    /// Player-started channels that any other action cancels; nothing fires until the buff drops.
    /// </summary>
    public static readonly HashSet<uint> PlayerIntentChannelStatusIds = new()
    {
        1175,  // Passage of Arms (PLD)
        1205,  // Flamethrower (MCH)
        1231,  // Meditate (SAM)
        849,   // Collective Unconscious channel (AST)
        1827,  // Improvisation (DNC)
    };

    /// <summary>
    /// Enemy gaze casts that require facing away; auto-face is suppressed while one is cast
    /// (Plugin.EnsureAutoFaceTarget).
    /// </summary>
    public static readonly HashSet<uint> GazeCastActionIds = new()
    {
    };
}

using System;
using Daedalus.Data;

namespace Daedalus.Config;

public sealed class TankConfig
{
    public TankConfig()
    {
        PaladinAoEMinTargetsOverride = 2;
        WarriorAoEMinTargetsOverride = 2;
    }

    public bool EnableMitigation { get; set; } = true;

    public bool EnableDamage { get; set; } = true;

    public bool AutoTankStance { get; set; } = true;

    /// <summary>Null detects MT or OT from who the enemy targets; true forces main tank, false off tank.</summary>
    public bool? IsMainTankOverride { get; set; } = null;

    public bool AutoProvoke { get; set; } = true;

    /// <summary>HP fraction at which mitigation cooldowns are used.</summary>
    private float _mitigationThreshold = 0.70f;
    public float MitigationThreshold
    {
        get => _mitigationThreshold;
        set => _mitigationThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>When false, major cooldowns are saved for tank busters.</summary>
    public bool UseRampartOnCooldown { get; set; } = false;

    /// <summary>Job gauge (Oath, Beast, etc.) needed for short cooldowns, 0 to 100.</summary>
    private int _sheltronMinGauge = 50;
    public int SheltronMinGauge
    {
        get => _sheltronMinGauge;
        set => _sheltronMinGauge = Math.Clamp(value, 0, 100);
    }

    public bool AutoShirk { get; set; } = false;

    /// <summary>Coordinated Provoke and Shirk swaps between two Daedalus tanks; both must enable it.</summary>
    public bool EnableTankSwap { get; set; } = false;

    /// <summary>Swaps when the main tank reaches <see cref="TankSwapStackCount"/> stacks of a debuff. Requires <see cref="EnableTankSwap"/>.</summary>
    public bool AutoTankSwap { get; set; } = false;

    private int _tankSwapStackCount = 2;
    public int TankSwapStackCount
    {
        get => _tankSwapStackCount;
        set => _tankSwapStackCount = Math.Clamp(value, 1, 8);
    }

    /// <summary>Uses a personal mitigation just before taking aggro in a coordinated swap.</summary>
    public bool PreSwapMitigation { get; set; } = true;

    /// <summary>Seconds after losing aggro before Provoke, so planned swaps are not provoked back.</summary>
    private float _provokeDelay = 1.0f;
    public float ProvokeDelay
    {
        get => _provokeDelay;
        set => _provokeDelay = Math.Clamp(value, 0f, 5f);
    }

    public bool EnableReprisal { get; set; } = true;

    public bool EnableInterject { get; set; } = true;

    public bool EnableLowBlow { get; set; } = true;

    public bool EnableArmsLength { get; set; } = true;

    public bool EnableAoEDamage { get; set; } = true;

    private int _aoEMinTargets = 3;
    public int AoEMinTargets
    {
        get => _aoEMinTargets;
        set => _aoEMinTargets = Math.Clamp(value, 2, 8);
    }

    /// <summary>Null uses <see cref="AoEMinTargets"/>; same for the other job overrides.</summary>
    private int? _paladinAoEMinTargetsOverride;
    public int? PaladinAoEMinTargetsOverride
    {
        get => _paladinAoEMinTargetsOverride;
        set => _paladinAoEMinTargetsOverride = value.HasValue ? Math.Clamp(value.Value, 2, 8) : null;
    }

    private int? _warriorAoEMinTargetsOverride;
    public int? WarriorAoEMinTargetsOverride
    {
        get => _warriorAoEMinTargetsOverride;
        set => _warriorAoEMinTargetsOverride = value.HasValue ? Math.Clamp(value.Value, 2, 8) : null;
    }

    private int? _darkKnightAoEMinTargetsOverride;
    public int? DarkKnightAoEMinTargetsOverride
    {
        get => _darkKnightAoEMinTargetsOverride;
        set => _darkKnightAoEMinTargetsOverride = value.HasValue ? Math.Clamp(value.Value, 2, 8) : null;
    }

    private int? _gunbreakerAoEMinTargetsOverride;
    public int? GunbreakerAoEMinTargetsOverride
    {
        get => _gunbreakerAoEMinTargetsOverride;
        set => _gunbreakerAoEMinTargetsOverride = value.HasValue ? Math.Clamp(value.Value, 2, 8) : null;
    }

    public int GetEffectiveAoEMinTargets(uint jobId) =>
        jobId switch
        {
            JobRegistry.Paladin or JobRegistry.Gladiator => PaladinAoEMinTargetsOverride ?? AoEMinTargets,
            JobRegistry.Warrior or JobRegistry.Marauder => WarriorAoEMinTargetsOverride ?? AoEMinTargets,
            JobRegistry.DarkKnight => DarkKnightAoEMinTargetsOverride ?? AoEMinTargets,
            JobRegistry.Gunbreaker => GunbreakerAoEMinTargetsOverride ?? AoEMinTargets,
            _ => AoEMinTargets,
        };

    #region Paladin

    public bool EnableFightOrFlight { get; set; } = true;

    public bool EnableRequiescat { get; set; } = true;

    public bool EnableCircleOfScorn { get; set; } = true;

    public bool EnableSpiritsWithin { get; set; } = true;

    public bool EnableIntervene { get; set; } = true;

    /// <summary>Skips refreshing DoTs on targets expected to die within <see cref="TimeToKillThresholdSeconds"/>.</summary>
    public bool EnableTimeToKillCheck { get; set; } = false;

    public float TimeToKillThresholdSeconds { get; set; } = 8f;

    public bool EnableSentinel { get; set; } = true;

    public bool EnableSheltron { get; set; } = true;

    /// <summary>Weaves Sheltron at <see cref="SheltronOvercapThreshold"/> Oath regardless of incoming damage. Oath regenerates about 50 per 20 s in combat.</summary>
    public bool SheltronOathOvercapDump { get; set; } = true;

    /// <summary>50 (Sheltron cost) to 100.</summary>
    private int _sheltronOvercapThreshold = 100;
    public int SheltronOvercapThreshold
    {
        get => _sheltronOvercapThreshold;
        set => _sheltronOvercapThreshold = Math.Clamp(value, 50, 100);
    }

    /// <summary>While moving in combat and not mid-combo, tags adds not yet on you with the ranged GCD.</summary>
    public bool TagAddsWhileMovingWithRangedAttack { get; set; } = true;

    /// <summary>
    /// Throws the ranged GCD, ahead of everything else, at an out-of-reach mob hitting a non-tank LAN
    /// roster toon; once per mob per 5 s (see <c>LooseEnemyPickup</c>). Needs the LAN coordinator, skipped
    /// while <see cref="IgnoreAddsWithCoTank"/> applies.
    /// </summary>
    public bool PickUpLooseEnemies { get; set; } = true;

    public bool EnableHallowedGround { get; set; } = true;

    public bool EnableBulwark { get; set; } = true;

    public bool EnableCover { get; set; } = true;

    public bool EnableDivineVeil { get; set; } = true;

    public bool EnableClemency { get; set; } = false;

    private float _clemencyThreshold = 0.30f;
    public float ClemencyThreshold
    {
        get => _clemencyThreshold;
        set => _clemencyThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Warrior

    public bool EnableInnerRelease { get; set; } = true;

    public bool EnableInfuriate { get; set; } = true;

    public bool EnablePrimalRend { get; set; } = true;

    /// <summary>When off the player presses Primal Rend (it dashes); Primal Ruination still fires on its own.</summary>
    public bool AutoPrimalRend { get; set; } = false;

    public bool EnablePrimalRuination { get; set; } = true;

    public bool EnablePrimalWrath { get; set; } = true;

    public bool EnableVengeance { get; set; } = true;

    /// <summary>Engaged enemy count at which Vengeance is used on cooldown, in addition to the HP and damage-rate gate.</summary>
    private int _vengeanceMinTargets = 3;
    public int VengeanceMinTargets
    {
        get => _vengeanceMinTargets;
        set => _vengeanceMinTargets = Math.Clamp(value, 2, 8);
    }

    public bool EnableBloodWhetting { get; set; } = true;

    /// <summary>
    /// HP fraction at or below which Bloodwhetting is used and woven ahead of damage oGCDs.
    /// Separate from <see cref="MitigationThreshold"/>; 1.0 uses it on cooldown.
    /// </summary>
    private float _bloodwhettingThreshold = 0.70f;
    public float BloodwhettingThreshold
    {
        get => _bloodwhettingThreshold;
        set => _bloodwhettingThreshold = Math.Clamp(value, 0f, 1f);
    }

    public bool EnableThrillOfBattle { get; set; } = true;

    public bool EnableShakeItOff { get; set; } = true;

    public bool EnableOrogeny { get; set; } = true;

    public bool EnableEquilibrium { get; set; } = true;

    public bool EnableOnslaught { get; set; } = true;

    /// <summary>Weaves Onslaught as damage during Inner Release or before overcapping charges, never while moving. When off it only closes gaps.</summary>
    public bool AutoOnslaught { get; set; } = true;

    /// <summary>Out of combat, pulls a hard-targeted enemy with Tomahawk.</summary>
    public bool EnablePrePullTomahawk { get; set; } = false;

    public bool EnableNascentFlash { get; set; } = true;

    public bool EnableHolmgang { get; set; } = true;

    /// <summary>Beast Gauge is spent before reaching this value.</summary>
    private int _beastGaugeCap = 90;
    public int BeastGaugeCap
    {
        get => _beastGaugeCap;
        set => _beastGaugeCap = Math.Clamp(value, 0, 100);
    }

    #endregion

    #region Dark Knight

    public bool EnableBloodWeapon { get; set; } = true;

    public bool EnableDelirium { get; set; } = true;

    public bool EnableShadowWall { get; set; } = true;

    public bool EnableDarkMind { get; set; } = true;

    public bool EnableOblation { get; set; } = true;

    public bool EnableSaltedEarth { get; set; } = true;

    /// <summary>1 uses Salted Earth on cooldown; higher values hold it for larger pulls.</summary>
    private int _saltedEarthMinTargets = 1;
    public int SaltedEarthMinTargets
    {
        get => _saltedEarthMinTargets;
        set => _saltedEarthMinTargets = Math.Clamp(value, 1, 8);
    }

    public bool EnableCarveAndSpit { get; set; } = true;

    public bool EnableShadowbringer { get; set; } = true;

    public bool EnableLivingShadow { get; set; } = true;

    public bool EnableAbyssalDrain { get; set; } = true;

    public bool EnableShadowstride { get; set; } = true;

    /// <summary>Weaves Shadowstride as damage in melee. When off it only closes gaps.</summary>
    public bool AutoShadowstride { get; set; } = false;

    public bool EnableLivingDead { get; set; } = true;

    public bool EnableDarkMissionary { get; set; } = true;

    public bool EnableTheBlackestNight { get; set; } = true;

    private float _tbnThreshold = 0.80f;
    public float TBNThreshold
    {
        get => _tbnThreshold;
        set => _tbnThreshold = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Uses The Blackest Night while taking damage so it breaks and grants Dark Arts (a free Edge or
    /// Flood). Only with MP to spare and no Dark Arts already banked.
    /// </summary>
    public bool TBNProactiveBanking { get; set; } = true;

    /// <summary>Blood Gauge is spent before reaching this value.</summary>
    private int _bloodGaugeCap = 90;
    public int BloodGaugeCap
    {
        get => _bloodGaugeCap;
        set => _bloodGaugeCap = Math.Clamp(value, 0, 100);
    }

    #endregion

    #region Gunbreaker

    public bool EnableNoMercy { get; set; } = true;

    public bool EnableBloodfest { get; set; } = true;

    public bool EnableCamouflage { get; set; } = true;

    public bool EnableNebula { get; set; } = true;

    /// <summary>
    /// Pull size at which Camouflage, Rampart and Nebula are used on cooldown, in addition to the HP
    /// and damage-rate gate. Uses the larger of engaged enemies and self-centred AoE count.
    /// </summary>
    private int _proactiveMitMinTargets = 3;
    public int ProactiveMitMinTargets
    {
        get => _proactiveMitMinTargets;
        set => _proactiveMitMinTargets = Math.Clamp(value, 2, 8);
    }

    public bool EnableAurora { get; set; } = true;

    public bool EnableBowShock { get; set; } = true;

    public bool EnableTrajectory { get; set; } = true;

    /// <summary>Jugular Rip, Abdomen Tear, Eye Gouge, Hypervelocity.</summary>
    public bool EnableContinuation { get; set; } = true;

    public bool EnableSuperbolide { get; set; } = true;

    public bool EnableHeartOfLight { get; set; } = true;

    public bool EnableHeartOfCorundum { get; set; } = true;

    private float _heartOfCorundumThreshold = 0.80f;
    public float HeartOfCorundumThreshold
    {
        get => _heartOfCorundumThreshold;
        set => _heartOfCorundumThreshold = Math.Clamp(value, 0f, 1f);
    }

    #endregion

    #region Shared tank behavior

    /// <summary>Pulls an out-of-melee target with the ranged GCD instead of dashing in; the gap closer still weaves as damage in melee.</summary>
    public bool PullRangedMobsWithRangedAttack { get; set; } = false;

    /// <summary>While running between packs, fires the ranged GCD at in-combat chasers only, so nothing new is pulled.</summary>
    public bool TransitRangedFiller { get; set; } = true;

    /// <summary>
    /// Below level 15, where the tank ranged GCDs unlock, walks into melee when the target is out of
    /// reach. Goes through the movement arbiter.
    /// </summary>
    public bool WalkToTargetWithoutRangedTool { get; set; } = true;

    /// <summary>
    /// Does not dash after a mob that left for another player; Provoke and the ranged GCD reclaim it.
    /// The first dash onto an unaggroed pull is unaffected.
    /// </summary>
    public bool SuppressGapCloserOnLostMob { get; set; } = true;

    /// <summary>With a co-tank in the party, stays on the hard target instead of picking up adds. Provoke and swaps are unaffected.</summary>
    public bool IgnoreAddsWithCoTank { get; set; } = false;

    #endregion

    /// <summary>Staggers major mitigations between Daedalus tanks across a tankbuster sequence.</summary>
    public bool EnableDefensiveCoordination { get; set; } = true;

    /// <summary>Seconds to hold a defensive after another tank used one.</summary>
    private float _defensiveStaggerWindowSeconds = 3.0f;
    public float DefensiveStaggerWindowSeconds
    {
        get => _defensiveStaggerWindowSeconds;
        set => _defensiveStaggerWindowSeconds = Math.Clamp(value, 1f, 10f);
    }

    /// <summary>Keeps Daedalus tanks from using invulnerabilities at the same time.</summary>
    public bool EnableInvulnerabilityCoordination { get; set; } = true;

    /// <summary>Seconds to hold an invulnerability after another tank used one.</summary>
    private float _invulnerabilityStaggerWindowSeconds = 5.0f;
    public float InvulnerabilityStaggerWindowSeconds
    {
        get => _invulnerabilityStaggerWindowSeconds;
        set => _invulnerabilityStaggerWindowSeconds = Math.Clamp(value, 1f, 10f);
    }
}

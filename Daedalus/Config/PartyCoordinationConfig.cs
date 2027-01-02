using System;
using Daedalus.Ipc;

namespace Daedalus.Config;

/// <summary>Coordination between Daedalus instances over IPC and LAN: heal overlap, cooldowns, raises and more.</summary>
public sealed class PartyCoordinationConfig
{
    public bool EnablePartyCoordination { get; set; } = false;


    /// <summary>
    /// Cross-machine coordination by UDP broadcast. Same-machine toons keep using Dalamud IPC and the
    /// CoordinationBus deduplicates. Needs a firewall rule for the port on both machines.
    /// </summary>
    public bool LanCoordinatorEnabled { get; set; } = false;

    /// <summary>UDP broadcast port; must match on every machine.</summary>
    private int _lanPort = 47200;
    public int LanPort
    {
        get => _lanPort;
        set => _lanPort = Math.Clamp(value, 1024, 65535);
    }

    /// <summary>
    /// Machine id for IPC/LAN dedup: same-machine mirrored LAN traffic is dropped because Dalamud IPC already
    /// delivered it.
    /// </summary>
    public string LanMachineId { get; set; } = "";

    public string GetOrCreateMachineId()
    {
        // One id per machine (hostname), never per game instance, so toons on one PC share it.
        var machine = Environment.MachineName;
        if (LanMachineId != machine)
            LanMachineId = machine;
        return LanMachineId;
    }


    /// <summary>Replace character names with session-consistent mythological aliases (display only).</summary>
    public bool LanScrambleNames { get; set; } = false;

    public bool LanShowHpBars { get; set; } = true;

    /// <summary>Show only remote machines.</summary>
    public bool LanShowRemoteOnly { get; set; } = false;

    /// <summary>One line per toon, no HP bars.</summary>
    public bool LanCompactMode { get; set; } = false;

    private int _heartbeatIntervalMs = 1000;
    public int HeartbeatIntervalMs
    {
        get => _heartbeatIntervalMs;
        set => _heartbeatIntervalMs = Math.Clamp(value, 500, 5000);
    }

    /// <summary>An instance with no heartbeat for this many milliseconds is removed; keep it at least 2x the heartbeat.</summary>
    private int _instanceTimeoutMs = 5000;
    public int InstanceTimeoutMs
    {
        get => _instanceTimeoutMs;
        set => _instanceTimeoutMs = Math.Clamp(value, 2000, 15000);
    }

    /// <summary>Milliseconds a heal reservation lasts; should cover cast and travel time.</summary>
    private int _healReservationExpiryMs = 3000;
    public int HealReservationExpiryMs
    {
        get => _healReservationExpiryMs;
        set => _healReservationExpiryMs = Math.Clamp(value, 1000, 5000);
    }

    /// <summary>Broadcast major cooldowns (Temperance, Liturgy of the Bell, etc.) to other instances.</summary>
    public bool BroadcastMajorCooldowns { get; set; } = true;

    /// <summary>Check defensive cooldowns against remote instances so party mitigations do not stack.</summary>
    public bool EnableCooldownCoordination { get; set; } = true;

    /// <summary>Stop several healers casting AoE heals at the same time.</summary>
    public bool EnableAoEHealCoordination { get; set; } = true;

    /// <summary>Milliseconds an AoE heal reservation lasts; should cover cast and application time.</summary>
    private int _aoEHealReservationExpiryMs = 2500;
    public int AoEHealReservationExpiryMs
    {
        get => _aoEHealReservationExpiryMs;
        set => _aoEHealReservationExpiryMs = Math.Clamp(value, 1500, 5000);
    }

    /// <summary>Seconds after another instance's party mitigation during which ours is skipped.</summary>
    private float _cooldownOverlapWindowSeconds = 3.0f;
    public float CooldownOverlapWindowSeconds
    {
        get => _cooldownOverlapWindowSeconds;
        set => _cooldownOverlapWindowSeconds = Math.Clamp(value, 1.0f, 10.0f);
    }

    /// <summary>Log when actions are skipped for remote cooldown use.</summary>
    public bool LogCooldownCoordination { get; set; } = false;

    public bool LogCoordinationEvents { get; set; } = false;

    #region Raid Buff Coordination

    /// <summary>
    /// Synchronise DPS raid buffs (Battle Litany, Battle Voice, Radiant Finale) across instances. Defensive
    /// mitigations are staggered instead.
    /// </summary>
    public bool EnableRaidBuffCoordination { get; set; } = true;

    /// <summary>Seconds within which another instance's upcoming raid buff counts as aligned.</summary>
    private float _raidBuffAlignmentWindowSeconds = 3.0f;
    public float RaidBuffAlignmentWindowSeconds
    {
        get => _raidBuffAlignmentWindowSeconds;
        set => _raidBuffAlignmentWindowSeconds = Math.Clamp(value, 1.0f, 10.0f);
    }

    /// <summary>Desync in seconds (after a death, say) beyond which buffs are used independently until they realign.</summary>
    private float _maxBuffDesyncSeconds = 30.0f;
    public float MaxBuffDesyncSeconds
    {
        get => _maxBuffDesyncSeconds;
        set => _maxBuffDesyncSeconds = Math.Clamp(value, 10.0f, 60.0f);
    }

    /// <summary>Log when buffs are aligned, delayed or used independently.</summary>
    public bool LogRaidBuffCoordination { get; set; } = false;

    #endregion

    #region Healer Burst Awareness

    /// <summary>Let healers time HoTs, shields and mitigation around DPS burst windows.</summary>
    public bool EnableHealerBurstAwareness { get; set; } = true;

    /// <summary>Seconds ahead within which a DPS burst counts as imminent.</summary>
    private float _burstImminentWindowSeconds = 5.0f;
    public float BurstImminentWindowSeconds
    {
        get => _burstImminentWindowSeconds;
        set => _burstImminentWindowSeconds = Math.Clamp(value, 2.0f, 10.0f);
    }

    /// <summary>Deploy Asylum, Kerachole and the like before an imminent burst.</summary>
    public bool PreferShieldsBeforeBurst { get; set; } = false;

    /// <summary>
    /// Delay major party mitigations (Temperance, Expedient, etc.) during burst windows unless party HP reaches
    /// emergency levels.
    /// </summary>
    public bool DelayMitigationsDuringBurst { get; set; } = false;

    #endregion

    /// <summary>Estimated heals below this amount broadcast no intent. 0 = broadcast all.</summary>
    private int _minHealAmountToBroadcast = 1000;
    public int MinHealAmountToBroadcast
    {
        get => _minHealAmountToBroadcast;
        set => _minHealAmountToBroadcast = Math.Clamp(value, 0, 10000);
    }

    #region Resurrection Coordination

    /// <summary>Stop several instances raising the same dead member.</summary>
    public bool EnableRaiseCoordination { get; set; } = true;

    /// <summary>Milliseconds a raise reservation lasts on top of the cast time; covers network delay.</summary>
    private int _raiseReservationExpiryMs = 10000;
    public int RaiseReservationExpiryMs
    {
        get => _raiseReservationExpiryMs;
        set => _raiseReservationExpiryMs = Math.Clamp(value, 5000, 15000);
    }

    #endregion

    #region Cleanse Coordination

    /// <summary>Stop several instances cleansing the same debuff on the same target.</summary>
    public bool EnableCleanseCoordination { get; set; } = true;

    /// <summary>Milliseconds a cleanse reservation lasts; short, as Esuna is instant.</summary>
    private int _cleanseReservationExpiryMs = 2000;
    public int CleanseReservationExpiryMs
    {
        get => _cleanseReservationExpiryMs;
        set => _cleanseReservationExpiryMs = Math.Clamp(value, 1000, 5000);
    }

    #endregion

    #region Interrupt Coordination

    /// <summary>Stop several instances interrupting the same cast (Interject, Head Graze, Low Blow).</summary>
    public bool EnableInterruptCoordination { get; set; } = true;

    /// <summary>Milliseconds an interrupt reservation lasts.</summary>
    private int _interruptReservationExpiryMs = 3000;
    public int InterruptReservationExpiryMs
    {
        get => _interruptReservationExpiryMs;
        set => _interruptReservationExpiryMs = Math.Clamp(value, 1000, 5000);
    }

    #endregion

    #region Phantom Action Coordination

    /// <summary>
    /// Stop several toons firing the same phantom action at one target, chiefly Occult Missile (35% chance for 75%
    /// of current HP, 30s recast) from four Phantom Blue Mages on the same frame.
    /// </summary>
    public bool EnablePhantomActionCoordination { get; set; } = true;

    /// <summary>
    /// Milliseconds a phantom-action reservation holds off the other toons. Kept short: it only breaks up a
    /// simultaneous volley, and Missile misses about two thirds of the time, so the normal damage gates take over.
    /// </summary>
    private int _phantomActionReservationExpiryMs = 3000;
    public int PhantomActionReservationExpiryMs
    {
        get => _phantomActionReservationExpiryMs;
        set => _phantomActionReservationExpiryMs = Math.Clamp(value, 1000, 5000);
    }

    #endregion

    #region Tank Swap Coordination

    /// <summary>Coordinate Provoke and Shirk between tanks for synchronised swaps.</summary>
    public bool EnableTankSwapCoordination { get; set; } = true;

    /// <summary>Milliseconds a tank swap reservation lasts before the tank acts alone.</summary>
    private int _tankSwapReservationExpiryMs = 5000;
    public int TankSwapReservationExpiryMs
    {
        get => _tankSwapReservationExpiryMs;
        set => _tankSwapReservationExpiryMs = Math.Clamp(value, 3000, 10000);
    }

    /// <summary>Seconds to wait for the co-tank to confirm before swapping alone.</summary>
    private float _tankSwapConfirmationTimeoutSeconds = 1.5f;
    public float TankSwapConfirmationTimeoutSeconds
    {
        get => _tankSwapConfirmationTimeoutSeconds;
        set => _tankSwapConfirmationTimeoutSeconds = Math.Clamp(value, 0.5f, 3.0f);
    }

    #endregion

    #region Multi-Healer Optimization

    /// <summary>Broadcast healer resources (Lily, Aetherflow, etc.) to other instances.</summary>
    public bool EnableHealerGaugeSharing { get; set; } = true;

    /// <summary>Healers declare primary or secondary roles and adjust thresholds.</summary>
    public bool EnableHealerRoleCoordination { get; set; } = true;

    /// <summary>Auto picks by job priority (WHM, AST, SCH, SGE). Primary leads healing; Secondary assists and deals more damage.</summary>
    public HealerRole PreferredHealerRole { get; set; } = HealerRole.Auto;

    /// <summary>
    /// This toon's tank swap role. Auto follows the LAN window's off-tank picker, then live aggro. Any other value
    /// overrides the picker for this toon.
    /// </summary>
    public TankRolePreference PreferredTankRole { get; set; } = TankRolePreference.Auto;

    /// <summary>
    /// Accept party invites from toons in the LAN roster by answering the confirm dialog. Only while solo and only
    /// for exact roster names.
    /// </summary>
    public bool AutoAcceptRosterInvites { get; set; } = false;

    /// <summary>Secondary healers only heal targets below this HP fraction.</summary>
    private float _secondaryHealAssistThreshold = 0.50f;
    public float SecondaryHealAssistThreshold
    {
        get => _secondaryHealAssistThreshold;
        set => _secondaryHealAssistThreshold = Math.Clamp(value, 0.30f, 0.80f);
    }

    /// <summary>Stop ground effects (Asylum, Sacred Soil, Earthly Star, Kerachole) overlapping.</summary>
    public bool EnableGroundEffectCoordination { get; set; } = true;

    /// <summary>Overlap fraction at which a ground effect is skipped: 0.5 = half overlap, 1.0 = same spot only.</summary>
    private float _groundEffectOverlapThreshold = 0.5f;
    public float GroundEffectOverlapThreshold
    {
        get => _groundEffectOverlapThreshold;
        set => _groundEffectOverlapThreshold = Math.Clamp(value, 0.3f, 1.0f);
    }

    #endregion
}

/// <summary>Per-toon tank swap role, the tank counterpart of <see cref="Ipc.HealerRole"/>.</summary>
public enum TankRolePreference
{
    /// <summary>Follow the LAN window's off-tank picker, then live aggro.</summary>
    Auto = 0,

    /// <summary>Never moved off the boss by coordinated swaps; owns emergency Provoke.</summary>
    MainTank = 1,

    /// <summary>Takes aggro only through the swap handshake, never by reactive Provoke.</summary>
    OffTank = 2,
}

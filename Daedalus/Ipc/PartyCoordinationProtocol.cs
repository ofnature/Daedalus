using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Daedalus.Ipc;

/// <summary>Sent as an integer: never renumber.</summary>
public enum PartyMessageType
{
    Heartbeat = 0,

    HealIntent = 1,

    HealLanded = 2,

    CooldownUsed = 3,

    AoEHealIntent = 4,

    RaidBuffIntent = 5,

    BurstWindowStart = 6,

    GaugeState = 7,

    RoleDeclaration = 8,

    GroundEffectPlaced = 9,

    RaiseIntent = 10,

    CleanseIntent = 11,

    InterruptIntent = 12,

    TankSwapIntent = 13,

    PhantomActionIntent = 14,
}

public abstract class PartyMessage
{
    /// <summary>Increment on an incompatible schema change; other versions are rejected.</summary>
    public const int CurrentProtocolVersion = 1;

    public static Action<int, int>? OnVersionMismatch;

    [JsonPropertyName("id")]
    public Guid InstanceId { get; set; }

    /// <summary>Unix time in milliseconds, UTC.</summary>
    [JsonPropertyName("ts")]
    public long Timestamp { get; set; }

    [JsonPropertyName("type")]
    public PartyMessageType MessageType { get; set; }

    [JsonPropertyName("ver")]
    public int ProtocolVersion { get; set; }

    protected PartyMessage(PartyMessageType type)
    {
        InstanceId = Guid.Empty;
        Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        MessageType = type;
        ProtocolVersion = CurrentProtocolVersion;
    }

    public string ToJson()
    {
        return JsonSerializer.Serialize(this, GetType(), PartyMessageJsonContext.Options);
    }

    /// <summary>Null on a parse failure, an unknown type or another protocol version.</summary>
    public static PartyMessage? FromJson(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("type", out var typeElement))
                return null;

            if (!doc.RootElement.TryGetProperty("ver", out var verElement) ||
                verElement.GetInt32() != CurrentProtocolVersion)
            {
                var remoteVersion = doc.RootElement.TryGetProperty("ver", out var v) ? v.GetInt32() : -1;
                OnVersionMismatch?.Invoke(remoteVersion, CurrentProtocolVersion);
                return null;
            }

            var type = (PartyMessageType)typeElement.GetInt32();
            return type switch
            {
                PartyMessageType.Heartbeat => JsonSerializer.Deserialize<HeartbeatMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.HealIntent => JsonSerializer.Deserialize<HealIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.HealLanded => JsonSerializer.Deserialize<HealLandedMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.CooldownUsed => JsonSerializer.Deserialize<CooldownUsedMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.AoEHealIntent => JsonSerializer.Deserialize<AoEHealIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.RaidBuffIntent => JsonSerializer.Deserialize<RaidBuffIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.BurstWindowStart => JsonSerializer.Deserialize<BurstWindowStartMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.GaugeState => JsonSerializer.Deserialize<GaugeStateMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.RoleDeclaration => JsonSerializer.Deserialize<RoleDeclarationMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.GroundEffectPlaced => JsonSerializer.Deserialize<GroundEffectPlacedMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.RaiseIntent => JsonSerializer.Deserialize<RaiseIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.CleanseIntent => JsonSerializer.Deserialize<CleanseIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.InterruptIntent => JsonSerializer.Deserialize<InterruptIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.TankSwapIntent => JsonSerializer.Deserialize<TankSwapIntentMessage>(json, PartyMessageJsonContext.Options),
                PartyMessageType.PhantomActionIntent => JsonSerializer.Deserialize<PhantomActionIntentMessage>(json, PartyMessageJsonContext.Options),
                _ => null,
            };
        }
        catch
        {
            return null;
        }
    }
}

public sealed class HeartbeatMessage : PartyMessage
{
    [JsonPropertyName("job")]
    public uint JobId { get; set; }

    [JsonPropertyName("eid")]
    public uint PlayerEntityId { get; set; }

    [JsonPropertyName("on")]
    public bool IsEnabled { get; set; }

    public HeartbeatMessage() : base(PartyMessageType.Heartbeat) { }

    public HeartbeatMessage(Guid instanceId, uint jobId, uint playerEntityId, bool isEnabled)
        : base(PartyMessageType.Heartbeat)
    {
        InstanceId = instanceId;
        JobId = jobId;
        PlayerEntityId = playerEntityId;
        IsEnabled = isEnabled;
    }
}

public sealed class HealIntentMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    /// <summary>Estimated heal amount (before crit/DH variance).</summary>
    [JsonPropertyName("amt")]
    public int EstimatedHealAmount { get; set; }

    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    /// <summary>Cast time in milliseconds (0 for instant).</summary>
    [JsonPropertyName("cast")]
    public int CastTimeMs { get; set; }

    public HealIntentMessage() : base(PartyMessageType.HealIntent) { }

    public HealIntentMessage(Guid instanceId, uint targetEntityId, int estimatedHealAmount, uint actionId, int castTimeMs)
        : base(PartyMessageType.HealIntent)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        EstimatedHealAmount = estimatedHealAmount;
        ActionId = actionId;
        CastTimeMs = castTimeMs;
    }
}

public sealed class HealLandedMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    [JsonPropertyName("amt")]
    public int ActualHealAmount { get; set; }

    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    public HealLandedMessage() : base(PartyMessageType.HealLanded) { }

    public HealLandedMessage(Guid instanceId, uint targetEntityId, int actualHealAmount, uint actionId)
        : base(PartyMessageType.HealLanded)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        ActualHealAmount = actualHealAmount;
        ActionId = actionId;
    }
}

public sealed class CooldownUsedMessage : PartyMessage
{
    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    /// <summary>Recast time in milliseconds until the cooldown is available again.</summary>
    [JsonPropertyName("cd")]
    public int RecastTimeMs { get; set; }

    public CooldownUsedMessage() : base(PartyMessageType.CooldownUsed) { }

    public CooldownUsedMessage(Guid instanceId, uint actionId, int recastTimeMs)
        : base(PartyMessageType.CooldownUsed)
    {
        InstanceId = instanceId;
        ActionId = actionId;
        RecastTimeMs = recastTimeMs;
    }
}

public sealed class AoEHealIntentMessage : PartyMessage
{
    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    [JsonPropertyName("pot")]
    public int HealPotency { get; set; }

    /// <summary>Cast time in milliseconds (0 for instant).</summary>
    [JsonPropertyName("cast")]
    public int CastTimeMs { get; set; }

    public AoEHealIntentMessage() : base(PartyMessageType.AoEHealIntent) { }

    public AoEHealIntentMessage(Guid instanceId, uint actionId, int healPotency, int castTimeMs)
        : base(PartyMessageType.AoEHealIntent)
    {
        InstanceId = instanceId;
        ActionId = actionId;
        HealPotency = healPotency;
        CastTimeMs = castTimeMs;
    }
}

internal static class PartyMessageJsonContext
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };
}

public sealed class HealReservation
{
    public Guid InstanceId { get; init; }

    public uint TargetEntityId { get; init; }

    public int EstimatedHealAmount { get; init; }

    public uint ActionId { get; init; }

    public DateTime ReservedAt { get; init; }

    public DateTime ExpectedLandingTime { get; init; }
}

public sealed class RemoteDaedalusInstance
{
    public Guid InstanceId { get; init; }

    public uint JobId { get; set; }

    public uint PlayerEntityId { get; set; }

    public bool IsEnabled { get; set; }

    public DateTime LastHeartbeat { get; set; }
}

public sealed class RemoteCooldownInfo
{
    public Guid InstanceId { get; init; }

    public uint ActionId { get; init; }

    /// <summary>When the cooldown was used (UTC).</summary>
    public DateTime UsedAt { get; init; }

    /// <summary>Recast time in milliseconds.</summary>
    public int RecastTimeMs { get; init; }

    public float RemainingSeconds
    {
        get
        {
            var elapsed = (float)(DateTime.UtcNow - UsedAt).TotalSeconds;
            var total = RecastTimeMs / 1000f;
            return Math.Max(0, total - elapsed);
        }
    }

    public bool IsOnCooldown => RemainingSeconds > 0;

    public float SecondsSinceUsed => (float)(DateTime.UtcNow - UsedAt).TotalSeconds;
}

public sealed class AoEHealReservation
{
    public Guid InstanceId { get; init; }

    public uint ActionId { get; init; }

    public int HealPotency { get; init; }

    public DateTime ReservedAt { get; init; }

    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;
}

public sealed class RaidBuffIntentMessage : PartyMessage
{
    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    /// <summary>Seconds until activation; 0 means now.</summary>
    [JsonPropertyName("delay")]
    public float SecondsUntilActivation { get; set; }

    /// <summary>Duration of the buff in seconds.</summary>
    [JsonPropertyName("dur")]
    public float BuffDuration { get; set; }

    public RaidBuffIntentMessage() : base(PartyMessageType.RaidBuffIntent) { }

    public RaidBuffIntentMessage(Guid instanceId, uint actionId, float secondsUntilActivation, float buffDuration)
        : base(PartyMessageType.RaidBuffIntent)
    {
        InstanceId = instanceId;
        ActionId = actionId;
        SecondsUntilActivation = secondsUntilActivation;
        BuffDuration = buffDuration;
    }
}

/// <summary>Sent when a raid buff actually goes off.</summary>
public sealed class BurstWindowStartMessage : PartyMessage
{
    [JsonPropertyName("act")]
    public uint TriggerActionId { get; set; }

    /// <summary>Duration of the burst window in seconds.</summary>
    [JsonPropertyName("dur")]
    public float WindowDuration { get; set; }

    /// <summary>A 2-minute burst; minor bursts are 60s buffs like Lance Charge.</summary>
    [JsonPropertyName("major")]
    public bool IsMajorBurst { get; set; }

    public BurstWindowStartMessage() : base(PartyMessageType.BurstWindowStart) { }

    public BurstWindowStartMessage(Guid instanceId, uint triggerActionId, float windowDuration, bool isMajorBurst)
        : base(PartyMessageType.BurstWindowStart)
    {
        InstanceId = instanceId;
        TriggerActionId = triggerActionId;
        WindowDuration = windowDuration;
        IsMajorBurst = isMajorBurst;
    }
}

public readonly struct BurstWindowState
{
    public bool IsActive { get; init; }

    /// <summary>Whether a burst is imminent (intent announced but not yet active).</summary>
    public bool IsImminent { get; init; }

    /// <summary>Seconds until the next burst window starts. 0 if active, -1 if unknown.</summary>
    public float SecondsUntilBurst { get; init; }

    /// <summary>Seconds remaining in the current burst window. 0 if not in burst.</summary>
    public float SecondsRemaining { get; init; }

    public int PendingBurstCount { get; init; }

    public bool HasBurstInfo { get; init; }

    public static BurstWindowState NoInfo => new()
    {
        IsActive = false,
        IsImminent = false,
        SecondsUntilBurst = -1f,
        SecondsRemaining = 0f,
        PendingBurstCount = 0,
        HasBurstInfo = false
    };
}

public sealed class RemoteRaidBuffState
{
    public Guid InstanceId { get; init; }

    public uint ActionId { get; init; }

    /// <summary>When the intent was announced (UTC).</summary>
    public DateTime IntentAnnouncedAt { get; init; }

    public float PlannedDelaySeconds { get; init; }

    /// <summary>When the buff was actually activated (UTC). Null if only intent was announced.</summary>
    public DateTime? ActivatedAt { get; set; }

    /// <summary>Duration of the buff in seconds.</summary>
    public float BuffDuration { get; init; }

    /// <summary>Recast time in milliseconds.</summary>
    public int RecastTimeMs { get; init; }

    public bool IsIntentOnly => ActivatedAt == null;

    public bool IsBuffActive
    {
        get
        {
            if (ActivatedAt == null)
                return false;

            var elapsed = (DateTime.UtcNow - ActivatedAt.Value).TotalSeconds;
            return elapsed < BuffDuration;
        }
    }

    public float BuffRemainingSeconds
    {
        get
        {
            if (ActivatedAt == null)
                return 0;

            var elapsed = (float)(DateTime.UtcNow - ActivatedAt.Value).TotalSeconds;
            return Math.Max(0, BuffDuration - elapsed);
        }
    }

    /// <summary>From activation, or from the planned activation while only intended.</summary>
    public float CooldownRemainingSeconds
    {
        get
        {
            var baseTime = ActivatedAt ?? IntentAnnouncedAt.AddSeconds(PlannedDelaySeconds);
            var elapsed = (float)(DateTime.UtcNow - baseTime).TotalSeconds;
            var total = RecastTimeMs / 1000f;
            return Math.Max(0, total - elapsed);
        }
    }

    /// <summary>An intent lapses 5 seconds after its planned activation.</summary>
    public bool IsIntentExpired
    {
        get
        {
            if (!IsIntentOnly)
                return false;

            var expectedActivation = IntentAnnouncedAt.AddSeconds(PlannedDelaySeconds);
            return DateTime.UtcNow > expectedActivation.AddSeconds(5);
        }
    }
}

public enum HealerRole
{
    /// <summary>Auto-detect based on job priority.</summary>
    Auto = 0,

    /// <summary>Leads the healing, with higher thresholds.</summary>
    Primary = 1,

    /// <summary>Assists, with lower thresholds and more DPS.</summary>
    Secondary = 2,
}

public sealed class GaugeStateMessage : PartyMessage
{
    [JsonPropertyName("job")]
    public uint JobId { get; set; }

    /// <summary>Primary resource count (Lily for WHM, Aetherflow for SCH, etc.).</summary>
    [JsonPropertyName("r1")]
    public int PrimaryResource { get; set; }

    /// <summary>Secondary resource count (Blood Lily progress for WHM, Fairy Gauge for SCH, etc.).</summary>
    [JsonPropertyName("r2")]
    public int SecondaryResource { get; set; }

    /// <summary>Tertiary resource count (cards in hand for AST, Addersting for SGE, etc.).</summary>
    [JsonPropertyName("r3")]
    public int TertiaryResource { get; set; }

    public GaugeStateMessage() : base(PartyMessageType.GaugeState) { }

    public GaugeStateMessage(Guid instanceId, uint jobId, int primary, int secondary, int tertiary)
        : base(PartyMessageType.GaugeState)
    {
        InstanceId = instanceId;
        JobId = jobId;
        PrimaryResource = primary;
        SecondaryResource = secondary;
        TertiaryResource = tertiary;
    }
}

public sealed class RoleDeclarationMessage : PartyMessage
{
    [JsonPropertyName("job")]
    public uint JobId { get; set; }

    [JsonPropertyName("role")]
    public HealerRole Role { get; set; }

    /// <summary>Lower value wins auto-detection.</summary>
    [JsonPropertyName("pri")]
    public int JobPriority { get; set; }

    public RoleDeclarationMessage() : base(PartyMessageType.RoleDeclaration) { }

    public RoleDeclarationMessage(Guid instanceId, uint jobId, HealerRole role, int jobPriority)
        : base(PartyMessageType.RoleDeclaration)
    {
        InstanceId = instanceId;
        JobId = jobId;
        Role = role;
        JobPriority = jobPriority;
    }
}

public sealed class GroundEffectPlacedMessage : PartyMessage
{
    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    [JsonPropertyName("x")]
    public float PositionX { get; set; }

    [JsonPropertyName("y")]
    public float PositionY { get; set; }

    [JsonPropertyName("z")]
    public float PositionZ { get; set; }

    /// <summary>Radius of the ground effect in yalms.</summary>
    [JsonPropertyName("rad")]
    public float Radius { get; set; }

    /// <summary>Duration of the effect in seconds.</summary>
    [JsonPropertyName("dur")]
    public float Duration { get; set; }

    public GroundEffectPlacedMessage() : base(PartyMessageType.GroundEffectPlaced) { }

    public GroundEffectPlacedMessage(Guid instanceId, uint actionId, float x, float y, float z, float radius, float duration)
        : base(PartyMessageType.GroundEffectPlaced)
    {
        InstanceId = instanceId;
        ActionId = actionId;
        PositionX = x;
        PositionY = y;
        PositionZ = z;
        Radius = radius;
        Duration = duration;
    }
}

public sealed class RemoteHealerGaugeState
{
    public Guid InstanceId { get; init; }

    public uint JobId { get; init; }

    public int PrimaryResource { get; set; }

    public int SecondaryResource { get; set; }

    public int TertiaryResource { get; set; }

    public DateTime LastUpdate { get; set; }
}

public sealed class RemoteHealerRole
{
    public Guid InstanceId { get; init; }

    public uint JobId { get; init; }

    public HealerRole Role { get; set; }

    public int JobPriority { get; set; }

    public DateTime LastUpdate { get; set; }
}

public sealed class RemoteGroundEffect
{
    public Guid InstanceId { get; init; }

    public uint ActionId { get; init; }

    public System.Numerics.Vector3 Position { get; init; }

    /// <summary>Radius of the effect in yalms.</summary>
    public float Radius { get; init; }

    public DateTime PlacedAt { get; init; }

    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    public float RemainingSeconds => Math.Max(0, (float)(ExpiresAt - DateTime.UtcNow).TotalSeconds);
}

public sealed class RaiseIntentMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    /// <summary>Cast time in milliseconds (0 for Swiftcast raise).</summary>
    [JsonPropertyName("cast")]
    public int CastTimeMs { get; set; }

    /// <summary>Whether this raise is using Swiftcast (takes priority over hardcast).</summary>
    [JsonPropertyName("swift")]
    public bool UsingSwiftcast { get; set; }

    public RaiseIntentMessage() : base(PartyMessageType.RaiseIntent) { }

    public RaiseIntentMessage(Guid instanceId, uint targetEntityId, uint actionId, int castTimeMs, bool usingSwiftcast)
        : base(PartyMessageType.RaiseIntent)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        ActionId = actionId;
        CastTimeMs = castTimeMs;
        UsingSwiftcast = usingSwiftcast;
    }
}

public sealed class RaiseReservation
{
    public Guid InstanceId { get; init; }

    public uint TargetEntityId { get; init; }

    public uint ActionId { get; init; }

    public DateTime ReservedAt { get; init; }

    public DateTime ExpectedCompletionTime { get; init; }

    public bool UsingSwiftcast { get; init; }

    /// <summary>Lapses 500 ms after expected completion, to allow for network delay.</summary>
    public bool IsExpired => DateTime.UtcNow > ExpectedCompletionTime.AddMilliseconds(500);
}

public sealed class CleanseIntentMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    [JsonPropertyName("sid")]
    public uint StatusId { get; set; }

    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    [JsonPropertyName("pri")]
    public int DebuffPriority { get; set; }

    public CleanseIntentMessage() : base(PartyMessageType.CleanseIntent) { }

    public CleanseIntentMessage(Guid instanceId, uint targetEntityId, uint statusId, uint actionId, int debuffPriority)
        : base(PartyMessageType.CleanseIntent)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        StatusId = statusId;
        ActionId = actionId;
        DebuffPriority = debuffPriority;
    }
}

public sealed class CleanseReservation
{
    public Guid InstanceId { get; init; }

    public uint TargetEntityId { get; init; }

    public uint StatusId { get; init; }

    public DateTime ReservedAt { get; init; }

    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;
}

public sealed class InterruptIntentMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    /// <summary>Remaining cast time of the enemy in milliseconds.</summary>
    [JsonPropertyName("cast")]
    public int CastTimeMs { get; set; }

    public InterruptIntentMessage() : base(PartyMessageType.InterruptIntent) { }

    public InterruptIntentMessage(Guid instanceId, uint targetEntityId, uint actionId, int castTimeMs)
        : base(PartyMessageType.InterruptIntent)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        ActionId = actionId;
        CastTimeMs = castTimeMs;
    }
}

public sealed class InterruptReservation
{
    public Guid InstanceId { get; init; }

    public uint TargetEntityId { get; init; }

    public uint ActionId { get; init; }

    public DateTime ReservedAt { get; init; }

    /// <summary>When the reservation expires (based on enemy cast time + buffer).</summary>
    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;
}


/// <summary>
/// Reserves a one-shot phantom action (Occult Missile) on an enemy, keyed by action and target,
/// so a fleet does not fire several at one mob in the same frame.
/// </summary>
public sealed class PhantomActionIntentMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    [JsonPropertyName("act")]
    public uint ActionId { get; set; }

    public PhantomActionIntentMessage() : base(PartyMessageType.PhantomActionIntent) { }

    public PhantomActionIntentMessage(Guid instanceId, uint targetEntityId, uint actionId)
        : base(PartyMessageType.PhantomActionIntent)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        ActionId = actionId;
    }
}

public sealed class PhantomActionReservation
{
    public Guid InstanceId { get; init; }

    public uint TargetEntityId { get; init; }

    public uint ActionId { get; init; }

    public DateTime ReservedAt { get; init; }

    /// <summary>Kept short: it only breaks up a simultaneous volley; after it lapses the normal damage gates decide.</summary>
    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;
}

public sealed class TankSwapIntentMessage : PartyMessage
{
    [JsonPropertyName("tid")]
    public uint TargetEntityId { get; set; }

    /// <summary>True to take aggro (Provoke), false to give it (Shirk).</summary>
    [JsonPropertyName("take")]
    public bool IntendToTakeAggro { get; set; }

    /// <summary>True when confirming a remote swap request.</summary>
    [JsonPropertyName("conf")]
    public bool IsConfirmation { get; set; }

    /// <summary>Higher is more urgent; breaks ties when both tanks request at once.</summary>
    [JsonPropertyName("pri")]
    public int SwapPriority { get; set; }

    public TankSwapIntentMessage() : base(PartyMessageType.TankSwapIntent) { }

    public TankSwapIntentMessage(Guid instanceId, uint targetEntityId, bool intendToTakeAggro, bool isConfirmation, int swapPriority)
        : base(PartyMessageType.TankSwapIntent)
    {
        InstanceId = instanceId;
        TargetEntityId = targetEntityId;
        IntendToTakeAggro = intendToTakeAggro;
        IsConfirmation = isConfirmation;
        SwapPriority = swapPriority;
    }
}

public sealed class TankSwapReservation
{
    public Guid InstanceId { get; init; }

    public uint TargetEntityId { get; init; }

    public bool IntendToTakeAggro { get; init; }

    public bool IsConfirmation { get; init; }

    public int SwapPriority { get; init; }

    public DateTime ReservedAt { get; init; }

    public DateTime ExpiresAt { get; init; }

    public bool IsExpired => DateTime.UtcNow > ExpiresAt;

    public float RemainingSeconds => Math.Max(0, (float)(ExpiresAt - DateTime.UtcNow).TotalSeconds);
}

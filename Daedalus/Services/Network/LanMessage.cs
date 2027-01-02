using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Daedalus.Services.Network;

/// <summary>
/// Values are wire ids: never renumber or reuse one.
/// </summary>
public enum LanMessageType
{
    BurnSignal = 0,

    /// <summary>Role negotiation on zone-in.</summary>
    RoleAssignment = 1,

    /// <summary>Reserved; never sent.</summary>
    TankSwap_Retired = 2,

    AddSpawn = 3,

    /// <summary>Payload is the dead healers' names.</summary>
    HealerDown = 4,

    /// <summary>Payload is the target character name.</summary>
    PhoenixDown = 5,

    /// <summary>Party-group scoped.</summary>
    BurstReady = 6,

    /// <summary>Party-group scoped.</summary>
    BurstFire = 7,

    /// <summary>Every 2s.</summary>
    Heartbeat = 8,

    /// <summary>A Dalamud IPC PartyMessage; Payload is "{channel}\n{json}".</summary>
    IpcMirror = 9,

    DpsReport = 10,

    TargetMode = 11,

    /// <summary>Arms a swap on every tank box. Party-group scoped.</summary>
    TankSwapCommand = 12,

    /// <summary>Opaque companion-plugin message; the bus never reads the data.</summary>
    PluginRelay = 13,

    ExecuteSting = 14,

    BluMimicry = 15,

    /// <summary>Pull T0 for toons that cannot see the local countdown agent.</summary>
    CountdownStart = 16,

    BluPreferShatter = 17,

    /// <summary>Party-group scoped.</summary>
    RescueNeeded = 18,

    /// <summary>Party-group scoped.</summary>
    RescueClaim = 19,

    /// <summary>Party-group scoped, since the LB bar is per party.</summary>
    LimitBreak = 20,

    /// <summary>No payload. Party-group scoped.</summary>
    LevelSync = 21,
}

/// <summary>
/// The role that should spend the shared LB bar; the game resolves the tier and action.
/// </summary>
public enum LimitBreakRole
{
    Tank = 0,
    Healer = 1,

    /// <summary>Single-target LB (Braver line).</summary>
    Melee = 2,

    /// <summary>Line LB (Big Shot line).</summary>
    RangedPhysical = 3,

    /// <summary>Circle LB (Skyshard line).</summary>
    Caster = 4,
}

/// <summary>
/// Enforced by <c>PartyTargetingCoordinator</c> on every eligible toon.
/// </summary>
public enum PartyTargetMode
{
    None = 0,

    /// <summary>Everyone on one chosen enemy, adds ignored.</summary>
    Focus = 1,

    /// <summary>DPS spread across mobs, balanced by time to kill so the pack dies together.</summary>
    Split = 2,

    /// <summary>DPS and off-tank take adds while the main tank holds the boss.</summary>
    KillAdds = 3,
}

/// <summary>
/// The UDP envelope, short property names to stay under one MTU. <see cref="SenderId"/> is per toon,
/// <see cref="MachineId"/> a GUID per machine.
/// </summary>
public sealed class LanMessage
{
    [JsonPropertyName("s")]
    public string SenderId { get; set; } = "";

    [JsonPropertyName("m")]
    public string MachineId { get; set; } = "";

    [JsonPropertyName("t")]
    public LanMessageType Type { get; set; }

    [JsonPropertyName("p")]
    public string Payload { get; set; } = "";

    /// <summary>UTC ticks at send time; part of the dedup key.</summary>
    [JsonPropertyName("ts")]
    public long Timestamp { get; set; }

    /// <summary>Sender's party id for group-scoped signals. Receivers in a different non-zero party
    /// ignore the message; 0 (omitted on the wire) matches everyone.</summary>
    [JsonPropertyName("g")]
    public ulong PartyGroupId { get; set; }

    /// <summary>Bump on incompatible schema changes; other versions are dropped.</summary>
    [JsonPropertyName("v")]
    public int Version { get; set; } = CurrentVersion;

    public const int CurrentVersion = 1;

    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    public string ToJson() => JsonSerializer.Serialize(this, Options);

    /// <summary>Null on malformed input or version mismatch; never throws.</summary>
    public static LanMessage? FromJson(string json)
    {
        try
        {
            var msg = JsonSerializer.Deserialize<LanMessage>(json, Options);
            if (msg is null || msg.Version != CurrentVersion)
                return null;
            return msg;
        }
        catch
        {
            return null;
        }
    }
}

/// <summary>Fields added later must default to "unknown" at their zero value: older clients omit them.</summary>
public sealed class LanHeartbeatPayload
{
    [JsonPropertyName("n")]
    public string CharacterName { get; set; } = "";

    [JsonPropertyName("j")]
    public uint JobId { get; set; }

    [JsonPropertyName("jn")]
    public string JobAbbrev { get; set; } = "";

    [JsonPropertyName("hp")]
    public float HpPercent { get; set; }

    [JsonPropertyName("r")]
    public string Role { get; set; } = "";

    [JsonPropertyName("st")]
    public string Status { get; set; } = "";

    /// <summary>Enemy GameObjectId, 0 for none; the same across clients in one instance.</summary>
    [JsonPropertyName("tg")]
    public ulong TargetId { get; set; }

    [JsonPropertyName("ic")]
    public bool InCombat { get; set; }

    /// <summary>In-game party id, 0 when solo.</summary>
    [JsonPropertyName("pg")]
    public ulong PartyGroupId { get; set; }

    /// <summary>Needed by the native party invite.</summary>
    [JsonPropertyName("cid")]
    public ulong ContentId { get; set; }

    /// <summary>Read by companion plugins to find the toon in their object table.</summary>
    [JsonPropertyName("eid")]
    public uint PlayerEntityId { get; set; }

    /// <summary>World row id, needed by the native party invite.</summary>
    [JsonPropertyName("wid")]
    public ushort HomeWorldId { get; set; }

    [JsonPropertyName("px")]
    public float PosX { get; set; }

    [JsonPropertyName("py")]
    public float PosY { get; set; }

    [JsonPropertyName("pz")]
    public float PosZ { get; set; }

    /// <summary>
    /// <see cref="Daedalus.Services.Blu.BluCapabilities"/> bits; 0 off BLU and from older clients. A missing bit
    /// means "cannot be assigned".
    /// </summary>
    [JsonPropertyName("cap")]
    public uint BluCapabilities { get; set; }

    /// <summary>
    /// 0 or absent means no burst seen yet, since zeros are omitted; a toon bursting now sends a small positive value.
    /// </summary>
    [JsonPropertyName("lb")]
    public float SecondsSinceLastBurst { get; set; }

    /// <summary>Newest remote timestamp seen, echoed back for latency.</summary>
    [JsonPropertyName("e")]
    public long EchoTimestamp { get; set; }

    /// <summary>
    /// Milliseconds the echoed timestamp waited for this heartbeat; receivers subtract it from the round trip.
    /// </summary>
    [JsonPropertyName("eh")]
    public long EchoHeldMs { get; set; }

    private static readonly JsonSerializerOptions CompactOptions = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingDefault,
    };

    public string ToJson() => JsonSerializer.Serialize(this, CompactOptions);

    public static LanHeartbeatPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanHeartbeatPayload>(json, CompactOptions); }
        catch { return null; }
    }
}

/// <summary>
/// A toon's own parse of the encounter. Own damage is exact, so receivers replace their observed row with it.
/// </summary>
public sealed class LanDpsReportPayload
{
    [JsonPropertyName("n")]
    public string CharacterName { get; set; } = "";

    [JsonPropertyName("j")]
    public string JobAbbrev { get; set; } = "";

    /// <summary>UTC ticks.</summary>
    [JsonPropertyName("es")]
    public long EncounterStartTicks { get; set; }

    /// <summary>Receivers in a different zone drop the report.</summary>
    [JsonPropertyName("t")]
    public ushort TerritoryId { get; set; }

    [JsonPropertyName("d")]
    public long TotalDamage { get; set; }

    [JsonPropertyName("dur")]
    public float DurationSeconds { get; set; }

    [JsonPropertyName("c")]
    public float CritPercent { get; set; }

    [JsonPropertyName("dh")]
    public float DirectHitPercent { get; set; }

    /// <summary>Last report of the encounter.</summary>
    [JsonPropertyName("f")]
    public bool IsFinal { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanDpsReportPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanDpsReportPayload>(json); }
        catch { return null; }
    }
}

public sealed class LanTargetModePayload
{
    [JsonPropertyName("md")]
    public PartyTargetMode Mode { get; set; }

    /// <summary>GameObjectId in Focus mode, 0 otherwise.</summary>
    [JsonPropertyName("f")]
    public ulong FocusTargetId { get; set; }

    /// <summary>Empty when none is designated.</summary>
    [JsonPropertyName("ot")]
    public string OffTankSenderId { get; set; } = "";

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanTargetModePayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanTargetModePayload>(json); }
        catch { return null; }
    }
}

public sealed class LanPluginRelayPayload
{
    /// <summary>Consumer-defined, e.g. "charon.pillion".</summary>
    [JsonPropertyName("ch")]
    public string Channel { get; set; } = "";

    /// <summary>Opaque JSON owned by the publishing plugin.</summary>
    [JsonPropertyName("data")]
    public string Data { get; set; } = "";

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanPluginRelayPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanPluginRelayPayload>(json); }
        catch { return null; }
    }
}

/// <summary>Fleet Final Sting order.</summary>
public sealed class LanExecuteStingPayload
{
    /// <summary>Boss GameObjectId, the same across clients in one instance.</summary>
    [JsonPropertyName("t")]
    public ulong TargetId { get; set; }

    /// <summary>Ordered SenderIds; each toon's stagger is its index times 3s.</summary>
    [JsonPropertyName("s")]
    public string[] Stingers { get; set; } = [];

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanExecuteStingPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanExecuteStingPayload>(json); }
        catch { return null; }
    }
}

public sealed class LanBluMimicryPayload
{
    /// <summary>BluRole value; ignored when <see cref="Remove"/> is set.</summary>
    [JsonPropertyName("r")]
    public int Role { get; set; }

    [JsonPropertyName("x")]
    public bool Remove { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanBluMimicryPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanBluMimicryPayload>(json); }
        catch { return null; }
    }
}

/// <summary>The picked freeze/shatter toon; "" means automatic election.</summary>
public sealed class LanBluPreferShatterPayload
{
    [JsonPropertyName("s")]
    public string SenderId { get; set; } = "";

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanBluPreferShatterPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanBluPreferShatterPayload>(json); }
        catch { return null; }
    }
}

/// <summary>Pull T0 in UTC ticks; 0 means cancelled.</summary>
public sealed class LanCountdownPayload
{
    [JsonPropertyName("t0")]
    public long T0Ticks { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanCountdownPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanCountdownPayload>(json); }
        catch { return null; }
    }
}

public sealed class LanRolePayload
{
    [JsonPropertyName("n")]
    public string CharacterName { get; set; } = "";

    [JsonPropertyName("j")]
    public uint JobId { get; set; }

    [JsonPropertyName("r")]
    public string Role { get; set; } = "";

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanRolePayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanRolePayload>(json); }
        catch { return null; }
    }
}

/// <summary>
/// Re-sent about every 250ms while the danger holds; a request older than
/// <c>RescuePolicy.RequestTtlSeconds</c> is expired.
/// </summary>
public sealed class LanRescueNeededPayload
{
    [JsonPropertyName("e")]
    public uint EntityId { get; set; }

    /// <summary>Milliseconds until the forbidden zone activates, per the sender's BossMod.</summary>
    [JsonPropertyName("a")]
    public int ActivationInMs { get; set; }

    [JsonPropertyName("x")]
    public float X { get; set; }

    [JsonPropertyName("y")]
    public float Y { get; set; }

    [JsonPropertyName("z")]
    public float Z { get; set; }

    /// <summary>A hint only; the healer's own status read decides.</summary>
    [JsonPropertyName("k")]
    public bool KnockbackImmune { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanRescueNeededPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanRescueNeededPayload>(json); }
        catch { return null; }
    }
}

/// <summary>
/// A call for a role, or a report back from the acting toon.
/// </summary>
public sealed class LanLimitBreakPayload
{
    [JsonPropertyName("r")]
    public LimitBreakRole Role { get; set; }

    /// <summary>A success report; false with an empty <see cref="Outcome"/> is a call.</summary>
    [JsonPropertyName("f")]
    public bool Fired { get; set; }

    /// <summary>The reporting character.</summary>
    [JsonPropertyName("n")]
    public string Name { get; set; } = "";

    /// <summary>
    /// Non-empty with <see cref="Fired"/> false: why the acting toon could not cast.
    /// </summary>
    [JsonPropertyName("o")]
    public string Outcome { get; set; } = "";

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanLimitBreakPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanLimitBreakPayload>(json); }
        catch { return null; }
    }
}

/// <summary>Other healers stand down for <c>RescuePolicy.ClaimHoldOffSeconds</c>.</summary>
public sealed class LanRescueClaimPayload
{
    [JsonPropertyName("e")]
    public uint EntityId { get; set; }

    public string ToJson() => JsonSerializer.Serialize(this);

    public static LanRescueClaimPayload? FromJson(string json)
    {
        try { return JsonSerializer.Deserialize<LanRescueClaimPayload>(json); }
        catch { return null; }
    }
}

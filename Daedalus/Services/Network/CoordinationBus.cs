using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Plugin.Services;
using Daedalus.Ipc;
using Daedalus.Services.Party;

namespace Daedalus.Services.Network;

/// <summary>One toon as seen through LAN heartbeats, the local machine's toons included.</summary>
public sealed class LanPeerInfo
{
    public string SenderId = "";
    public string MachineId = "";
    public string CharacterName = "";
    public uint JobId;
    public string JobAbbrev = "";
    public float HpPercent;
    public string Role = "";
    public string Status = "";
    /// <summary>Enemy GameObjectId, 0 for none.</summary>
    public ulong TargetId;
    public bool InCombat;
    /// <summary>In-game party id, 0 when solo.</summary>
    public ulong PartyGroupId;
    /// <summary>Content id and home world address the native party invite.</summary>
    public ulong ContentId;
    public ushort HomeWorldId;
    /// <summary>0 from clients that do not send it.</summary>
    public uint PlayerEntityId;
    /// <summary>About 2s stale.</summary>
    public Vector3 Position;
    /// <summary>BLU capability bitfield, 0 off BLU or from older clients.</summary>
    public uint BluCapabilities;
    /// <summary>0 when no burst window was seen yet.</summary>
    public float SecondsSinceLastBurst;
    /// <summary>Slot from role negotiation: "Tank 1", "Healer 2", "DPS 3" and so on.</summary>
    public string AssignedSlot = "";
    public DateTime LastSeenUtc;
    public double LatencyMs;

    /// <summary>Stale after 5s without a heartbeat; dropped from the roster after 30s.</summary>
    public bool IsStale(DateTime now) => (now - LastSeenUtc).TotalSeconds > 5;
}

/// <summary>
/// The one bus both transports feed: Dalamud IPC and the LAN coordinator. Subscribe here, never to a transport.
/// Dalamud IPC is per process, so the UDP loopback mirror is the only path between two clients on one machine.
/// Own frames are filtered by SenderId, replays dedup on (SenderId, Timestamp, Type), and socket-thread messages
/// are drained on the framework thread in <see cref="Update"/>.
/// </summary>
public sealed class CoordinationBus : IDisposable
{
    private readonly IPluginLog _log;
    private readonly LanCoordinator _lan;
    private readonly PartyCoordinationService? _partyService;
    private readonly string _localMachineId;

    private readonly ConcurrentQueue<LanMessage> _inbox = new();
    private readonly Dictionary<string, LanPeerInfo> _roster = new();
    private readonly HashSet<string> _dedupKeys = new();
    private readonly Queue<string> _dedupOrder = new();
    private const int DedupWindow = 1024;

    private DateTime _lastHeartbeatSent = DateTime.MinValue;
    private long _newestRemoteTimestamp;
    private DateTime _newestRemoteTimestampSeenUtc;

    private readonly HashSet<string> _burstReadySenders = new();
    private DateTime _burstFireUntil = DateTime.MinValue;

    private DateTime _roleCollectUntil = DateTime.MinValue;
    private readonly Dictionary<string, LanRolePayload> _roleResponses = new();

    // The target mode holds while its setter keeps refreshing it and clears when the setter goes silent.
    private PartyTargetMode _targetMode = PartyTargetMode.None;
    private ulong _focusTargetId;
    private string _offTankSenderId = "";
    private string _targetModeOwner = "";
    private DateTime _targetModeFreshUntil = DateTime.MinValue;
    private DateTime _lastTargetModeSent = DateTime.MinValue;
    // After switching to None the owner keeps rebroadcasting briefly, so one lost datagram cannot
    // leave remote boxes on a dead mode until the timeout.
    private DateTime _noneRebroadcastUntil = DateTime.MinValue;
    private const float TargetModeTimeoutSeconds = 10f;
    private const float TargetModeRebroadcastSeconds = 2f;
    private const float NoneRebroadcastTailSeconds = 6f;

    /// <summary>Returns null when not logged in.</summary>
    public Func<LanHeartbeatPayload?>? HeartbeatProvider { get; set; }

    public event System.Action<string /*sender*/, LanMessage>? OnHealerDown;
    public event System.Action<string /*sender*/, string /*targetName*/>? OnPhoenixDown;

    /// <summary>A toon judged from its own BossMod hints that it will not clear a forbidden zone in time.</summary>
    public event System.Action<string /*sender*/, LanRescueNeededPayload>? OnRescueNeeded;

    /// <summary>A healer claimed the Rescue for the payload's target.</summary>
    public event System.Action<string /*sender*/, LanRescueClaimPayload>? OnRescueClaim;
    public event System.Action<string /*sender*/, LanMessage>? OnAddSpawn;

    /// <summary>Short description: "requested", "confirmed" or "manual".</summary>
    public event System.Action<string /*description*/>? OnTankSwapActivity;
    public event System.Action<string /*sender*/, LanMessage>? OnBurnSignal;
    public event System.Action? OnBurstFire;

    /// <summary>A burst window opened here. Group 0 means fleet-wide.</summary>
    public event System.Action<string /*sender*/, ulong /*group*/>? OnBurstFireSignal;

    /// <summary>A BurstFire from another party was dropped by the group gate.</summary>
    public event System.Action<string /*sender*/, ulong /*group*/>? OnBurstFireIgnored;
    public event System.Action<IReadOnlyDictionary<string, LanRolePayload>>? OnRolesAssigned;

    public event System.Action? OnTargetModeChanged;

    /// <summary>Raised on the framework thread.</summary>
    public event System.Action<string /*sender*/, LanDpsReportPayload>? OnDpsReport;

    /// <summary>Companion-plugin relay from another toon, on the framework thread.</summary>
    public event System.Action<string /*sender*/, string /*channel*/, string /*json*/>? OnPluginRelay;

    public event System.Action<LanExecuteStingPayload>? OnExecuteSting;

    public event System.Action<LanBluMimicryPayload>? OnBluMimicry;

    /// <summary>T0Ticks 0 means the countdown was cancelled.</summary>
    public event System.Action<LanCountdownPayload>? OnCountdownStart;

    /// <summary>"" means back to the automatic election.</summary>
    public event System.Action<LanBluPreferShatterPayload>? OnBluPreferShatter;

    /// <summary>Only toons of the matching role act.</summary>
    public event System.Action<LimitBreakRole>? OnLimitBreak;

    /// <summary>Each toon syncs to the FATE it is in.</summary>
    public event System.Action? OnLevelSync;

    public event System.Action<LimitBreakRole, string /*character*/>? OnLimitBreakFired;

    /// <summary>A toon of the right role reports why it could not fire.</summary>
    public event System.Action<LimitBreakRole, string /*character*/, string /*reason*/>? OnLimitBreakFailed;

    public CoordinationBus(
        IPluginLog log,
        LanCoordinator lan,
        PartyCoordinationService? partyService,
        string localMachineId)
    {
        _log = log;
        _lan = lan;
        _partyService = partyService;
        _localMachineId = localMachineId;

        _lan.OnMessageReceived += msg => _inbox.Enqueue(msg); // socket thread: queue only

        if (_partyService != null)
        {
            _partyService.OnHeartbeatReady += m => MirrorToLan("Heartbeat", m);
            _partyService.OnHealIntentReady += m => MirrorToLan("HealIntent", m);
            _partyService.OnHealLandedReady += m => MirrorToLan("HealLanded", m);
            _partyService.OnCooldownUsedReady += m => MirrorToLan("CooldownUsed", m);
            _partyService.OnAoEHealIntentReady += m => MirrorToLan("AoEHealIntent", m);
            _partyService.OnRaidBuffIntentReady += m => MirrorToLan("RaidBuffIntent", m);
            _partyService.OnBurstWindowStartReady += m => MirrorToLan("BurstWindowStart", m);
            _partyService.OnGaugeStateReady += m => MirrorToLan("GaugeState", m);
            _partyService.OnRoleDeclarationReady += m => MirrorToLan("RoleDeclaration", m);
            _partyService.OnGroundEffectPlacedReady += m => MirrorToLan("GroundEffectPlaced", m);
            _partyService.OnRaiseIntentReady += m => MirrorToLan("RaiseIntent", m);
            _partyService.OnCleanseIntentReady += m => MirrorToLan("CleanseIntent", m);
            _partyService.OnInterruptIntentReady += m => MirrorToLan("InterruptIntent", m);
            _partyService.OnPhantomActionIntentReady += m => MirrorToLan("PhantomActionIntent", m);
            _partyService.OnTankSwapIntentReady += m =>
            {
                MirrorToLan("TankSwapIntent", m);
                RaiseTankSwapActivity(m.IsConfirmation ? "confirmed" : "requested");
            };
        }
    }

    private void RaiseTankSwapActivity(string description) => OnTankSwapActivity?.Invoke(description);

    #region Roster / status

    public IReadOnlyCollection<LanPeerInfo> Roster
    {
        get { lock (_roster) return _roster.Values.ToArray(); }
    }

    public string LocalMachineId => _localMachineId;

    /// <summary>"Character@World".</summary>
    public string LocalSenderId => _lan.SenderId;

    /// <summary>
    /// 0 when solo or before the first heartbeat. Read from the toon's own roster entry, the value the
    /// heartbeat sends, so every box agrees on who is grouped.
    /// </summary>
    public ulong LocalPartyGroupId
    {
        get
        {
            lock (_roster)
                return _roster.TryGetValue(_lan.SenderId, out var self) ? self.PartyGroupId : 0;
        }
    }

    /// <summary>
    /// A fresh roster entry with that entity id, not in a different party. Party id 0 on either side matches.
    /// </summary>
    public bool IsFleetToon(ulong objectId) => IsFleetToon(objectId, DateTime.UtcNow);

    internal bool IsFleetToon(ulong objectId, DateTime now)
    {
        if (objectId == 0) return false;

        lock (_roster)
        {
            var localGroup = _roster.TryGetValue(_lan.SenderId, out var self) ? self.PartyGroupId : 0;
            foreach (var peer in _roster.Values)
            {
                if (peer.PlayerEntityId != objectId) continue;
                if (peer.IsStale(now)) return false;
                return peer.PartyGroupId == 0 || localGroup == 0 || peer.PartyGroupId == localGroup;
            }
        }

        return false;
    }

    public PartyTargetMode CurrentTargetMode => _targetMode;

    /// <summary>0 outside Focus mode or when none is picked.</summary>
    public ulong FocusTargetId => _focusTargetId;

    /// <summary>Empty when none is designated.</summary>
    public string OffTankSenderId => _offTankSenderId;

    /// <summary>Distinct remote machines with a fresh heartbeat.</summary>
    public int PeerMachineCount
    {
        get
        {
            var now = DateTime.UtcNow;
            lock (_roster)
                return _roster.Values
                    .Where(p => p.MachineId != _localMachineId && !p.IsStale(now))
                    .Select(p => p.MachineId)
                    .Distinct()
                    .Count();
        }
    }

    public int PeerToonCount
    {
        get
        {
            var now = DateTime.UtcNow;
            lock (_roster)
                return _roster.Values.Count(p => p.MachineId != _localMachineId && !p.IsStale(now));
        }
    }

    /// <summary>Lowest fresh heartbeat echo round trip to a remote machine.</summary>
    public double RemoteLatencyMs
    {
        get
        {
            var now = DateTime.UtcNow;
            lock (_roster)
            {
                var fresh = _roster.Values
                    .Where(p => p.MachineId != _localMachineId && !p.IsStale(now) && p.LatencyMs > 0)
                    .ToArray();
                return fresh.Length == 0 ? 0 : fresh.Min(p => p.LatencyMs);
            }
        }
    }

    #endregion

    #region Framework-thread pump

    /// <summary>
    /// Call once per framework tick.
    /// </summary>
    public void Update()
    {
        var now = DateTime.UtcNow;

        while (_inbox.TryDequeue(out var msg))
            Process(msg, now);

        if ((now - _lastHeartbeatSent).TotalSeconds >= 2)
        {
            _lastHeartbeatSent = now;
            var payload = HeartbeatProvider?.Invoke();
            if (payload != null)
            {
                payload.EchoTimestamp = _newestRemoteTimestamp;
                payload.EchoHeldMs = _newestRemoteTimestamp > 0
                    ? (long)(now - _newestRemoteTimestampSeenUtc).TotalMilliseconds
                    : 0;
                _lan.Send(new LanMessage { Type = LanMessageType.Heartbeat, Payload = payload.ToJson() });

                // The sender filter drops our own looped-back heartbeat, so register ourselves directly.
                UpsertRosterEntry(_lan.SenderId, _localMachineId, payload, now, latencyMs: 0);
            }
        }

        lock (_roster)
        {
            var dead = _roster.Values.Where(p => (now - p.LastSeenUtc).TotalSeconds > 30).Select(p => p.SenderId).ToArray();
            foreach (var id in dead)
                _roster.Remove(id);
        }

        if (PeerMachineCount > 0) _lan.MarkPeerSeen();
        else _lan.MarkNoPeers();

        if (_roleCollectUntil != DateTime.MinValue && now >= _roleCollectUntil)
        {
            _roleCollectUntil = DateTime.MinValue;
            AssignRoleSlots();
        }

        UpdateTargetMode(now);
    }

    private void UpdateTargetMode(DateTime now)
    {
        if (_targetMode == PartyTargetMode.None)
        {
            // While an off-tank is set the owner keeps rebroadcasting, so the designation outlives the mode.
            if (_targetModeOwner == _lan.SenderId
                && _offTankSenderId.Length > 0
                && (now - _lastTargetModeSent).TotalSeconds >= TargetModeRebroadcastSeconds)
            {
                _targetModeFreshUntil = now.AddSeconds(TargetModeTimeoutSeconds);
                SendTargetMode();
                return;
            }

            if (_targetModeOwner == _lan.SenderId
                && now < _noneRebroadcastUntil
                && (now - _lastTargetModeSent).TotalSeconds >= TargetModeRebroadcastSeconds)
            {
                SendTargetMode();
            }

            return;
        }

        if (_targetModeOwner == _lan.SenderId)
        {
            if ((now - _lastTargetModeSent).TotalSeconds >= TargetModeRebroadcastSeconds)
            {
                _targetModeFreshUntil = now.AddSeconds(TargetModeTimeoutSeconds);
                SendTargetMode();
            }
            return;
        }

        // Remote owner went silent.
        if (now > _targetModeFreshUntil)
        {
            _targetMode = PartyTargetMode.None;
            _focusTargetId = 0;
            _offTankSenderId = "";
            _targetModeOwner = "";
            OnTargetModeChanged?.Invoke();
        }
    }

    #endregion

    #region Incoming

    internal void InjectForTest(LanMessage msg) => _inbox.Enqueue(msg);

    /// <summary>
    /// Party-scoped signals from a different non-zero party id are dropped. 0 on either side matches,
    /// since the local party id reads 0 briefly at zone-in.
    /// </summary>
    private bool IsForLocalGroup(LanMessage msg)
    {
        if (msg.PartyGroupId == 0) return true;
        var local = LocalPartyGroupId;
        return local == 0 || local == msg.PartyGroupId;
    }

    private void Process(LanMessage msg, DateTime now)
    {
        var key = $"{msg.SenderId}|{msg.Timestamp}|{(int)msg.Type}";
        if (!_dedupKeys.Add(key)) return;
        _dedupOrder.Enqueue(key);
        while (_dedupOrder.Count > DedupWindow)
            _dedupKeys.Remove(_dedupOrder.Dequeue());

        if (msg.Timestamp > _newestRemoteTimestamp && msg.MachineId != _localMachineId)
        {
            _newestRemoteTimestamp = msg.Timestamp;
            _newestRemoteTimestampSeenUtc = now;
        }

        switch (msg.Type)
        {
            case LanMessageType.Heartbeat:
                HandleHeartbeat(msg, now);
                break;

            case LanMessageType.IpcMirror:
                // Mirrors from our own machine too: Dalamud IPC is per process, so the loopback
                // mirror is the only path between two clients on one PC.
                HandleIpcMirror(msg);
                break;

            case LanMessageType.RoleAssignment:
                var role = LanRolePayload.FromJson(msg.Payload);
                if (role != null)
                {
                    _roleResponses[msg.SenderId] = role;
                    // A remote zone-in opens our collection window too.
                    if (_roleCollectUntil == DateTime.MinValue)
                        _roleCollectUntil = now.AddSeconds(3);
                }
                break;

            case LanMessageType.BurstReady:
                if (!IsForLocalGroup(msg)) break;
                _burstReadySenders.Add(msg.SenderId);
                TryFireBurst();
                break;

            case LanMessageType.BurstFire:
                if (!IsForLocalGroup(msg))
                {
                    OnBurstFireIgnored?.Invoke(msg.SenderId, msg.PartyGroupId);
                    break;
                }
                ActivateBurstFire(msg);
                break;

            case LanMessageType.HealerDown:
                OnHealerDown?.Invoke(msg.SenderId, msg);
                break;

            case LanMessageType.PhoenixDown:
                OnPhoenixDown?.Invoke(msg.SenderId, msg.Payload);
                break;

            case LanMessageType.TankSwapCommand:
                if (!IsForLocalGroup(msg)) break;
                _partyService?.ArmManualSwap();
                RaiseTankSwapActivity("manual");
                break;

            case LanMessageType.AddSpawn:
                OnAddSpawn?.Invoke(msg.SenderId, msg);
                break;

            case LanMessageType.BurnSignal:
                OnBurnSignal?.Invoke(msg.SenderId, msg);
                break;

            case LanMessageType.DpsReport:
                var report = LanDpsReportPayload.FromJson(msg.Payload);
                if (report != null)
                    OnDpsReport?.Invoke(msg.SenderId, report);
                break;

            case LanMessageType.TargetMode:
                var tm = LanTargetModePayload.FromJson(msg.Payload);
                if (tm != null)
                    ApplyTargetModeState(tm.Mode, tm.FocusTargetId, tm.OffTankSenderId, owner: msg.SenderId);
                break;

            case LanMessageType.PluginRelay:
                var relay = LanPluginRelayPayload.FromJson(msg.Payload);
                if (relay is { Channel.Length: > 0 })
                    OnPluginRelay?.Invoke(msg.SenderId, relay.Channel, relay.Data);
                break;

            case LanMessageType.ExecuteSting:
                var sting = LanExecuteStingPayload.FromJson(msg.Payload);
                if (sting is { TargetId: > 0, Stingers.Length: > 0 })
                    OnExecuteSting?.Invoke(sting);
                break;

            case LanMessageType.BluMimicry:
                var mimicry = LanBluMimicryPayload.FromJson(msg.Payload);
                if (mimicry != null)
                    OnBluMimicry?.Invoke(mimicry);
                break;

            case LanMessageType.CountdownStart:
                var countdown = LanCountdownPayload.FromJson(msg.Payload);
                if (countdown != null)
                    OnCountdownStart?.Invoke(countdown);
                break;

            case LanMessageType.BluPreferShatter:
                var prefer = LanBluPreferShatterPayload.FromJson(msg.Payload);
                if (prefer != null)
                    OnBluPreferShatter?.Invoke(prefer);
                break;

            case LanMessageType.LimitBreak:
                if (!IsForLocalGroup(msg)) break;
                var lb = LanLimitBreakPayload.FromJson(msg.Payload);
                if (lb is null) break;
                if (lb.Fired)
                    OnLimitBreakFired?.Invoke(lb.Role, lb.Name);
                else if (lb.Outcome.Length > 0)
                    OnLimitBreakFailed?.Invoke(lb.Role, lb.Name, lb.Outcome);
                else
                    OnLimitBreak?.Invoke(lb.Role);
                break;

            case LanMessageType.LevelSync:
                if (IsForLocalGroup(msg))
                    OnLevelSync?.Invoke();
                break;

            case LanMessageType.RescueNeeded:
                if (!IsForLocalGroup(msg)) break;
                var rescueNeeded = LanRescueNeededPayload.FromJson(msg.Payload);
                if (rescueNeeded is { EntityId: > 0 })
                    OnRescueNeeded?.Invoke(msg.SenderId, rescueNeeded);
                break;

            case LanMessageType.RescueClaim:
                if (!IsForLocalGroup(msg)) break;
                var rescueClaim = LanRescueClaimPayload.FromJson(msg.Payload);
                if (rescueClaim is { EntityId: > 0 })
                    OnRescueClaim?.Invoke(msg.SenderId, rescueClaim);
                break;
        }
    }

    private void HandleHeartbeat(LanMessage msg, DateTime now)
    {
        var hb = LanHeartbeatPayload.FromJson(msg.Payload);
        if (hb is null) return;

        double latency = 0;
        // The remote echoes the newest timestamp it saw; now - echo - time it held the echo = round trip.
        if (hb.EchoTimestamp > 0)
        {
            var rtt = (now - new DateTime(hb.EchoTimestamp, DateTimeKind.Utc)).TotalMilliseconds
                      - hb.EchoHeldMs;
            if (rtt is > 0 and < 10_000) latency = rtt;
        }

        UpsertRosterEntry(msg.SenderId, msg.MachineId, hb, now, latency);
    }

    private void UpsertRosterEntry(string senderId, string machineId, LanHeartbeatPayload hb, DateTime now, double latencyMs)
    {
        if (senderId.Length == 0) return;

        lock (_roster)
        {
            if (!_roster.TryGetValue(senderId, out var peer))
            {
                peer = new LanPeerInfo { SenderId = senderId, MachineId = machineId };
                _roster[senderId] = peer;
            }

            peer.MachineId = machineId;
            peer.CharacterName = hb.CharacterName;
            peer.JobId = hb.JobId;
            peer.JobAbbrev = hb.JobAbbrev;
            peer.HpPercent = hb.HpPercent;
            peer.Role = hb.Role;
            peer.Status = hb.Status;
            peer.TargetId = hb.TargetId;
            peer.InCombat = hb.InCombat;
            peer.PartyGroupId = hb.PartyGroupId;
            peer.ContentId = hb.ContentId;
            peer.HomeWorldId = hb.HomeWorldId;
            peer.PlayerEntityId = hb.PlayerEntityId;
            peer.Position = new Vector3(hb.PosX, hb.PosY, hb.PosZ);
            peer.BluCapabilities = hb.BluCapabilities;
            peer.SecondsSinceLastBurst = hb.SecondsSinceLastBurst;
            peer.LastSeenUtc = now;
            if (latencyMs > 0) peer.LatencyMs = latencyMs;
        }
    }

    private void HandleIpcMirror(LanMessage msg)
    {
        if (_partyService is null) return;

        var split = msg.Payload.IndexOf('\n');
        if (split <= 0) return;
        var channel = msg.Payload[..split];
        var json = msg.Payload[(split + 1)..];

        var parsed = PartyMessage.FromJson(json);
        if (parsed is null) return;

        // Same handlers Dalamud IPC uses.
        switch (channel)
        {
            case "Heartbeat": if (parsed is HeartbeatMessage hb) _partyService.HandleRemoteHeartbeat(hb); break;
            case "HealIntent": if (parsed is HealIntentMessage hi) _partyService.HandleRemoteHealIntent(hi); break;
            case "HealLanded": if (parsed is HealLandedMessage hl) _partyService.HandleRemoteHealLanded(hl); break;
            case "CooldownUsed": if (parsed is CooldownUsedMessage cu) _partyService.HandleRemoteCooldownUsed(cu); break;
            case "AoEHealIntent": if (parsed is AoEHealIntentMessage ah) _partyService.HandleRemoteAoEHealIntent(ah); break;
            case "RaidBuffIntent": if (parsed is RaidBuffIntentMessage rb) _partyService.HandleRemoteRaidBuffIntent(rb); break;
            case "BurstWindowStart": if (parsed is BurstWindowStartMessage bw) _partyService.HandleRemoteBurstWindowStart(bw); break;
            case "GaugeState": if (parsed is GaugeStateMessage gs) _partyService.HandleRemoteGaugeState(gs); break;
            case "RoleDeclaration": if (parsed is RoleDeclarationMessage rd) _partyService.HandleRemoteRoleDeclaration(rd); break;
            case "GroundEffectPlaced": if (parsed is GroundEffectPlacedMessage ge) _partyService.HandleRemoteGroundEffectPlaced(ge); break;
            case "RaiseIntent": if (parsed is RaiseIntentMessage ri) _partyService.HandleRemoteRaiseIntent(ri); break;
            case "CleanseIntent": if (parsed is CleanseIntentMessage ci) _partyService.HandleRemoteCleanseIntent(ci); break;
            case "InterruptIntent": if (parsed is InterruptIntentMessage ii) _partyService.HandleRemoteInterruptIntent(ii); break;
            case "PhantomActionIntent": if (parsed is PhantomActionIntentMessage pai) _partyService.HandleRemotePhantomActionIntent(pai); break;
            case "TankSwapIntent":
                if (parsed is TankSwapIntentMessage ts)
                {
                    _partyService.HandleRemoteTankSwapIntent(ts);
                    RaiseTankSwapActivity(ts.IsConfirmation ? "confirmed" : "requested");
                }
                break;
            default:
                _log.Debug($"LAN mirror: unknown channel '{channel}'");
                break;
        }
    }

    #endregion

    #region Outgoing

    private void MirrorToLan(string channel, PartyMessage message)
    {
        _lan.Send(new LanMessage
        {
            Type = LanMessageType.IpcMirror,
            Payload = channel + "\n" + message.ToJson(),
        });
    }

    /// <summary>On zone-in: sends our job and role and opens the 3s collection window.</summary>
    public void BroadcastRoleAssignment(LanRolePayload payload)
    {
        _roleResponses.Clear();
        _roleResponses[_lan.SenderId] = payload;
        _roleCollectUntil = DateTime.UtcNow.AddSeconds(3);
        _lan.Send(new LanMessage { Type = LanMessageType.RoleAssignment, Payload = payload.ToJson() });
    }

    /// <summary>Fires BurstFire once every rostered toon of the group (the whole roster when ungrouped) is ready.</summary>
    public void BroadcastBurstReady()
    {
        _burstReadySenders.Add(_lan.SenderId);
        _lan.Send(new LanMessage { Type = LanMessageType.BurstReady, PartyGroupId = LocalPartyGroupId });
        TryFireBurst();
    }

    public void BroadcastHealerDown(string deadHealerNames)
        => _lan.Send(new LanMessage { Type = LanMessageType.HealerDown, Payload = deadHealerNames });

    public void BroadcastPhoenixDown(string targetCharacterName)
        => _lan.Send(new LanMessage { Type = LanMessageType.PhoenixDown, Payload = targetCharacterName });

    /// <summary>Party-scoped; re-sent while the danger holds, and receivers key on freshness.</summary>
    public void BroadcastRescueNeeded(LanRescueNeededPayload payload)
        => _lan.Send(new LanMessage
        {
            Type = LanMessageType.RescueNeeded,
            Payload = payload.ToJson(),
            PartyGroupId = LocalPartyGroupId,
        });

    public void BroadcastRescueClaim(uint targetEntityId)
        => _lan.Send(new LanMessage
        {
            Type = LanMessageType.RescueClaim,
            Payload = new LanRescueClaimPayload { EntityId = targetEntityId }.ToJson(),
            PartyGroupId = LocalPartyGroupId,
        });

    /// <summary>
    /// Arms the swap locally, since our own frames are filtered, and sends three copies with one
    /// Timestamp, which the dedup ring collapses.
    /// </summary>
    public void BroadcastTankSwapCommand()
    {
        _partyService?.ArmManualSwap();
        RaiseTankSwapActivity("manual");

        var ts = DateTime.UtcNow.Ticks;
        var group = LocalPartyGroupId;
        for (var i = 0; i < 3; i++)
            _lan.Send(new LanMessage { Type = LanMessageType.TankSwapCommand, Timestamp = ts, PartyGroupId = group });
    }

    public void BroadcastAddSpawn(string payload)
        => _lan.Send(new LanMessage { Type = LanMessageType.AddSpawn, Payload = payload });

    public void BroadcastDpsReport(LanDpsReportPayload payload)
        => _lan.Send(new LanMessage { Type = LanMessageType.DpsReport, Payload = payload.ToJson() });

    /// <summary>
    /// Sends an opaque companion-plugin message to every client, same-machine ones included. The
    /// publishing client does not receive it.
    /// </summary>
    public void PublishPluginRelay(string channel, string json)
    {
        if (string.IsNullOrEmpty(channel)) return;
        _lan.Send(new LanMessage
        {
            Type = LanMessageType.PluginRelay,
            Payload = new LanPluginRelayPayload { Channel = channel, Data = json ?? "" }.ToJson(),
        });
    }

    /// <summary>
    /// Raised locally and sent three times with one Timestamp, which the dedup ring collapses.
    /// </summary>
    public void BroadcastExecuteSting(LanExecuteStingPayload payload)
    {
        OnExecuteSting?.Invoke(payload);
        var ts = DateTime.UtcNow.Ticks;
        for (var i = 0; i < 3; i++)
            _lan.Send(new LanMessage { Type = LanMessageType.ExecuteSting, Payload = payload.ToJson(), Timestamp = ts });
    }

    /// <summary>Raised locally and sent three times; "" means automatic.</summary>
    public void BroadcastBluPreferShatter(LanBluPreferShatterPayload payload)
    {
        OnBluPreferShatter?.Invoke(payload);
        var ts = DateTime.UtcNow.Ticks;
        for (var i = 0; i < 3; i++)
            _lan.Send(new LanMessage { Type = LanMessageType.BluPreferShatter, Payload = payload.ToJson(), Timestamp = ts });
    }

    /// <summary>
    /// Raised locally, since the operator's own toon may be the one to fire, and sent three times.
    /// </summary>
    public void BroadcastLimitBreak(LimitBreakRole role)
    {
        OnLimitBreak?.Invoke(role);

        var payload = new LanLimitBreakPayload { Role = role }.ToJson();
        var ts = DateTime.UtcNow.Ticks;
        var group = LocalPartyGroupId;
        for (var i = 0; i < 3; i++)
        {
            _lan.Send(new LanMessage
            {
                Type = LanMessageType.LimitBreak, Payload = payload, Timestamp = ts, PartyGroupId = group,
            });
        }
    }

    /// <summary>
    /// Raised locally and sent three times to the group.
    /// </summary>
    public void BroadcastLevelSync()
    {
        OnLevelSync?.Invoke();

        var ts = DateTime.UtcNow.Ticks;
        var group = LocalPartyGroupId;
        for (var i = 0; i < 3; i++)
            _lan.Send(new LanMessage { Type = LanMessageType.LevelSync, Timestamp = ts, PartyGroupId = group });
    }

    /// <summary>
    /// This toon had the right role and could not fire. Not raised locally.
    /// </summary>
    public void BroadcastLimitBreakFailed(LimitBreakRole role, string characterName, string reason)
        => SendLimitBreakReport(new LanLimitBreakPayload
        {
            Role = role, Fired = false, Name = characterName, Outcome = reason,
        });

    /// <summary>
    /// Not raised locally: the firing box already set its own, more specific status.
    /// </summary>
    public void BroadcastLimitBreakFired(LimitBreakRole role, string characterName)
        => SendLimitBreakReport(new LanLimitBreakPayload
        {
            Role = role, Fired = true, Name = characterName,
        });

    private void SendLimitBreakReport(LanLimitBreakPayload report)
    {
        var payload = report.ToJson();
        var ts = DateTime.UtcNow.Ticks;
        var group = LocalPartyGroupId;
        for (var i = 0; i < 3; i++)
        {
            _lan.Send(new LanMessage
            {
                Type = LanMessageType.LimitBreak, Payload = payload, Timestamp = ts, PartyGroupId = group,
            });
        }
    }

    /// <summary>Raised locally and sent three times.</summary>
    public void BroadcastBluMimicry(LanBluMimicryPayload payload)
    {
        OnBluMimicry?.Invoke(payload);
        var ts = DateTime.UtcNow.Ticks;
        for (var i = 0; i < 3; i++)
            _lan.Send(new LanMessage { Type = LanMessageType.BluMimicry, Payload = payload.ToJson(), Timestamp = ts });
    }

    /// <summary>Sent three times, not raised locally: local consumers read the countdown agent directly.</summary>
    public void BroadcastCountdownStart(LanCountdownPayload payload)
    {
        var ts = DateTime.UtcNow.Ticks;
        for (var i = 0; i < 3; i++)
            _lan.Send(new LanMessage { Type = LanMessageType.CountdownStart, Payload = payload.ToJson(), Timestamp = ts });
    }

    /// <summary>
    /// This toon becomes the mode's owner and keeps it alive by rebroadcasting in <see cref="Update"/>.
    /// </summary>
    public void BroadcastTargetMode(PartyTargetMode mode, ulong focusTargetId, string offTankSenderId)
    {
        ApplyTargetModeState(mode, focusTargetId, offTankSenderId, owner: _lan.SenderId);
        SendTargetMode();
    }

    private void SendTargetMode()
    {
        _lastTargetModeSent = DateTime.UtcNow;
        _lan.Send(new LanMessage
        {
            Type = LanMessageType.TargetMode,
            Payload = new LanTargetModePayload
            {
                Mode = _targetMode,
                FocusTargetId = _focusTargetId,
                OffTankSenderId = _offTankSenderId,
            }.ToJson(),
        });
    }

    private void ApplyTargetModeState(PartyTargetMode mode, ulong focusTargetId, string offTankSenderId, string owner)
    {
        var changed = _targetMode != mode || _focusTargetId != focusTargetId || _offTankSenderId != offTankSenderId;
        if (changed && mode == PartyTargetMode.None && owner == _lan.SenderId)
            _noneRebroadcastUntil = DateTime.UtcNow.AddSeconds(NoneRebroadcastTailSeconds);
        _targetMode = mode;
        _focusTargetId = focusTargetId;
        _offTankSenderId = offTankSenderId ?? "";
        _targetModeOwner = owner;
        _targetModeFreshUntil = DateTime.UtcNow.AddSeconds(TargetModeTimeoutSeconds);
        if (changed)
            OnTargetModeChanged?.Invoke();
    }

    #endregion

    #region Burst coordination

    /// <summary>Open for 3s after BurstFire.</summary>
    public bool IsBurstFireActive => DateTime.UtcNow < _burstFireUntil;

    public float BurstFireSecondsRemaining =>
        Math.Max(0f, (float)(_burstFireUntil - DateTime.UtcNow).TotalSeconds);

    /// <summary>
    /// Framework thread only.
    /// </summary>
    public IReadOnlyCollection<string> BurstReadySenders => _burstReadySenders.ToArray();

    /// <summary>
    /// Fires without waiting for readiness, to the local party only (everyone when ungrouped).
    /// </summary>
    public void ForceBurstFire()
    {
        _lan.Send(new LanMessage { Type = LanMessageType.BurstFire, PartyGroupId = LocalPartyGroupId });
        ActivateBurstFire(null);
    }

    /// <summary>Readiness arrives with every heartbeat, so without this an always-ready group would
    /// refire every 2s. Does not apply to <see cref="ForceBurstFire"/>.</summary>
    public const float AutoFireRefireCooldownSeconds = 30f;

    private void TryFireBurst()
    {
        // The ordinal-first fresh toon of the group fires once all of the group is ready, so exactly
        // one toon sends BurstFire.
        var now = DateTime.UtcNow;
        if ((now - _lastBurstFireUtc).TotalSeconds < AutoFireRefireCooldownSeconds) return;

        var group = LocalPartyGroupId;
        List<string> fresh;
        bool anyAlignable;
        lock (_roster)
        {
            var freshPeers = _roster.Values
                .Where(p => !p.IsStale(now) && (group == 0 || p.PartyGroupId == group))
                .ToList();
            fresh = freshPeers.Select(p => p.SenderId).ToList();
            anyAlignable = freshPeers.Any(p => BurstReadinessHelper.HasAlignableRaidBuff(p.JobId));
        }
        if (!fresh.Contains(_lan.SenderId))
            fresh.Add(_lan.SenderId);
        fresh.Sort(StringComparer.Ordinal);

        if (!anyAlignable) return;
        if (fresh.Count == 0 || fresh[0] != _lan.SenderId) return;
        if (fresh.Any(s => !_burstReadySenders.Contains(s))) return;

        _lan.Send(new LanMessage { Type = LanMessageType.BurstFire, PartyGroupId = group });
        ActivateBurstFire(null);
    }

    private DateTime _lastBurstFireUtc = DateTime.MinValue;

    private void ActivateBurstFire(LanMessage? msg)
    {
        _burstFireUntil = DateTime.UtcNow.AddSeconds(3);
        _lastBurstFireUtc = DateTime.UtcNow;
        _burstReadySenders.Clear();
        OnBurstFire?.Invoke();
        OnBurstFireSignal?.Invoke(msg?.SenderId ?? _lan.SenderId, msg?.PartyGroupId ?? LocalPartyGroupId);

        // Opens GetBurstWindowState().IsActive for every rotation.
        if (_partyService != null)
        {
            var start = new BurstWindowStartMessage
            {
                InstanceId = Guid.NewGuid(),
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            };
            try { _partyService.HandleRemoteBurstWindowStart(start); }
            catch (Exception ex) { _log.Warning(ex, "BurstFire -> burst window bridge failed"); }
        }
    }

    #endregion

    #region Role slots

    private void AssignRoleSlots()
    {
        // Numbered per role in sender id order, so every machine computes the same slots.
        var ordered = _roleResponses.OrderBy(kv => kv.Key, StringComparer.Ordinal).ToArray();
        int tank = 0, healer = 0, dps = 0;
        var slots = new Dictionary<string, string>();
        foreach (var (sender, payload) in ordered)
        {
            var slot = payload.Role switch
            {
                "Tank" => $"Tank {++tank}",
                "Healer" => $"Healer {++healer}",
                _ => $"DPS {++dps}",
            };
            slots[sender] = slot;
        }

        lock (_roster)
        {
            foreach (var (sender, slot) in slots)
                if (_roster.TryGetValue(sender, out var peer))
                    peer.AssignedSlot = slot;
        }

        OnRolesAssigned?.Invoke(_roleResponses);
        _log.Info($"LAN role slots assigned: {string.Join(", ", slots.Select(kv => $"{kv.Key}={kv.Value}"))}");
    }

    /// <summary>"" until assigned.</summary>
    public string LocalAssignedSlot
    {
        get
        {
            lock (_roster)
                return _roster.TryGetValue(_lan.SenderId, out var self) ? self.AssignedSlot : "";
        }
    }

    #endregion

    public void Dispose()
    {
        // The plugin owns and disposes LanCoordinator.
    }
}

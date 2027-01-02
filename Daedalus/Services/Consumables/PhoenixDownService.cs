using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Services.Action;

namespace Daedalus.Services.Consumables;

/// <summary>
/// When every healer in the party is dead, casts Phoenix Down (item 4570, 8s, 15y) on the nearest dead healer.
/// Works without LAN; the bus adds a claim broadcast so two toons do not use one on the same corpse.
/// </summary>
public sealed class PhoenixDownService
{
    /// <summary>Raise Pending: a raise is already incoming.</summary>
    private const ushort RaisePendingStatusId = 148;

    /// <summary>Same as BaseRotation.UpdateMovement, about 5cm per frame.</summary>
    private const float MovementThresholdSquared = 0.0025f;

    private const double CheckIntervalSeconds = 1.0;

    /// <summary>ClientStructs <c>ActionType.Item</c>, what the cast bar reports while using an item.</summary>
    private const int ItemActionType = 2;

    /// <summary>Phoenix Down's Action row, which some cast bars report instead of the item id.</summary>
    private const uint PhoenixDownActionRow = 43336;

    private readonly PhoenixDownCastTracker _cast = new();
    private DateTime? _allHealersDownSince;

    private readonly IActionService _actionService;
    private readonly IInventoryProbe _inventory;
    private readonly Configuration _configuration;
    private readonly IPluginLog _log;

    private DateTime _lastCheck = DateTime.MinValue;
    private DateTime _lastAttempt = DateTime.MinValue;
    private DateTime _lastUse = DateTime.MinValue;
    private DateTime _foreignClaim = DateTime.MinValue;
    private DateTime _lastMoved = DateTime.MinValue;
    private Vector3 _lastPosition;

    private string _lastState = "idle";

    /// <summary>Why the safety net did or did not fire; mirrored to the Revive tab on every assignment.</summary>
    public string LastState
    {
        get => _lastState;
        private set
        {
            _lastState = value;
            Daedalus.Services.Diagnostics.ReviveDiagnostics.Report(
                Daedalus.Services.Diagnostics.ReviveSource.PhoenixDown, value);
        }
    }

    /// <summary>Null solo.</summary>
    public Daedalus.Services.Network.CoordinationBus? Bus { get; set; }

    /// <summary>The designated off-tank is exempt from the tank hold.</summary>
    public Func<bool>? IsDesignatedOffTank { get; set; }

    /// <summary>
    /// (point, range, seconds), e.g. <c>Minerva.RequestStandNear</c>. Null or false: nothing walks, and an
    /// out-of-range corpse stays out of range.
    /// </summary>
    public Func<Vector3, float, double, bool>? RequestApproach { get; set; }

    /// <summary>Re-asserted every 1s check, so it lapses soon after it stops being wanted.</summary>
    private const double ApproachRequestSeconds = 2.5;

    /// <summary>Kept so the walk request can be held through the cast.</summary>
    private Vector3? _approachPoint;

    public PhoenixDownService(
        IActionService actionService,
        IInventoryProbe inventory,
        Configuration configuration,
        IPluginLog log)
    {
        _actionService = actionService;
        _inventory = inventory;
        _configuration = configuration;
        _log = log;
    }

    public void OnForeignClaim(string sender, string targetName)
    {
        _foreignClaim = DateTime.UtcNow;
        _log.Information($"Phoenix Down: {sender} is casting on {targetName} — holding off");
    }

    /// <summary>Framework thread, every frame; the decision runs once a second.</summary>
    public void Update(IPlayerCharacter? player, IPartyList partyList)
    {
        if (player is null)
            return;

        // Sampled every frame; a 1s cadence would miss the stop windows.
        var now = DateTime.UtcNow;
        if (Vector3.DistanceSquared(player.Position, _lastPosition) > MovementThresholdSquared)
            _lastMoved = now;
        _lastPosition = player.Position;

        // Before the enabled check, so turning the feature off mid-cast still reports how it ended.
        TrackAttempt(player, now);

        if (!_configuration.Consumables.EnablePhoenixDown)
            return;
        if ((now - _lastCheck).TotalSeconds < CheckIntervalSeconds)
            return;
        _lastCheck = now;

        // Keep the walk request alive through the cast, or Minerva's uptime goal pulls toward the boss.
        if (_cast.InFlight)
        {
            if (_approachPoint is { } holdAt)
                RequestApproach?.Invoke(holdAt, PhoenixDownPolicy.ApproachRangeYalms, ApproachRequestSeconds);
            return;
        }
        _approachPoint = null;

        if (partyList.Length == 0)
        {
            LastState = "no party";
            return;
        }

        var inCombat = (player.StatusFlags & Dalamud.Game.ClientState.Objects.Enums.StatusFlags.InCombat) != 0;

        var healers = 0;
        var deadHealers = 0;
        var livingOthers = 0;
        var livingNonTanks = new List<uint>();
        var livingNonTankSpots = new List<(uint Id, Vector3 Position)>();
        IBattleChara? target = null;
        var targetDistance = float.MaxValue;

        foreach (var member in partyList)
        {
            if (member?.ClassJob.RowId is not { } jobId)
                continue;

            var isSelf = member.GameObject?.GameObjectId == player.GameObjectId;
            var isDead = member.CurrentHP == 0;

            if (!isSelf && !isDead)
                livingOthers++;

            if (!isDead && !JobRegistry.IsTank(jobId))
            {
                livingNonTanks.Add(member.EntityId);
                livingNonTankSpots.Add((member.EntityId, member.Position));
            }

            if (!JobRegistry.IsHealer(jobId))
                continue;

            healers++;
            if (!isDead)
                continue;
            deadHealers++;

            if (member.GameObject is not IBattleChara corpse || HasStatus(corpse, RaisePendingStatusId))
                continue;

            var distance = Vector3.Distance(player.Position, corpse.Position);
            if (distance < targetDistance)
            {
                target = corpse;
                targetDistance = distance;
            }
        }

        var isMoving = (now - _lastMoved).TotalSeconds < PhoenixDownPolicy.MovementGraceSeconds
            || Daedalus.Rotation.Base.RotationServices.VNav?.IsPathRunning == true
            || Daedalus.Rotation.Base.RotationServices.MovementArbiter?.IsExternalMovementActive == true;

        var situation = new PhoenixDownSituation(
            Enabled: true,
            InCombat: inCombat,
            SelfAlive: player.CurrentHp > 0,
            SelfCasting: player.IsCasting,
            SelfIsTank: JobRegistry.IsTank(player.ClassJob.RowId),
            SelfIsDesignatedOffTank: IsDesignatedOffTank?.Invoke() == true,
            LivingOthers: livingOthers,
            HealersPresent: healers > 0,
            AllHealersDead: healers > 0 && healers == deadHealers,
            TargetFound: target is not null,
            TargetDistanceYalms: targetDistance,
            ItemCount: _inventory.GetItemCount(ConsumableIds.PhoenixDown),
            SecondsSinceOwnUse: (now - _lastUse).TotalSeconds,
            SecondsSinceOwnAttempt: (now - _lastAttempt).TotalSeconds,
            SecondsSinceForeignClaim: (now - _foreignClaim).TotalSeconds,
            IsMoving: isMoving);

        // Every toon's stagger counts from when the last healer went down.
        if (situation.AllHealersDead)
            _allHealersDownSince ??= now;
        else
            _allHealersDownSince = null;

        var (fire, reason) = PhoenixDownPolicy.Decide(in situation);
        LastState = reason;
        var sinceDown = _allHealersDownSince is { } down ? (now - down).TotalSeconds : 0d;

        // Nearest non-tank walks first, the next only if nobody has claimed by then. Asked even in range, so
        // the uptime goal does not pull the toon back out before the cast starts.
        if (target is not null && RequestApproach is { } approach && PhoenixDownPolicy.WantsApproach(in situation))
        {
            var corpseAt = target.Position;
            var others = new List<float>();
            foreach (var (id, position) in livingNonTankSpots)
            {
                if (id != player.EntityId)
                    others.Add(Vector3.Distance(position, corpseAt));
            }

            var walkRank = PhoenixDownStagger.ApproachRankOf(targetDistance, situation.SelfIsTank, others);
            var name = target.Name?.TextValue ?? "healer";
            if (PhoenixDownStagger.MayApproach(walkRank, sinceDown) && approach(corpseAt, PhoenixDownPolicy.ApproachRangeYalms, ApproachRequestSeconds))
            {
                _approachPoint = corpseAt;
                if (targetDistance > PhoenixDownPolicy.RangeYalms)
                    LastState = $"walking to {name} ({targetDistance:F0}y)";
            }
            else if (!fire)
            {
                LastState = $"{reason} — #{walkRank + 1} in line to walk to {name}";
            }
        }

        if (!fire)
            return;

        // So two toons deciding in the same second do not both cast.
        var rank = PhoenixDownStagger.RankOf(player.EntityId, situation.SelfIsTank, livingNonTanks);
        if (!PhoenixDownStagger.MayFire(rank, sinceDown))
        {
            LastState = $"waiting my turn (#{rank + 1} in line)";
            return;
        }

        var targetName = target!.Name?.TextValue ?? "healer";
        _lastAttempt = now;
        _cast.BeginAttempt(targetName);

        // Ignored: for an item it reads false even when the cast goes through. The cast bar decides instead.
        _actionService.ExecuteItem(ConsumableIds.PhoenixDown, preferHq: false, target.GameObjectId);
        LastState = $"starting on {targetName}";
    }

    /// <summary>Turns the cast bar into an outcome, and acts on it.</summary>
    private void TrackAttempt(IPlayerCharacter player, DateTime now)
    {
        var name = _cast.TargetName ?? "healer";
        switch (_cast.Observe(IsCastingPhoenixDown(player), player.CurrentCastTime, player.TotalCastTime))
        {
            case PhoenixDownAttemptOutcome.Started:
                // Claim once the cast bar shows it, not on the call's return.
                LastState = $"casting on {name} (8s)";
                Bus?.BroadcastPhoenixDown(name);
                _log.Warning($"Phoenix Down: all healers down — casting on {name}");
                break;

            case PhoenixDownAttemptOutcome.Completed:
                _lastUse = now;
                LastState = $"used on {name}";
                break;

            case PhoenixDownAttemptOutcome.Cancelled:
                // Nothing was spent: a short pause, not the refusal backoff or the item recast.
                _lastAttempt = now.AddSeconds(
                    PhoenixDownPolicy.CancelledRetrySeconds - PhoenixDownPolicy.RetryBackoffSeconds);
                LastState = $"cast on {name} was cancelled — retrying";
                _log.Information($"Phoenix Down: cast on {name} was cancelled before it finished");
                break;

            case PhoenixDownAttemptOutcome.Refused:
                LastState = "game refused the item (blocked duty?)";
                _log.Warning($"Phoenix Down: use on {name} refused by the game");
                break;
        }
    }

    private static bool IsCastingPhoenixDown(IPlayerCharacter player)
        => player.IsCasting
           && (Convert.ToInt32(player.CastActionType) == ItemActionType
               || player.CastActionId is ConsumableIds.PhoenixDown or PhoenixDownActionRow);

    private static bool HasStatus(IBattleChara chara, uint statusId)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status != null && status.StatusId == statusId)
                return true;
        }

        return false;
    }
}

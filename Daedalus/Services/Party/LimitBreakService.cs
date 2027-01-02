using System;
using Dalamud.Plugin.Services;
using Daedalus.Services.Network;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.UI;

namespace Daedalus.Services.Party;

/// <summary>
/// Fires this toon's limit break when the fleet calls for its role. The action comes from
/// <c>LimitBreakController.GetActionId</c> at the current bar level, not General Action 3.
/// </summary>
public sealed unsafe class LimitBreakService
{
    private readonly IObjectTable _objectTable;
    private readonly IPluginLog _log;

    private LimitBreakRole? _armedRole;
    private DateTime _armedUntilUtc = DateTime.MinValue;
    private DateTime _nextAttemptUtc = DateTime.MinValue;

    /// <summary>Why the last attempt did not go out.</summary>
    private string _lastRefusal = "";

    // A call for another role, tracked so the line can time out to "nobody answered".
    private LimitBreakRole? _waitingRole;
    private DateTime _waitingUntilUtc = DateTime.MinValue;

    // Success is claimed only once the bar drops; the game can accept a cast and drop it.
    private uint _unitsAtCast;
    private DateTime _confirmDeadlineUtc = DateTime.MinValue;
    private bool _awaitingConfirmation;

    public LimitBreakService(IObjectTable objectTable, IPluginLog log)
    {
        _objectTable = objectTable;
        _log = log;
    }

    private string _lastOutcome = "";

    /// <summary>
    /// What happened to the last call this box heard. Each change is also written to the Debug Log.
    /// </summary>
    public string LastOutcome
    {
        get => _lastOutcome;
        private set
        {
            if (string.Equals(_lastOutcome, value, StringComparison.Ordinal))
                return;

            _lastOutcome = value;
            if (value.Length == 0)
                return;

            Daedalus.Rotation.Base.RotationServices.DebugLog?.Log(
                Daedalus.Services.Debug.DebugLogCategory.Action,
                Daedalus.Services.Debug.DebugLogSeverity.Info,
                $"Limit break: {value}");
        }
    }

    public bool IsArmed => _armedRole is not null && DateTime.UtcNow < _armedUntilUtc;

    /// <summary>
    /// Raised on the box that fired, so it can tell the rest of the fleet.
    /// </summary>
    public Action<LimitBreakRole>? OnFired { get; set; }

    /// <summary>
    /// Raised with the reason on a box of the right role that could not fire.
    /// </summary>
    public Action<LimitBreakRole, string>? OnFailed { get; set; }

    /// <summary>
    /// Only a toon of that role acts, but every box records the call.
    /// </summary>
    public void Call(LimitBreakRole role)
    {
        var label = LimitBreakPolicy.Label(role);
        var jobId = _objectTable.LocalPlayer?.ClassJob.RowId ?? 0;
        if (!LimitBreakPolicy.Answers(role, jobId))
        {
            _armedRole = null;
            _waitingRole = role;
            _waitingUntilUtc = DateTime.UtcNow.AddSeconds(LimitBreakPolicy.AnswerWaitSeconds);
            LastOutcome = $"{label} LB called — waiting for a {label.ToLowerInvariant()}";
            return;
        }

        _armedRole = role;
        _waitingRole = null;
        _awaitingConfirmation = false;
        _armedUntilUtc = DateTime.UtcNow.AddSeconds(LimitBreakPolicy.ArmWindowSeconds);
        _nextAttemptUtc = DateTime.MinValue;
        _lastRefusal = "";
        LastOutcome = $"{label} LB called — trying";
    }

    public void NoteRemoteFire(LimitBreakRole role, string characterName)
    {
        _armedRole = null;
        _waitingRole = null;
        LastOutcome = characterName.Length > 0
            ? $"{LimitBreakPolicy.Label(role)} LB fired by {characterName}"
            : $"{LimitBreakPolicy.Label(role)} LB fired";
    }

    public void NoteRemoteFailure(LimitBreakRole role, string characterName, string reason)
    {
        _waitingRole = null;
        LastOutcome = characterName.Length > 0
            ? $"{LimitBreakPolicy.Label(role)} LB — {characterName}: {reason}"
            : $"{LimitBreakPolicy.Label(role)} LB — {reason}";
    }

    /// <summary>Null when the controller is unavailable.</summary>
    private static uint? CurrentLimitUnits()
    {
        try
        {
            var lb = LimitBreakController.Instance();
            return lb == null ? null : lb->CurrentUnits;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Framework thread. Retries the cast until it lands or the window lapses.</summary>
    public void Update()
    {
        var nowUtc = DateTime.UtcNow;

        if (_waitingRole is { } waiting && nowUtc >= _waitingUntilUtc)
        {
            _waitingRole = null;
            LastOutcome = $"{LimitBreakPolicy.Label(waiting)} LB — nobody answered";
        }

        if (_armedRole is not { } role)
            return;

        var now = nowUtc;

        if (_awaitingConfirmation)
        {
            if (CurrentLimitUnits() is { } unitsNow && unitsNow < _unitsAtCast)
            {
                _awaitingConfirmation = false;
                _armedRole = null;
                LastOutcome = $"{LimitBreakPolicy.Label(role)} LB fired";
                _log.Information("[LimitBreak] {Role} confirmed — units {Before} -> {After}",
                    role, _unitsAtCast, unitsNow);
                OnFired?.Invoke(role);
                return;
            }

            if (now < _confirmDeadlineUtc)
                return;

            _awaitingConfirmation = false;
            _lastRefusal = $"the game accepted the cast but the bar never moved (units still {_unitsAtCast})";
        }

        if (now >= _armedUntilUtc)
        {
            _armedRole = null;
            _awaitingConfirmation = false;

            var reason = _lastRefusal.Length > 0 ? _lastRefusal : "not available — gave up";
            LastOutcome = $"{LimitBreakPolicy.Label(role)} LB — {reason}";

            OnFailed?.Invoke(role, reason);
            return;
        }

        if (now < _nextAttemptUtc)
            return;
        _nextAttemptUtc = now.AddSeconds(LimitBreakPolicy.RetryIntervalSeconds);

        if (_objectTable.LocalPlayer is not { } player)
            return;

        try
        {
            var actionManager = ActionManager.Instance();
            if (actionManager == null)
                return;

            // Resolve the concrete spell, as BMR's NormalizeActionForQueue does, not General Action 3.
            var lb = LimitBreakController.Instance();
            if (lb == null)
            {
                _lastRefusal = "no limit break in this content";
                return;
            }

            // Raw numbers in every refusal, so a bad struct read can be told from an empty bar.
            var bar = $"units {lb->CurrentUnits}/{lb->BarUnits}";

            var level = lb->BarUnits != 0 ? lb->CurrentUnits / lb->BarUnits : 0;
            if (level == 0)
            {
                _lastRefusal = $"bar not charged ({bar})";
                return;
            }

            var actionId = lb->GetActionId((Character*)player.Address, (byte)(level - 1));
            if (actionId == 0)
            {
                _lastRefusal = $"no limit break for this job at bar {level} ({bar})";
                return;
            }

            // The default target 0xE0000000 is refused (status 579), so name one. DPS limit breaks
            // aim at the enemy, tank and healer at self: try both, the game picks.
            ulong hostile = player.TargetObject?.GameObjectId ?? 0;
            var candidates = hostile != 0
                ? new[] { hostile, player.GameObjectId }
                : new[] { player.GameObjectId };

            // Skyshard is ground-targeted and an actor-only UseAction is accepted then dropped, so
            // always pass a location; actor-targeted actions ignore it.
            var location = player.TargetObject?.Position ?? player.Position;

            uint lastStatus = 0;
            foreach (var targetId in candidates)
            {
                var status = actionManager->GetActionStatus(ActionType.Action, actionId, targetId);
                if (status != 0)
                {
                    lastStatus = status;
                    continue;
                }

                if (!actionManager->UseActionLocation(ActionType.Action, actionId, targetId, &location))
                {
                    _lastRefusal = $"cast rejected (action {actionId}, bar {level}, target {targetId:X})";
                    continue;
                }

                _unitsAtCast = lb->CurrentUnits;
                _confirmDeadlineUtc = now.AddSeconds(LimitBreakPolicy.CastConfirmSeconds);
                _awaitingConfirmation = true;
                _log.Information("[LimitBreak] {Role} submitted — action {Action}, bar {Level}, "
                    + "target {Target:X}, awaiting bar drop from {Units}",
                    role, actionId, level, targetId, _unitsAtCast);
                return;
            }

            if (lastStatus != 0)
            {
                _lastRefusal =
                    $"refused by the game (status {lastStatus}, action {actionId}, bar {level}, "
                    + $"tried {candidates.Length} target(s), hostile {(hostile != 0 ? "yes" : "NONE")})";
            }
        }
        catch (Exception ex)
        {
            _armedRole = null;
            LastOutcome = $"{LimitBreakPolicy.Label(role)} LB failed — {ex.GetType().Name}";
            _log.Warning(ex, "[LimitBreak] cast failed");
        }
    }
}

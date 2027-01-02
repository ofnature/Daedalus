using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Services.Party;

namespace Daedalus.Services;

/// <summary>
/// Detects raid buff burst windows from the player's statuses, party cast events and IPC state. Cast events open the
/// window before the status lands (50-200 ms later for others' casts); the status scan catches missed events and
/// falloff.
/// </summary>
public sealed class BurstWindowService : IBurstWindowService, IDisposable
{
    private readonly IPartyCoordinationService? _partyCoordinationService;
    private readonly ICombatEventService? _combatEventService;
    private readonly IPartyList? _partyList;
    private readonly IObjectTable? _objectTable;
    private readonly Action<uint, uint>? _onAbilityUsedHandler;

    // Party-wide raid buffs as they appear on the local player.
    private static readonly HashSet<uint> RaidBuffStatusIds = new()
    {
        DRGActions.StatusIds.BattleLitany,      // 786  – +10% crit rate
        BRDActions.StatusIds.BattleVoice,        // 141  – +20% DH rate
        BRDActions.StatusIds.RadiantFinale,      // 2964 – +2-6% damage
        SMNActions.StatusIds.SearingLight,       // 2703 – +5% damage
        RDMActions.StatusIds.EmboldenParty,      // 1297 – +5% damage (party version)
        DNCActions.StatusIds.TechnicalFinish,   // 1822 – +5% damage
        RPRActions.StatusIds.ArcaneCircle,       // 2599 – +3% damage
        MNKActions.StatusIds.Brotherhood,        // 1182 – +5% damage
        PCTActions.StatusIds.StarryMuse,         // 3685 – +5% damage
        ASTActions.DivinationStatusId,           // 1878 – +6% damage
    };

    // Raid debuffs as they appear on the enemy target.
    private static readonly HashSet<uint> RaidDebuffStatusIds = new()
    {
        SCHActions.ChainStratagemStatusId,       // 1221 – +10% crit rate on target
        NINActions.StatusIds.Dokumori,           // 3849 – +5% damage taken
        NINActions.StatusIds.VulnerabilityUp,    // 638  – +5% damage taken (Trick Attack)
    };

    // 120 s raid buff cooldown minus about 20 s duration; used when IPC is unavailable.
    private const float BurstCycleGapSeconds = 100f;

    /// <summary>
    /// After this many seconds in combat without coordinated IPC burst signals, use local raid-buff detection only.
    /// </summary>
    private const float SoloBurstFallbackCombatSeconds = 8f;

    private bool _isInBurstWindow;
    private float _secondsRemainingInBurst;

    // Only the DPS rotations and AST tick Update(), so a window opened by a cast event must expire on its own or it
    // latches forever on tanks and the other healers.
    private DateTime _windowExpiresUtc = DateTime.MinValue;

    private bool EffectiveInBurstWindow => _isInBurstWindow && UtcNow() < _windowExpiresUtc;

    internal Func<DateTime> UtcNow { get; set; } = static () => DateTime.UtcNow;

    private DateTime? _lastBurstWindowEnd;

    private DateTime? _combatStartUtc;
    private DateTime? _lastCoordinatedBurstSignalUtc;

    private readonly List<(DateTime Start, DateTime End)> _burstWindowHistory = new();
    private DateTime _currentWindowStart;
    private bool _wasInBurst;

    public BurstWindowService(
        IPartyCoordinationService? partyCoordinationService = null,
        ICombatEventService? combatEventService = null,
        IPartyList? partyList = null,
        IObjectTable? objectTable = null)
    {
        _partyCoordinationService = partyCoordinationService;
        _combatEventService = combatEventService;
        _partyList = partyList;
        _objectTable = objectTable;

        if (_combatEventService != null)
        {
            _onAbilityUsedHandler = OnAbilityUsed;
            _combatEventService.OnAbilityUsed += _onAbilityUsedHandler;
        }
    }

    public void Dispose()
    {
        if (_combatEventService != null && _onAbilityUsedHandler != null)
            _combatEventService.OnAbilityUsed -= _onAbilityUsedHandler;
    }

    private void OnAbilityUsed(uint casterEntityId, uint actionId)
    {
        if (!CoordinatedRaidBuffs.IsCoordinatedRaidBuff(actionId))
            return;

        if (!IsCasterInParty(casterEntityId))
            return;

        var duration = CoordinatedRaidBuffs.GetBuffDuration(actionId);

        if (!EffectiveInBurstWindow)
        {
            _isInBurstWindow = true;
            _currentWindowStart = UtcNow();
            _wasInBurst = true;
        }
        if (duration > _secondsRemainingInBurst)
            _secondsRemainingInBurst = duration;

        var expires = UtcNow().AddSeconds(duration);
        if (expires > _windowExpiresUtc)
            _windowExpiresUtc = expires;
    }

    private bool IsCasterInParty(uint casterEntityId)
    {
        if (_objectTable?.LocalPlayer?.EntityId == casterEntityId)
            return true;

        if (_partyList == null)
            return false;
        foreach (var member in _partyList)
        {
            if (member?.GameObject?.EntityId == casterEntityId)
                return true;
        }
        return false;
    }

    #region IBurstWindowService

    public bool IsInBurstWindow => EffectiveInBurstWindow;

    public float SecondsRemainingInBurst => EffectiveInBurstWindow ? _secondsRemainingInBurst : 0f;

    /// <inheritdoc />
    /// <remarks>Computed on read so rotation modules and burst scanning agree within the same frame.</remarks>
    public bool UseSoloBurstFallback => ComputeUseSoloBurstFallback();

    public IReadOnlyList<(DateTime Start, DateTime End)> BurstWindowHistory => _burstWindowHistory;

    /// <inheritdoc />
    public float SecondsSinceLastBurstStart
    {
        get
        {
            if (EffectiveInBurstWindow)
                return 0f;

            // Closed by expiry without an Update() tick, so history never recorded it.
            if (_isInBurstWindow)
                return Math.Max((float)(UtcNow() - _currentWindowStart).TotalSeconds, 0.1f);

            if (_burstWindowHistory.Count > 0)
                return (float)(UtcNow() - _burstWindowHistory[^1].Start).TotalSeconds;
            return -1f;
        }
    }

    public bool IsBurstImminent(float thresholdSeconds = 5f)
    {
        if (EffectiveInBurstWindow)
            return false;

        if (UseSoloBurstFallback)
            return false;

        if (_partyCoordinationService?.HasPendingRaidBuffIntent(thresholdSeconds) == true)
            return true;

        var ipcState = _partyCoordinationService?.GetBurstWindowState();
        if (ipcState is { IsImminent: true, SecondsUntilBurst: >= 0 } state &&
            state.SecondsUntilBurst <= thresholdSeconds)
            return true;

        var until = TimerBasedSecondsUntilBurst;
        return until >= 0f && until <= thresholdSeconds;
    }

    public float SecondsUntilNextBurst
    {
        get
        {
            if (EffectiveInBurstWindow)
                return 0f;

            if (_partyCoordinationService != null)
            {
                var ipcSeconds = _partyCoordinationService.GetSecondsUntilBurst();
                if (ipcSeconds >= 0f)
                    return ipcSeconds;
            }

            return TimerBasedSecondsUntilBurst;
        }
    }

    public void Update(IPlayerCharacter player, IBattleChara? currentTarget = null, bool inCombat = true)
    {
        UpdateCombatAndFallbackState(inCombat);

        _isInBurstWindow = false;
        _secondsRemainingInBurst = 0f;

        if (player.StatusList != null)
        {
            foreach (var status in player.StatusList)
            {
                if (!RaidBuffStatusIds.Contains(status.StatusId))
                    continue;

                _isInBurstWindow = true;
                if (status.RemainingTime > _secondsRemainingInBurst)
                    _secondsRemainingInBurst = status.RemainingTime;
            }
        }

        // Trust NPC debuffs are not the player's burst cycle.
        if (!UseSoloBurstFallback && currentTarget?.StatusList != null)
        {
            foreach (var status in currentTarget.StatusList)
            {
                if (!RaidDebuffStatusIds.Contains(status.StatusId))
                    continue;

                _isInBurstWindow = true;
                if (status.RemainingTime > _secondsRemainingInBurst)
                    _secondsRemainingInBurst = status.RemainingTime;
            }
        }

        if (!UseSoloBurstFallback && !_isInBurstWindow && _partyCoordinationService?.IsInBurstWindow() == true)
        {
            _isInBurstWindow = true;
            _secondsRemainingInBurst = _partyCoordinationService?.GetBurstWindowRemaining() ?? 0f;
        }

        // The live scan is authoritative; the 1 s floor covers a just-cast buff whose status has not landed.
        _windowExpiresUtc = _isInBurstWindow
            ? UtcNow().AddSeconds(Math.Max(_secondsRemainingInBurst, 1f))
            : DateTime.MinValue;

        if (_wasInBurst && !_isInBurstWindow)
            _lastBurstWindowEnd = DateTime.UtcNow;

        if (_isInBurstWindow && !_wasInBurst)
            _currentWindowStart = DateTime.UtcNow;
        else if (!_isInBurstWindow && _wasInBurst)
            _burstWindowHistory.Add((_currentWindowStart, DateTime.UtcNow));
        _wasInBurst = _isInBurstWindow;
    }

    public void ResetHistory()
    {
        _burstWindowHistory.Clear();
        _wasInBurst = false;
        _isInBurstWindow = false;
        _windowExpiresUtc = DateTime.MinValue;
        _combatStartUtc = null;
        _lastCoordinatedBurstSignalUtc = null;
        _lastBurstWindowEnd = null;
    }

    #endregion

    #region Private Helpers

    private void UpdateCombatAndFallbackState(bool inCombat)
    {
        if (!inCombat)
        {
            _combatStartUtc = null;
            _lastCoordinatedBurstSignalUtc = null;
            return;
        }

        _combatStartUtc ??= DateTime.UtcNow;
        RefreshCoordinatedBurstSignalTimestamp();
    }

    /// <summary>Falls back to CombatEventService's duration before the first <see cref="Update"/> of a pull.</summary>
    private float GetCombatElapsedSeconds()
    {
        var serviceCombatDuration = _combatEventService?.GetCombatDurationSeconds() ?? 0f;
        if (!_combatStartUtc.HasValue)
            return serviceCombatDuration;

        var localCombatElapsed = (float)(DateTime.UtcNow - _combatStartUtc.Value).TotalSeconds;
        return Math.Max(serviceCombatDuration, localCombatElapsed);
    }

    private bool ComputeUseSoloBurstFallback()
    {
        var combatElapsed = GetCombatElapsedSeconds();
        if (combatElapsed < SoloBurstFallbackCombatSeconds)
            return false;

        if (_combatStartUtc.HasValue || (_combatEventService?.IsInCombat ?? false))
            RefreshCoordinatedBurstSignalTimestamp();

        return !IsPartyBurstCoordinationActive();
    }

    /// <summary>True while another Daedalus DPS coordinates burst via IPC, or did within the grace window.</summary>
    private bool IsPartyBurstCoordinationActive()
    {
        var coord = _partyCoordinationService;
        if (coord is not { IsPartyCoordinationEnabled: true })
            return false;

        if (!coord.HasRemoteDps)
            return false;

        if (coord.HasPendingRaidBuffIntent(SoloBurstFallbackCombatSeconds))
            return true;

        if (coord.IsInBurstWindow())
            return true;

        var state = coord.GetBurstWindowState();
        if (state is { HasBurstInfo: true, IsActive: true })
            return true;

        if (state is { HasBurstInfo: true, IsImminent: true })
            return true;

        return _lastCoordinatedBurstSignalUtc.HasValue
               && (DateTime.UtcNow - _lastCoordinatedBurstSignalUtc.Value).TotalSeconds
               < SoloBurstFallbackCombatSeconds;
    }

    private void RefreshCoordinatedBurstSignalTimestamp()
    {
        var coord = _partyCoordinationService;
        if (coord is not { IsPartyCoordinationEnabled: true, HasRemoteDps: true })
            return;

        if (coord.HasPendingRaidBuffIntent(SoloBurstFallbackCombatSeconds)
            || coord.IsInBurstWindow())
        {
            _lastCoordinatedBurstSignalUtc = DateTime.UtcNow;
            return;
        }

        var state = coord.GetBurstWindowState();
        if (state is { HasBurstInfo: true, IsActive: true }
            or { HasBurstInfo: true, IsImminent: true })
            _lastCoordinatedBurstSignalUtc = DateTime.UtcNow;
    }

    /// <summary>-1 without timing data.</summary>
    private float TimerBasedSecondsUntilBurst
    {
        get
        {
            if (!_lastBurstWindowEnd.HasValue)
                return -1f;

            var elapsed = (float)(DateTime.UtcNow - _lastBurstWindowEnd.Value).TotalSeconds;
            var remaining = BurstCycleGapSeconds - elapsed;
            return remaining >= 0f ? remaining : -1f;
        }
    }

    #endregion
}

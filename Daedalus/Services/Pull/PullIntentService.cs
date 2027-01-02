using System;

namespace Daedalus.Services.Pull;

/// <summary>
/// None to Imminent on a hostile cast or a hostile queue held 100ms; None or Imminent to Active on combat entry.
/// Imminent falls back to None after 3s with no combat and no current intent; Active ends after 2s.
/// </summary>
public sealed class PullIntentService : IPullIntentService
{
    private const double ImminentTimeoutSeconds = 3.0;
    private const double ActiveDurationSeconds = 2.0;
    private const double QueueConfirmationMs = 100.0;

    private PullIntent _current = PullIntent.None;
    private DateTime? _imminentSince;
    private DateTime? _activeSince;
    private DateTime? _queueSeenAt;
    private uint? _queueSeenId;
    private bool _hasExitedActivePhase;
    private bool _wasInCombat;

    public PullIntent Current => _current;

    public void Update(
        bool isPlayerCasting,
        bool isCastTargetHostile,
        uint? queuedActionId,
        bool isQueuedActionHostile,
        bool isInCombat,
        DateTime utcNow)
    {
        if (isInCombat && !_wasInCombat)
            _hasExitedActivePhase = false;
        _wasInCombat = isInCombat;

        if (queuedActionId.HasValue && isQueuedActionHostile)
        {
            if (_queueSeenId != queuedActionId)
            {
                _queueSeenId = queuedActionId;
                _queueSeenAt = utcNow;
            }
        }
        else
        {
            _queueSeenAt = null;
            _queueSeenId = null;
        }

        var castTrigger = isPlayerCasting && isCastTargetHostile && !isInCombat;
        var queueTrigger = _queueSeenAt.HasValue
                           && (utcNow - _queueSeenAt.Value).TotalMilliseconds >= QueueConfirmationMs
                           && !isInCombat;
        var anyIntent = castTrigger || queueTrigger;

        switch (_current)
        {
            case PullIntent.None:
                if (isInCombat && !_hasExitedActivePhase)
                {
                    _current = PullIntent.Active;
                    _activeSince = utcNow;
                }
                else if (anyIntent)
                {
                    _current = PullIntent.Imminent;
                    _imminentSince = utcNow;
                }
                break;

            case PullIntent.Imminent:
                if (isInCombat)
                {
                    _current = PullIntent.Active;
                    _activeSince = utcNow;
                    _imminentSince = null;
                }
                else if ((utcNow - _imminentSince!.Value).TotalSeconds >= ImminentTimeoutSeconds
                         && !anyIntent)
                {
                    _current = PullIntent.None;
                    _imminentSince = null;
                }
                break;

            case PullIntent.Active:
                if ((utcNow - _activeSince!.Value).TotalSeconds >= ActiveDurationSeconds)
                {
                    _current = PullIntent.None;
                    _activeSince = null;
                    _hasExitedActivePhase = true;
                }
                break;
        }
    }
}

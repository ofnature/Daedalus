using System;

namespace Daedalus.Services.Pull;

/// <summary>Classifies the player's pull intent each frame from inputs the caller reads.</summary>
public interface IPullIntentService
{
    PullIntent Current { get; }

    /// <summary>Call once per frame, before the rotation runs.</summary>
    /// <param name="queuedActionId">Null when nothing is queued.</param>
    /// <param name="isQueuedActionHostile">The Action sheet's <c>CanTargetHostile</c> for the queued action.</param>
    void Update(
        bool isPlayerCasting,
        bool isCastTargetHostile,
        uint? queuedActionId,
        bool isQueuedActionHostile,
        bool isInCombat,
        DateTime utcNow);
}

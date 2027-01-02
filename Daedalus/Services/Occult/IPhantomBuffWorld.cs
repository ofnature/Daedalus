using Daedalus.Data;

namespace Daedalus.Services.Occult;

/// <summary>
/// The buff cycle's game access, so the state machine is testable without Dalamud.
/// </summary>
public interface IPhantomBuffWorld
{
    /// <summary><see cref="PhantomJob.None"/> when unreadable.</summary>
    PhantomJob ActiveJob { get; }

    /// <summary>0 or missing means locked.</summary>
    System.Collections.Generic.IReadOnlyDictionary<PhantomJob, byte> JobLevels { get; }

    bool InOccultZone { get; }

    bool InCombat { get; }

    /// <summary>
    /// Not needed to buff yourself; casting near a crystal shares the buff with the party across the zone.
    /// </summary>
    bool NearKnowledgeCrystal { get; }

    /// <summary>
    /// The game's own success flag.
    /// </summary>
    bool ChangeSupportJob(PhantomJob job);

    /// <summary>
    /// <c>GetActionStatus == 0</c>: level, learned, cooldown and duty-bar slotting in one check.
    /// </summary>
    bool CanCast(uint actionId);

    /// <summary>Casts on self; true when the game accepted the submit.</summary>
    bool Cast(uint actionId, string actionName);

    /// <summary>Seconds; 0 when absent.</summary>
    float StatusRemaining(uint statusId);
}

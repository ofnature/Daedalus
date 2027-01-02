using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services;

/// <summary>
/// Raid buff burst windows, from local status scans and the party coordination IPC.
/// </summary>
public interface IBurstWindowService
{
    /// <summary>
    /// Call once per frame. With a target, also reads its raid debuffs (Chain Stratagem, Dokumori, vulnerability up).
    /// </summary>
    void Update(IPlayerCharacter player, IBattleChara? currentTarget = null, bool inCombat = true);

    /// <summary>
    /// True when IPC burst data has been missing long enough that rotations should use local 2-minute timing.
    /// </summary>
    bool UseSoloBurstFallback { get; }

    bool IsInBurstWindow { get; }

    /// <summary>
    /// 0 outside a burst window.
    /// </summary>
    float SecondsRemainingInBurst { get; }

    /// <summary>0 while bursting, -1 before any window. Sent in the LAN heartbeat.</summary>
    float SecondsSinceLastBurstStart { get; }

    bool IsBurstImminent(float thresholdSeconds = 5f);

    /// <summary>
    /// 0 while active, -1 if unknown.
    /// </summary>
    float SecondsUntilNextBurst { get; }

    /// <summary>
    /// Windows of the current fight, in UTC.
    /// </summary>
    IReadOnlyList<(DateTime Start, DateTime End)> BurstWindowHistory { get; }

    void ResetHistory();
}

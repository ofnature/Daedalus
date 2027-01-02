using System;
using System.Collections.Generic;
using Daedalus.Data;

namespace Daedalus.Services.Network;

/// <summary>
/// When this toon announces LAN burst readiness. In combat, a job is ready when its raid buff is off
/// cooldown; a job with none is always ready. BLU reports through
/// <see cref="Daedalus.Services.Blu.BluCoordinationState.SignalBurstReady"/> instead.
/// </summary>
public static class BurstReadinessHelper
{
    /// <summary>The 2-minute cooldown each job aligns on.</summary>
    private static readonly Dictionary<uint, uint> RaidBuffByJob = new()
    {
        { JobRegistry.Dragoon, DRGActions.BattleLitany.ActionId },
        { JobRegistry.Bard, BRDActions.BattleVoice.ActionId },
        { JobRegistry.Summoner, SMNActions.SearingLight.ActionId },
        { JobRegistry.RedMage, RDMActions.Embolden.ActionId },
        { JobRegistry.Dancer, DNCActions.TechnicalFinish.ActionId },
        { JobRegistry.Reaper, RPRActions.ArcaneCircle.ActionId },
        { JobRegistry.Monk, MNKActions.Brotherhood.ActionId },
        { JobRegistry.Pictomancer, PCTActions.StarryMuse.ActionId },
        { JobRegistry.Samurai, SAMActions.Ikishoten.ActionId },
        { JobRegistry.Ninja, NINActions.KunaisBane.ActionId },
        { JobRegistry.Viper, VPRActions.SerpentsIre.ActionId },
        { JobRegistry.Machinist, MCHActions.Wildfire.ActionId },
        { JobRegistry.Astrologian, ASTActions.Divination.ActionId },
        { JobRegistry.Scholar, SCHActions.ChainStratagem.ActionId },
    };

    /// <summary>
    /// True for a job with a raid buff or BLU's Moon Flute. A group with none never auto-fires,
    /// since its members are always ready.
    /// </summary>
    public static bool HasAlignableRaidBuff(uint jobId) =>
        jobId == JobRegistry.BlueMage || RaidBuffByJob.ContainsKey(jobId);

    /// <summary>
    /// Called on the heartbeat, about every 2s.
    /// </summary>
    public static bool IsBurstReady(
        uint jobId,
        bool inCombat,
        Func<uint, bool> isActionReady,
        Func<uint, bool> isActionLearned)
    {
        if (!inCombat)
            return false;

        if (jobId == JobRegistry.BlueMage)
            return false;

        if (!RaidBuffByJob.TryGetValue(jobId, out var raidBuffId))
            return true;

        if (!isActionLearned(raidBuffId))
            return true;

        return isActionReady(raidBuffId);
    }
}

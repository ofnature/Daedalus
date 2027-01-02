using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>Raid buffs that Daedalus instances line up so they overlap.</summary>
public static class CoordinatedRaidBuffs
{
    public static readonly HashSet<uint> PartyRaidBuffs = new()
    {
        DRGActions.BattleLitany.ActionId,
        BRDActions.BattleVoice.ActionId,
        BRDActions.RadiantFinale.ActionId,
        SMNActions.SearingLight.ActionId,
        RDMActions.Embolden.ActionId,
        DNCActions.TechnicalFinish.ActionId,
        RPRActions.ArcaneCircle.ActionId,
        MNKActions.Brotherhood.ActionId,
        PCTActions.StarryMuse.ActionId,
        SAMActions.Ikishoten.ActionId,
        NINActions.KunaisBane.ActionId,
        VPRActions.SerpentsIre.ActionId,
        MCHActions.Wildfire.ActionId,
    };

    /// <summary>Recast in milliseconds, used when the game does not report one.</summary>
    public static readonly Dictionary<uint, int> DefaultRecastTimes = new()
    {
        { DRGActions.BattleLitany.ActionId, 120_000 },
        { BRDActions.BattleVoice.ActionId, 120_000 },
        { BRDActions.RadiantFinale.ActionId, 110_000 },
        { SMNActions.SearingLight.ActionId, 120_000 },
        { RDMActions.Embolden.ActionId, 120_000 },
        { DNCActions.TechnicalFinish.ActionId, 120_000 },
        { RPRActions.ArcaneCircle.ActionId, 120_000 },
        { MNKActions.Brotherhood.ActionId, 120_000 },
        { PCTActions.StarryMuse.ActionId, 120_000 },
        { SAMActions.Ikishoten.ActionId, 120_000 },
        { NINActions.KunaisBane.ActionId, 120_000 },
        { VPRActions.SerpentsIre.ActionId, 120_000 },
        { MCHActions.Wildfire.ActionId, 120_000 },
    };

    /// <summary>Buff duration in seconds, used for the burst window length.</summary>
    public static readonly Dictionary<uint, float> BuffDurations = new()
    {
        { DRGActions.BattleLitany.ActionId, 20f },
        { BRDActions.BattleVoice.ActionId, 15f },
        { BRDActions.RadiantFinale.ActionId, 20f },
        { SMNActions.SearingLight.ActionId, 20f },
        { RDMActions.Embolden.ActionId, 20f },
        { DNCActions.TechnicalFinish.ActionId, 20f },
        { RPRActions.ArcaneCircle.ActionId, 20f },
        { MNKActions.Brotherhood.ActionId, 20f },
        { PCTActions.StarryMuse.ActionId, 20f },
        { SAMActions.Ikishoten.ActionId, 20f },
        { NINActions.KunaisBane.ActionId, 15f },
        { VPRActions.SerpentsIre.ActionId, 20f },
        { MCHActions.Wildfire.ActionId, 10f },
    };

    public static bool IsCoordinatedRaidBuff(uint actionId)
    {
        return PartyRaidBuffs.Contains(actionId);
    }

    /// <summary>Recast in milliseconds, 120000 when unknown.</summary>
    public static int GetDefaultRecastTime(uint actionId)
    {
        return DefaultRecastTimes.TryGetValue(actionId, out var recast) ? recast : 120_000;
    }

    /// <summary>Duration in seconds, 20 when unknown.</summary>
    public static float GetBuffDuration(uint actionId)
    {
        return BuffDurations.TryGetValue(actionId, out var duration) ? duration : 20f;
    }

    public static RaidBuffInfo? GetBuffInfo(uint actionId)
    {
        if (!IsCoordinatedRaidBuff(actionId))
            return null;

        return new RaidBuffInfo
        {
            ActionId = actionId,
            RecastTimeMs = GetDefaultRecastTime(actionId),
            DurationSeconds = GetBuffDuration(actionId)
        };
    }
}

public readonly struct RaidBuffInfo
{
    public uint ActionId { get; init; }

    public int RecastTimeMs { get; init; }

    public float DurationSeconds { get; init; }
}

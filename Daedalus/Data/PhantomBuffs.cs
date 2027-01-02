using System.Collections.Generic;

namespace Daedalus.Data;

public readonly record struct PhantomBuff(
    PhantomJob Job,
    uint ActionId,
    string ActionName,
    uint StatusId,
    byte RequiredLevel,
    string Effect);

/// <summary>
/// Phantom self-buffs the buff cycle collects. They last about 30 minutes and persist after
/// switching jobs; cast near a Knowledge Crystal they reach the whole party in the zone.
/// Status ids from BOCCHI's Data/PlayerStatus.cs.
/// </summary>
public static class PhantomBuffs
{
    public static readonly IReadOnlyList<PhantomBuff> All =
    [
        new(PhantomJob.Knight, 41589, "Pray", 4233, 2, "−10% damage taken"),
        new(PhantomJob.Bard, 41609, "Romeo's Ballad", 4244, 2, "+10% phantom EXP from battle"),
        new(PhantomJob.Monk, 41597, "Counterstance", 4239, 3, "Increased movement speed"),
        new(PhantomJob.Dancer, 46603, "Quickstep", 4799, 2, "+2% damage dealt"),
    ];

    /// <summary>A fresh 30-minute application reads at or above this, which proves the new cast landed.</summary>
    public const float FreshApplicationSeconds = 1780f;

    public static PhantomBuff? ForJob(PhantomJob job)
    {
        foreach (var buff in All)
        {
            if (buff.Job == job)
                return buff;
        }

        return null;
    }
}

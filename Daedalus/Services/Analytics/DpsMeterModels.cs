using System;
using System.Collections.Generic;
using Daedalus.Services.Network;

namespace Daedalus.Services.Analytics;

public enum CombatantKind
{
    Self,

    /// <summary>Another player character (party, alliance).</summary>
    Player,

    /// <summary>Trust, duty support or squadron NPC ally.</summary>
    Support,
}

/// <summary>
/// <see cref="Key"/> is the entity the damage is attributed to; for pets and summons it is the owner.
/// </summary>
/// <param name="PhantomTag">Occult Crescent phantom job as shown on the row ("Oracle 4"); empty elsewhere.</param>
public readonly record struct CombatantIdentity(uint Key, CombatantKind Kind, string Name, string JobAbbrev, string PhantomTag = "");

public readonly record struct ResolvedDamage(CombatantIdentity Caster, string TargetName);

public sealed class CombatantStats
{
    public uint EntityId { get; init; }
    public CombatantKind Kind { get; init; }
    public string Name { get; internal set; } = "";
    public string JobAbbrev { get; internal set; } = "";

    /// <summary>Phantom job read off the status list when first seen this encounter; empty outside the Occult Crescent.</summary>
    public string PhantomTag { get; internal set; } = "";

    public long TotalDamage { get; internal set; }
    public int HitCount { get; internal set; }
    public int CritCount { get; internal set; }
    public int DirectHitCount { get; internal set; }

    /// <summary>Included in <see cref="TotalDamage"/>.</summary>
    public long DotDamage { get; internal set; }

    /// <summary>Includes overheal.</summary>
    public long TotalHealing { get; internal set; }

    public long Overheal { get; internal set; }

    /// <summary>Included in <see cref="TotalHealing"/>.</summary>
    public long HotHealing { get; internal set; }

    /// <summary>Direct heal casts; HoT ticks excluded.</summary>
    public int HealCount { get; internal set; }

    public int HealCritCount { get; internal set; }

    public long EffectiveHealing => TotalHealing - Overheal;

    /// <summary>0..1.</summary>
    public float OverhealPercent => TotalHealing > 0 ? (float)Overheal / TotalHealing : 0f;

    public float HealCritPercent => HealCount > 0 ? 100f * HealCritCount / HealCount : 0f;

    /// <summary>True once this combatant's own instance has reported over IPC/LAN; reported values then override local ones.</summary>
    public bool IsSelfReported { get; internal set; }
    public long ReportedDamage { get; internal set; }
    public float ReportedCritPercent { get; internal set; }
    public float ReportedDirectHitPercent { get; internal set; }

    // The sender's cumulative counter resets when its combat flag flickers (phase cutscenes).
    // A report smaller than the last one starts a new segment; finished segments add into the base.
    internal long ReportedSegmentBase;
    internal long ReportedSegmentLast;

    public long EffectiveDamage => IsSelfReported ? ReportedDamage : TotalDamage;

    public float CritPercent => IsSelfReported ? ReportedCritPercent
        : HitCount > 0 ? 100f * CritCount / HitCount : 0f;

    public float DirectHitPercent => IsSelfReported ? ReportedDirectHitPercent
        : HitCount > 0 ? 100f * DirectHitCount / HitCount : 0f;
}

/// <summary>One combat encounter's totals. The service resolves identities; this class only counts.</summary>
public sealed class DpsEncounter
{
    private readonly Dictionary<uint, CombatantStats> combatants = new();
    private readonly Dictionary<string, long> damageByTarget = new();

    public DateTime StartUtc { get; init; } = DateTime.UtcNow;

    public bool IsActive { get; internal set; } = true;

    /// <summary>Seconds; frozen when the encounter ends.</summary>
    public float DurationSeconds { get; internal set; }

    public long TotalDamage { get; private set; }

    /// <summary>
    /// DoT ticks no caster could be given. The game merges all DoTs on a target into one tick, so
    /// with several friendly DoT sources and no source in the packet, the tick lands here.
    /// </summary>
    public long UnattributedDotDamage { get; private set; }

    public void AddUnattributedDot(int amount)
    {
        if (IsActive && amount > 0)
            UnattributedDotDamage += amount;
    }

    /// <summary>DoT tick packets seen before attribution; zero means the ActorControl hook gets no ticks.</summary>
    public int DotTicksProcessed { get; internal set; }

    /// <summary>The enemy that has taken the most damage; used as the encounter title.</summary>
    public string TargetName { get; private set; } = "";

    public int CombatantCount => combatants.Count;

    public void AddDamage(in CombatantIdentity caster, string targetName, int amount, bool isCrit, bool isDirectHit)
    {
        if (!IsActive || amount < 0)
            return;

        if (!combatants.TryGetValue(caster.Key, out var stats))
        {
            stats = new CombatantStats
            {
                EntityId = caster.Key,
                Kind = caster.Kind,
                Name = caster.Name,
                JobAbbrev = caster.JobAbbrev,
                PhantomTag = caster.PhantomTag,
            };
            combatants[caster.Key] = stats;
        }

        stats.TotalDamage += amount;
        stats.HitCount++;
        if (isCrit) stats.CritCount++;
        if (isDirectHit) stats.DirectHitCount++;

        TotalDamage += amount;

        if (!string.IsNullOrEmpty(targetName))
        {
            damageByTarget.TryGetValue(targetName, out var soFar);
            var updated = soFar + amount;
            damageByTarget[targetName] = updated;
            if (TargetName.Length == 0
                || (TargetName != targetName && updated > damageByTarget.GetValueOrDefault(TargetName)))
            {
                TargetName = targetName;
            }
        }
    }

    /// <summary>Not counted in <see cref="CombatantStats.HitCount"/>: ticks carry no crit or direct-hit flags.</summary>
    public void AddDotDamage(in CombatantIdentity caster, string targetName, int amount)
    {
        if (!IsActive || amount <= 0)
            return;

        if (!combatants.TryGetValue(caster.Key, out var stats))
        {
            stats = new CombatantStats
            {
                EntityId = caster.Key,
                Kind = caster.Kind,
                Name = caster.Name,
                JobAbbrev = caster.JobAbbrev,
                PhantomTag = caster.PhantomTag,
            };
            combatants[caster.Key] = stats;
        }

        stats.TotalDamage += amount;
        stats.DotDamage += amount;
        TotalDamage += amount;

        if (!string.IsNullOrEmpty(targetName))
        {
            damageByTarget.TryGetValue(targetName, out var soFar);
            var updated = soFar + amount;
            damageByTarget[targetName] = updated;
            if (TargetName.Length == 0
                || (TargetName != targetName && updated > damageByTarget.GetValueOrDefault(TargetName)))
            {
                TargetName = targetName;
            }
        }
    }

    /// <summary>Includes overheal.</summary>
    public long TotalHealing { get; private set; }

    public long TotalOverheal { get; private set; }

    public long EffectiveHealing => TotalHealing - TotalOverheal;

    /// <summary>HoT ticks seen; zero means ActorControl category 1540 is not arriving.</summary>
    public int HotTicksProcessed { get; internal set; }

    public void AddHeal(in CombatantIdentity caster, int amount, int overheal, bool isCrit)
    {
        if (!IsActive || amount <= 0)
            return;

        var stats = GetOrCreate(caster);

        // A stale shadow-HP read can report more overheal than heal.
        var wasted = Math.Clamp(overheal, 0, amount);

        stats.TotalHealing += amount;
        stats.Overheal += wasted;
        stats.HealCount++;
        if (isCrit) stats.HealCritCount++;

        TotalHealing += amount;
        TotalOverheal += wasted;
    }

    /// <summary>Not counted in <see cref="CombatantStats.HealCount"/>: ticks carry no crit flag.</summary>
    public void AddHotTick(in CombatantIdentity caster, int amount, int overheal = 0)
    {
        if (!IsActive || amount <= 0)
            return;

        var stats = GetOrCreate(caster);
        var wasted = Math.Clamp(overheal, 0, amount);

        stats.TotalHealing += amount;
        stats.HotHealing += amount;
        stats.Overheal += wasted;

        TotalHealing += amount;
        TotalOverheal += wasted;
    }

    private CombatantStats GetOrCreate(in CombatantIdentity caster)
    {
        if (combatants.TryGetValue(caster.Key, out var stats))
            return stats;

        stats = new CombatantStats
        {
            EntityId = caster.Key,
            Kind = caster.Kind,
            Name = caster.Name,
            JobAbbrev = caster.JobAbbrev,
            PhantomTag = caster.PhantomTag,
        };
        combatants[caster.Key] = stats;
        return stats;
    }

    public List<CombatantStats> GetRanked()
    {
        var list = new List<CombatantStats>(combatants.Values);
        list.Sort((a, b) => b.EffectiveDamage.CompareTo(a.EffectiveDamage));
        return list;
    }

    /// <summary>Combatants that healed, highest effective healing first.</summary>
    public List<CombatantStats> GetRankedByHealing()
    {
        var list = new List<CombatantStats>();
        foreach (var stats in combatants.Values)
        {
            if (stats.TotalHealing > 0)
                list.Add(stats);
        }

        list.Sort((a, b) => b.EffectiveHealing.CompareTo(a.EffectiveHealing));
        return list;
    }

    public float GetHps(CombatantStats stats)
        => DurationSeconds > 0f ? stats.EffectiveHealing / DurationSeconds : 0f;

    /// <summary>HPS including overheal.</summary>
    public float GetRawHps(CombatantStats stats)
        => DurationSeconds > 0f ? stats.TotalHealing / DurationSeconds : 0f;

    public float GetPartyHps()
        => DurationSeconds > 0f ? EffectiveHealing / DurationSeconds : 0f;

    /// <summary>0..1.</summary>
    public float GetHealingShare(CombatantStats stats)
        => EffectiveHealing > 0 ? (float)stats.EffectiveHealing / EffectiveHealing : 0f;

    /// <summary>
    /// Always on this client's encounter clock, never the sender's, so row DPS, share and party
    /// DPS stay consistent when a phase cutscene splits combat flags across clients.
    /// </summary>
    public float GetDps(CombatantStats stats)
        => DurationSeconds > 0f ? stats.EffectiveDamage / DurationSeconds : 0f;

    public float GetPartyDps()
        => DurationSeconds > 0f ? GetEffectiveTotal() / DurationSeconds : 0f;

    /// <summary>0..1.</summary>
    public float GetDamageShare(CombatantStats stats)
    {
        var total = GetEffectiveTotal();
        return total > 0 ? (float)stats.EffectiveDamage / total : 0f;
    }

    private long GetEffectiveTotal()
    {
        long total = 0;
        foreach (var stats in combatants.Values)
            total += stats.EffectiveDamage;
        return total;
    }

    /// <summary>
    /// Matched by character name because entity ids differ across clients. A sender this client
    /// never saw gets a row with a synthetic key counting down from uint.MaxValue.
    /// </summary>
    public void ApplyRemoteReport(LanDpsReportPayload report)
    {
        if (report.CharacterName.Length == 0)
            return;

        CombatantStats? match = null;
        foreach (var stats in combatants.Values)
        {
            if (stats.Name == report.CharacterName)
            {
                match = stats;
                break;
            }
        }

        if (match == null)
        {
            var key = uint.MaxValue - (uint)combatants.Count;
            match = new CombatantStats
            {
                EntityId = key,
                Kind = CombatantKind.Player,
                Name = report.CharacterName,
                JobAbbrev = report.JobAbbrev,
            };
            combatants[key] = match;
        }

        // Counter went backwards: the sender's encounter restarted, so bank the finished segment.
        if (report.TotalDamage < match.ReportedSegmentLast)
            match.ReportedSegmentBase += match.ReportedSegmentLast;
        match.ReportedSegmentLast = report.TotalDamage;

        match.IsSelfReported = true;
        match.ReportedDamage = match.ReportedSegmentBase + report.TotalDamage;
        match.ReportedCritPercent = report.CritPercent;
        match.ReportedDirectHitPercent = report.DirectHitPercent;
        if (report.JobAbbrev.Length > 0)
            match.JobAbbrev = report.JobAbbrev;
    }
}

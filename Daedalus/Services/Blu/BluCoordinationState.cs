using System;
using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;

namespace Daedalus.Services.Blu;

/// <summary>The per-frame result of the multi-BLU owner election.</summary>
public readonly record struct BluCoordinationSnapshot(
    bool CoordinationActive,
    bool IsBleedOwner,
    bool IsMortalFlameOwner,
    bool IsBreathOfMagicOwner,
    bool IsGobskinOwner,
    bool IsCactguardOwner,
    char StaggerGroup,
    int MoonFluteStaggerDelaySeconds,
    string Summary,
    bool IsFreezeLead = true,
    bool IsShatterOwner = true)
{
    /// <summary>Solo, no-LAN and single-BLU fallback.</summary>
    public static readonly BluCoordinationSnapshot SelfOwnsEverything = new(
        CoordinationActive: false,
        IsBleedOwner: true,
        IsMortalFlameOwner: true,
        IsBreathOfMagicOwner: true,
        IsGobskinOwner: true,
        IsCactguardOwner: true,
        StaggerGroup: 'A',
        MoonFluteStaggerDelaySeconds: 0,
        Summary: "solo (owns all)",
        IsFreezeLead: true,
        IsShatterOwner: true);
}

/// <summary>
/// Deterministic on every machine (capability filter and SenderId sort), so all boxes agree on owners with no
/// negotiation round.
/// </summary>
public static class BluCoordinationCalculator
{
    /// <summary>Group B's Moon Flute delay after a burst signal (T13 Gigaflare stagger).</summary>
    public const int StaggerDelaySeconds = 30;

    /// <param name="bluRoster">Every fresh BLU toon on the bus, including self; fewer than two gives the solo fallback.</param>
    public static BluCoordinationSnapshot Compute(
        string localSenderId,
        IReadOnlyList<BluPeerCapability> bluRoster,
        uint territoryId)
    {
        if (localSenderId.Length == 0 || bluRoster.Count(p => p.SenderId.Length > 0) < 2)
            return BluCoordinationSnapshot.SelfOwnsEverything;

        var bleed = BluPartyElection.ElectOwner(bluRoster, BluCapabilities.SongOfTorment);
        var mortalFlame = BluPartyElection.ElectOwner(bluRoster, BluCapabilities.MortalFlame);
        var breath = BluPartyElection.ElectOwner(bluRoster, BluCapabilities.BreathOfMagic);
        var gobskin = BluPartyElection.ElectGobskinOwner(bluRoster);
        var cactguard = BluPartyElection.ElectOwner(bluRoster, BluCapabilities.Cactguard);

        // One toon freezes, since repeated Deep Freeze builds resistance, and one shatters. With no capable shatter
        // owner nobody freezes. The operator's pick outranks the SenderId sort for both roles.
        var shatterOwner = BluPartyElection.ElectPreferredOwner(
            bluRoster, BluCapabilities.Ultravibration, BluCapabilities.PreferredFreezeShatter);
        var freezeLead = shatterOwner == null
            ? null
            : BluPartyElection.ElectPreferredOwner(
                bluRoster, BluCapabilities.RamsVoice, BluCapabilities.PreferredFreezeShatter);

        var group = BluPartyElection.StaggerGroupFor(bluRoster, localSenderId);
        var delay = BluDutyAssignments.UsesMoonFluteStagger(territoryId) && group == 'B'
            ? StaggerDelaySeconds
            : 0;

        static string Who(string? owner, string self)
            => owner == null ? "—" : owner == self ? "me" : owner.Split('@')[0];

        return new BluCoordinationSnapshot(
            CoordinationActive: true,
            IsBleedOwner: bleed == localSenderId,
            IsMortalFlameOwner: mortalFlame == localSenderId,
            IsBreathOfMagicOwner: breath == localSenderId,
            IsGobskinOwner: gobskin == localSenderId,
            IsCactguardOwner: cactguard == localSenderId,
            StaggerGroup: group,
            MoonFluteStaggerDelaySeconds: delay,
            Summary: $"{bluRoster.Count}×BLU bleed:{Who(bleed, localSenderId)} "
                     + $"MF:{Who(mortalFlame, localSenderId)} BoM:{Who(breath, localSenderId)} "
                     + $"gob:{Who(gobskin, localSenderId)} cact:{Who(cactguard, localSenderId)} "
                     + $"frz:{Who(freezeLead, localSenderId)}→{Who(shatterOwner, localSenderId)} "
                     + $"grp:{group}{(delay > 0 ? $"+{delay}s" : "")}",
            IsFreezeLead: freezeLead == localSenderId,
            IsShatterOwner: shatterOwner == localSenderId);
    }
}

/// <summary>
/// Static bridge from the coordination bus to the Proteus rotation, because rotations read a copied configuration.
/// The plugin refreshes it every pump tick on the framework thread; modules only read. Defaults to self owning
/// everything.
/// </summary>
public static class BluCoordinationState
{
    private static BluCoordinationSnapshot _snapshot = BluCoordinationSnapshot.SelfOwnsEverything;

    /// <summary>True only when two or more fresh BLU toons share the bus.</summary>
    public static bool CoordinationActive => _snapshot.CoordinationActive;

    public static bool IsBleedOwner => _snapshot.IsBleedOwner;
    public static bool IsMortalFlameOwner => _snapshot.IsMortalFlameOwner;
    public static bool IsBreathOfMagicOwner => _snapshot.IsBreathOfMagicOwner;
    public static bool IsGobskinOwner => _snapshot.IsGobskinOwner;
    public static bool IsCactguardOwner => _snapshot.IsCactguardOwner;

    /// <summary>False when no capable shatter owner exists.</summary>
    public static bool IsFreezeLead => _snapshot.IsFreezeLead;

    /// <summary>Everyone else holds damage while a nearby enemy carries Deep Freeze.</summary>
    public static bool IsShatterOwner => _snapshot.IsShatterOwner;

    /// <summary>'A' or 'B'; B delays its Flute in stagger duties.</summary>
    public static char StaggerGroup => _snapshot.StaggerGroup;

    /// <summary>0 outside T13.</summary>
    public static int MoonFluteStaggerDelaySeconds => _snapshot.MoonFluteStaggerDelaySeconds;

    public static string Summary => _snapshot.Summary;

    /// <summary>BMR tankbuster forecast in seconds, MaxValue when none; Cactguard's trigger.</summary>
    public static float NextTankbusterInSeconds { get; set; } = float.MaxValue;

    /// <summary>Wired to <c>CoordinationBus.BroadcastBurstReady</c>; null without LAN.</summary>
    public static System.Action? SignalBurstReady { get; set; }

    private static DateTime _lastBurstFireUtc = DateTime.MinValue;

    /// <summary>Called from the bus's OnBurstFire, the synced Moon Flute start signal.</summary>
    public static void NotifyBurstFire(DateTime utcNow) => _lastBurstFireUtc = utcNow;

    /// <summary>MaxValue when none seen.</summary>
    public static double SecondsSinceBurstFire(DateTime utcNow)
        => _lastBurstFireUtc == DateTime.MinValue
            ? double.MaxValue
            : (utcNow - _lastBurstFireUtc).TotalSeconds;

    public static void Apply(in BluCoordinationSnapshot snapshot) => _snapshot = snapshot;

    public static void Reset()
    {
        _snapshot = BluCoordinationSnapshot.SelfOwnsEverything;
        NextTankbusterInSeconds = float.MaxValue;
        _lastBurstFireUtc = DateTime.MinValue;
    }
}

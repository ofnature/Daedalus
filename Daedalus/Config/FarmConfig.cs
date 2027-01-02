using System.Collections.Generic;
using System.Numerics;

namespace Daedalus.Config;

/// <summary>
/// Farm mode settings. The working farm profile is session-only (runtime state in <c>FarmModeService</c>);
/// only button visibility, tuning defaults and the saved-profile store persist here.
/// </summary>
public sealed class FarmConfig
{
    /// <summary>Show the Farm button on the main window.</summary>
    public bool ShowFarmButton { get; set; } = false;

    /// <summary>Yalms from the active spot within which mobs may be pulled.</summary>
    public float DefaultLeashRadiusYalms { get; set; } = 60f;

    /// <summary>Seconds to wait at a spot with nothing to kill before roaming to the next spot.</summary>
    public int RespawnWaitSeconds { get; set; } = 12;


    public FarmMountMode MountMode { get; set; } = FarmMountMode.Roulette;

    /// <summary>Mount sheet row id, used when <see cref="MountMode"/> is Specific. 0 = none.</summary>
    public uint SpecificMountId { get; set; }

    /// <summary>Travel legs longer than this (yalms) mount first; shorter ones walk.</summary>
    public float MountDistanceThresholdYalms { get; set; } = 40f;

    /// <summary>Yalms from the target mob's edge at which to land and dismount.</summary>
    public float DismountRangeYalms { get; set; } = 15f;

    /// <summary>
    /// Yalms around the player scanned for mobs. The object table covers about 100y in the open world, so 100 is
    /// the cap.
    /// </summary>
    public float ScanRadiusYalms { get; set; } = 50f;

    /// <summary>Fly between spots/mobs when mounted and the zone allows it.</summary>
    public bool FlyWhenPossible { get; set; } = true;

    /// <summary>Saved farm profiles. Nothing in the UI reads or writes these yet.</summary>
    public List<SavedFarmProfile> SavedProfiles { get; set; } = new();
}

/// <summary>How farm mode picks a mount for spot-to-spot travel.</summary>
public enum FarmMountMode
{
    /// <summary>Mount Roulette (General Action 9).</summary>
    Roulette = 0,

    /// <summary>A specific mount by id; falls back to Roulette when it is not unlocked.</summary>
    Specific = 1,
}

public sealed class SavedFarmProfile
{
    public string Name { get; set; } = "";
    public uint ItemId { get; set; }
    public string ItemName { get; set; } = "";
    public int TargetCount { get; set; }
    public List<uint> MobNameIds { get; set; } = new();
    public List<string> MobNames { get; set; } = new();
    public ushort TerritoryId { get; set; }
    public List<Vector3> Spots { get; set; } = new();
    public float LeashRadiusYalms { get; set; } = 60f;
}

namespace Daedalus.Services.Content;

/// <summary>Tuning overlaid on the saved configuration when auto duty config is on.</summary>
public enum EffectiveDutyProfile : byte
{
    /// <summary>No overlay.</summary>
    None = 0,

    /// <summary>4-player dungeon or Trust.</summary>
    Dungeon,

    /// <summary>8-player trial.</summary>
    Trial,

    /// <summary>8-player raid.</summary>
    Raid,

    /// <summary>Savage, extreme or ultimate.</summary>
    HighEndRaid,
}

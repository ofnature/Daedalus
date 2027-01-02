namespace Daedalus.Timeline.Models;

public enum TimelineEntryType : byte
{
    Ability = 0,

    Raidwide = 1,

    TankBuster = 2,

    Phase = 3,

    /// <summary>Not displayed; used only for timeline alignment.</summary>
    Sync = 4,

    Cast = 5,

    Enrage = 6,

    Adds = 7,

    Movement = 8,

    Stack = 9,

    Spread = 10,
}

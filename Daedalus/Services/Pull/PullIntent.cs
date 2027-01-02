namespace Daedalus.Services.Pull;

public enum PullIntent
{
    None = 0,

    /// <summary>The player means to pull; combat has not started.</summary>
    Imminent = 1,

    /// <summary>The first moments of combat.</summary>
    Active = 2,
}

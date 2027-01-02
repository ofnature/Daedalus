namespace Daedalus.Config;

/// <summary>
/// Which plugin handles boss mechanics: dodging and the safe-to-cast check before hard casts.
/// Only one may drive: two engines steering one character cancel each other out.
/// </summary>
public enum BossHandling
{
    /// <summary>BossMod Reborn.</summary>
    BossMod = 0,

    /// <summary>Minerva dodges on its own; Daedalus leaves BMR's AI preset alone and asks Minerva per action.</summary>
    Minerva = 1,
}

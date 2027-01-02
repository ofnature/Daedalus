namespace Daedalus.Config;

/// <summary>
/// Holding the bound modifier keys overrides burst-pooling decisions. Off by default: Shift and Ctrl are
/// held while typing and for game keybinds.
/// </summary>
public sealed class InputConfig
{
    public bool EnableModifierOverrides { get; set; } = false;

    /// <summary>Held: bypass burst pooling and phase-transition holds, spend cooldowns and gauge at once.</summary>
    public ModifierKey BurstOverrideKey { get; set; } = ModifierKey.Shift;

    /// <summary>Held: force burst pooling on, holding cooldowns and gauge.</summary>
    public ModifierKey ConservativeOverrideKey { get; set; } = ModifierKey.Control;
}

public enum ModifierKey
{
    None = 0,
    Shift = 1,
    Control = 2,
    Alt = 3,
}

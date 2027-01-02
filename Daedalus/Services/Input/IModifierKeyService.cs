namespace Daedalus.Services.Input;

/// <summary>
/// Held modifier keys: the burst key skips burst pooling, the conservative key forces it on.
/// </summary>
public interface IModifierKeyService
{
    /// <summary>
    /// Call once per frame.
    /// </summary>
    void Update();

    bool IsBurstOverride { get; }

    bool IsConservativeOverride { get; }
}

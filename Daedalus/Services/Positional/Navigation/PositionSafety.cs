namespace Daedalus.Services.Positional.Navigation;

/// <summary>Safety of a stand position; callers treat <see cref="Unknown"/> as <see cref="Safe"/>.</summary>
public enum PositionSafety
{
    Safe,
    Unsafe,
    Imminent,
    Unknown,
}

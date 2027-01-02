namespace Daedalus.Services.Positional.Navigation;

/// <summary>Positional vNav repositioning; any failed constraint skips the move without stalling the rotation.</summary>
public interface IPositionalMovementService
{
    PositionalMovementState State { get; }

    void Update(in PositionalMovementUpdateRequest request);

    void Cancel(string reason);
}

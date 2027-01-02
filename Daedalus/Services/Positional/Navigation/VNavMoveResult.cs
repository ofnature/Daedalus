namespace Daedalus.Services.Positional.Navigation;

public enum VNavMoveResult
{
    Queued,
    Busy,
    NavmeshNotReady,
    PluginUnavailable,

    /// <summary>Denied by the <see cref="MovementArbiter"/>.</summary>
    Suppressed,
}

namespace Daedalus.Rotation.Common.Modules;

public interface IPrePullCandidate
{
    /// <summary>True if an action fired; the caller then treats this frame's oGCD slot as spent.</summary>
    bool TryDispatch(uint jobId, IRotationContext context);
}

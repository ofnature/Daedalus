namespace Daedalus.Rotation.Common;

public interface ITankRotationModule<TContext> : IRotationModule<TContext>
    where TContext : ITankRotationContext
{
}

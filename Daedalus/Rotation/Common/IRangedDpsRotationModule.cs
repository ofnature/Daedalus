namespace Daedalus.Rotation.Common;

public interface IRangedDpsRotationModule<TContext> : IRotationModule<TContext>
    where TContext : IRangedDpsRotationContext
{
}

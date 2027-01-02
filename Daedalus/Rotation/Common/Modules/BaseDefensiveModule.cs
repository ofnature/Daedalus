namespace Daedalus.Rotation.Common.Modules;

public abstract class BaseDefensiveModule<TContext> : IHealerRotationModule<TContext>
    where TContext : IHealerRotationContext
{
    public virtual int Priority => 20;
    public virtual string Name => "Defensive";

    #region Abstract Methods - Must be implemented by job-specific modules

    protected abstract void SetDefensiveState(TContext context, string state);

    protected abstract void SetPlannedAction(TContext context, string action);

    #endregion

    #region Virtual Methods - Can be overridden for job-specific behavior

    protected virtual bool TryJobSpecificDefensives(TContext context, bool isMoving) => false;

    /// <summary>Used only for the idle debug line; the default reports a full-health party.</summary>
    protected virtual (float avgHpPercent, float lowestHpPercent, int injuredCount) GetPartyHealthMetrics(TContext context)
    {
        return (1f, 1f, 0);
    }

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (!context.InCombat)
            return false;

        if (!context.CanExecuteOgcd)
            return false;

        if (TryJobSpecificDefensives(context, isMoving))
            return true;

        var (avgHp, _, injuredCount) = GetPartyHealthMetrics(context);
        SetDefensiveState(context, $"Idle (avg HP {avgHp:P0}, {injuredCount} injured)");

        return false;
    }

    public virtual void UpdateDebugState(TContext context)
    {
    }
}

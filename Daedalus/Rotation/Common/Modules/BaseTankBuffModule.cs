using Daedalus.Models.Action;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>Shared tank buffs: tank stance, then job burst buffs and resource generators.</summary>
public abstract class BaseTankBuffModule<TContext> : ITankRotationModule<TContext>
    where TContext : ITankRotationContext
{
    public virtual int Priority => 20;
    public virtual string Name => "Buff";

    #region Abstract Methods - Must be implemented by job-specific modules

    protected abstract ActionDefinition GetTankStanceAction();

    protected abstract bool HasJobTankStance(TContext context);

    protected abstract void SetBuffState(TContext context, string state);

    protected abstract void SetPlannedAction(TContext context, string action);

    #endregion

    #region Virtual Methods - Can be overridden for job-specific behavior

    protected virtual bool IsAutoTankStanceEnabled(TContext context)
        => context.Configuration.Tank.AutoTankStance;

    protected virtual bool IsDamageEnabled(TContext context)
        => context.Configuration.Tank.EnableDamage;

    protected virtual bool TryJobSpecificBuffs(TContext context) => false;

    protected virtual bool TryJobSpecificResourceGeneration(TContext context) => false;

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (!context.InCombat)
        {
            SetBuffState(context, "Not in combat");
            return false;
        }

        if (!context.CanExecuteOgcd)
            return false;

        // Stance runs even with damage disabled.
        if (TryTankStance(context))
            return true;

        if (!IsDamageEnabled(context))
        {
            SetBuffState(context, "Damage disabled");
            return false;
        }

        if (TryJobSpecificBuffs(context))
            return true;

        if (TryJobSpecificResourceGeneration(context))
            return true;

        return false;
    }

    public virtual void UpdateDebugState(TContext context)
    {
    }

    #region Protected Implementation Methods

    protected virtual bool TryTankStance(TContext context)
    {
        var player = context.Player;
        var stanceAction = GetTankStanceAction();

        if (player.Level < stanceAction.MinLevel)
            return false;

        if (!IsAutoTankStanceEnabled(context))
        {
            SetBuffState(context, "AutoTankStance disabled");
            return false;
        }

        if (HasJobTankStance(context))
            return false;

        if (!context.ActionService.IsActionReady(stanceAction.ActionId))
            return false;

        if (context.ActionService.ExecuteOgcd(stanceAction, player.GameObjectId))
        {
            SetPlannedAction(context, stanceAction.Name);
            SetBuffState(context, $"Enabling {stanceAction.Name}");
            return true;
        }

        return false;
    }

    #endregion
}

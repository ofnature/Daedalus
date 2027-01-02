namespace Daedalus.Rotation.Common.Modules;

/// <summary>Shared healer buffs: job buffs, then Lucid Dreaming, then job utilities.</summary>
public abstract class BaseBuffModule<TContext> : IHealerRotationModule<TContext>
    where TContext : IHealerRotationContext
{
    public virtual int Priority => 30;
    public virtual string Name => "Buffs";

    #region Abstract Methods - Must be implemented by job-specific modules

    protected abstract void SetLucidState(TContext context, string state);

    protected abstract void SetPlannedAction(TContext context, string action);

    protected abstract bool IsLucidDreamingEnabled(TContext context);

    protected abstract Models.Action.ActionDefinition GetLucidDreamingAction();

    protected abstract bool HasLucidDreaming(TContext context);

    /// <summary>MP fraction (0 to 1) below which Lucid Dreaming is used.</summary>
    protected abstract float GetLucidDreamingThreshold(TContext context);

    #endregion

    #region Virtual Methods - Can be overridden for job-specific behavior

    protected virtual bool RequiresCombat => false;

    /// <summary>Tried before Lucid Dreaming.</summary>
    protected virtual bool TryJobSpecificBuffs(TContext context, bool isMoving) => false;

    /// <summary>Tried after Lucid Dreaming.</summary>
    protected virtual bool TryJobSpecificUtilities(TContext context, bool isMoving) => false;

    protected virtual bool ShouldUseLucidDreaming(TContext context)
    {
        var player = context.Player;
        var mpPercent = player.MaxMp > 0 ? (float)player.CurrentMp / player.MaxMp : 1f;
        return mpPercent < GetLucidDreamingThreshold(context);
    }

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (RequiresCombat && !context.InCombat)
            return false;

        if (!context.CanExecuteOgcd)
            return false;

        if (TryJobSpecificBuffs(context, isMoving))
            return true;

        if (TryLucidDreaming(context))
            return true;

        if (TryJobSpecificUtilities(context, isMoving))
            return true;

        return false;
    }

    public virtual void UpdateDebugState(TContext context)
    {
    }

    #region Protected Implementation Methods

    protected virtual bool TryLucidDreaming(TContext context)
    {
        var player = context.Player;
        var lucidAction = GetLucidDreamingAction();

        if (!IsLucidDreamingEnabled(context))
            return false;

        if (player.Level < lucidAction.MinLevel)
            return false;

        if (!context.ActionService.IsActionReady(lucidAction.ActionId))
            return false;

        if (HasLucidDreaming(context))
            return false;

        if (!ShouldUseLucidDreaming(context))
            return false;

        if (context.ActionService.ExecuteOgcd(lucidAction, player.GameObjectId))
        {
            SetPlannedAction(context, lucidAction.Name);
            SetLucidState(context, "Lucid Dreaming");
            return true;
        }

        return false;
    }

    #endregion
}

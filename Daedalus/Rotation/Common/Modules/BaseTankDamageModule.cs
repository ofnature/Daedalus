using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>Shared tank damage: melee target first, then gap closer or ranged attack on a target within 20y.</summary>
public abstract class BaseTankDamageModule<TContext> : IRotationModule<TContext>
    where TContext : ITankRotationContext
{
    public virtual int Priority => 30;
    public virtual string Name => "Damage";

    #region Abstract Methods — job-specific overrides

    /// <summary>The job's basic combo starter, used for the game's melee range check.</summary>
    protected abstract uint GetMeleeRangeCheckActionId();

    protected abstract bool TryGapCloser(TContext context, IBattleChara target);

    protected abstract bool TryRangedAttack(TContext context, IBattleChara target);

    protected abstract bool TryOgcdDamage(TContext context, IBattleChara target, int enemyCount);

    protected abstract bool TryGcdDamage(TContext context, IBattleChara target, int enemyCount, bool isMoving);

    protected abstract void SetDamageState(TContext context, string state);

    protected abstract void SetEnemyPackCounts(TContext context, EnemyPackCounts counts);

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (!context.Configuration.Tank.EnableDamage)
        {
            SetDamageState(context, "Disabled");
            return false;
        }

        if (!context.InCombat)
        {
            SetDamageState(context, "Not in combat");
            return false;
        }

        if (context.TargetingService.IsDamageTargetingPaused())
        {
            SetDamageState(context, "Paused (no target)");
            return false;
        }

        if (context.Configuration.Targeting.SuppressDamageOnForcedMovement
            && PlayerSafetyHelper.IsForcedMovementActive(context.Player))
        {
            SetDamageState(context, "Paused (forced movement)");
            return false;
        }

        var player = context.Player;

        var target = context.TargetingService.FindEnemyForAction(
            context.Configuration.Targeting.EnemyStrategy,
            GetMeleeRangeCheckActionId(),
            player);

        var engageTarget = target ?? context.TargetingService.FindEnemy(
            context.Configuration.Targeting.EnemyStrategy,
            20f,
            player);

        if (engageTarget == null)
        {
            SetDamageState(context, "No target");
            return false;
        }

        if (target == null)
        {
            if (context.CanExecuteOgcd && TryGapCloser(context, engageTarget))
                return true;
            if (context.CanExecuteGcd && TryRangedAttack(context, engageTarget))
                return true;

            SetDamageState(context, "Target out of melee range");
            return false;
        }

        var pack = EnemyPackDebugHelper.Count(context.TargetingService, 5f, player);
        SetEnemyPackCounts(context, pack);
        var enemyCount = pack.AoeRange;

        if (context.CanExecuteOgcd)
        {
            if (TryOgcdDamage(context, target, enemyCount))
                return true;
        }

        if (!context.CanExecuteGcd)
        {
            SetDamageState(context, "GCD not ready");
            return false;
        }

        if (TryGcdDamage(context, target, enemyCount, isMoving))
            return true;

        SetDamageState(context, "No action available");
        return false;
    }

    public virtual void UpdateDebugState(TContext context) { }

    #region Utility Methods

    protected bool ExecuteGcdWithDebug(TContext context, ActionDefinition action, ulong targetId, string? stateOverride = null)
    {
        if (context.ActionService.ExecuteGcd(action, targetId))
        {
            SetDamageState(context, stateOverride ?? action.Name);
            return true;
        }
        return false;
    }

    protected bool ExecuteOgcdWithDebug(TContext context, ActionDefinition action, ulong targetId, string? stateOverride = null)
    {
        if (context.ActionService.ExecuteOgcd(action, targetId))
        {
            SetDamageState(context, stateOverride ?? action.Name);
            return true;
        }
        return false;
    }

    #endregion
}

using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>Shared healer damage: DoT upkeep, AoE, single-target filler.</summary>
public abstract class BaseDamageModule<TContext> : IHealerRotationModule<TContext>
    where TContext : IHealerRotationContext
{
    public virtual int Priority => 50;
    public virtual string Name => "Damage";

    #region Abstract Properties - Must be implemented by job-specific modules

    protected abstract bool IsDamageEnabled(TContext context);

    protected abstract bool IsDoTEnabled(TContext context);

    protected abstract bool IsAoEDamageEnabled(TContext context);

    protected abstract int AoEMinTargets(TContext context);

    /// <summary>Seconds.</summary>
    protected abstract float DoTRefreshThreshold(TContext context);

    #endregion

    #region Abstract Methods - Must be implemented by job-specific modules

    protected abstract uint GetDoTStatusId(TContext context);

    protected abstract ActionDefinition? GetDoTAction(TContext context);

    protected abstract ActionDefinition? GetAoEDamageAction(TContext context);

    protected abstract ActionDefinition GetSingleTargetAction(TContext context, bool isMoving);

    protected abstract void SetDpsState(TContext context, string state);

    protected abstract void SetAoEDpsState(TContext context, string state);

    protected abstract void SetAoEDpsEnemyCount(TContext context, int count);

    protected abstract void SetAoEDpsEngagedCount(TContext context, int count);

    protected abstract void SetPlannedAction(TContext context, string action);

    #endregion

    #region Virtual Methods - Can be overridden for job-specific behavior

    /// <summary>When false, an executed action does not stop lower-priority modules.</summary>
    protected virtual bool BlocksOnExecution => true;

    protected virtual bool TryOgcdDamage(TContext context) => false;

    /// <summary>Job-specific GCDs tried before DoT upkeep.</summary>
    protected virtual bool TrySpecialDamage(TContext context, bool isMoving) => false;

    protected virtual bool CanDoT(TContext context, bool isMoving) => !isMoving;

    protected virtual bool CanSingleTarget(TContext context, bool isMoving) => !isMoving;

    protected bool ShouldBlockCastForMechanic(TContext context, float castTime)
        => MechanicCastGate.ShouldBlock(context, castTime);

    /// <summary>Instant damage while moving.</summary>
    protected virtual bool TryMovementDamage(TContext context) => false;

    protected virtual bool IsActionEnabled(TContext context, ActionDefinition action) => true;

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (!context.InCombat)
        {
            SetDpsState(context, "Not in combat");
            return false;
        }

        // Gaze safety: pause damage only; healing uses party targeting and keeps running.
        if (context.TargetingService.IsDamageTargetingPaused())
        {
            SetDpsState(context, "Paused (no target)");
            return false;
        }

        // Cast-time GCDs fail every frame under March or Confusion.
        if (context.Configuration.Targeting.SuppressDamageOnForcedMovement
            && PlayerSafetyHelper.IsForcedMovementActive(context.Player))
        {
            SetDpsState(context, "Paused (forced movement)");
            return false;
        }

        if (context.CanExecuteOgcd)
        {
            if (TryOgcdDamage(context))
                return BlocksOnExecution;
        }

        if (context.CanExecuteGcd)
        {
            if (TrySpecialDamage(context, isMoving))
                return BlocksOnExecution;

            if (CanDoT(context, isMoving) && TryDoT(context))
                return BlocksOnExecution;

            if (TryAoEDamage(context))
                return BlocksOnExecution;

            if (CanSingleTarget(context, isMoving) && TrySingleTargetDamage(context, isMoving))
                return BlocksOnExecution;

            if (isMoving && TryMovementDamage(context))
                return BlocksOnExecution;
        }

        return false;
    }

    public virtual void UpdateDebugState(TContext context)
    {
    }

    #region Protected Implementation Methods

    protected virtual bool TryDoT(TContext context)
    {
        if (!IsDoTEnabled(context))
            return false;

        var dotAction = GetDoTAction(context);
        if (dotAction == null)
            return false;

        // With enough enemies for AoE, the AoE GCD beats a single-target DoT.
        if (IsAoEDamageEnabled(context))
        {
            var aoeAction = GetAoEDamageAction(context);
            if (aoeAction != null)
            {
                var pack = context.TargetingService.CountEnemyPack(aoeAction.Radius, context.Player);
                if (pack.AoeRange >= AoEMinTargets(context))
                {
                    SetDpsState(context, $"DoT: skipped ({pack.AoeRange} enemies, AoE preferred)");
                    return false;
                }
            }
        }

        var dotCastTime = context.HasSwiftcast ? 0f : dotAction.CastTime;
        if (ShouldBlockCastForMechanic(context, dotCastTime))
        {
            SetDpsState(context, "DoT: " + MechanicCastGate.FormatBlockedState(context, dotCastTime));
            return false;
        }

        var dotStatusId = GetDoTStatusId(context);
        if (dotStatusId == 0)
            return false;

        var target = context.TargetingService.FindEnemyNeedingDot(
            dotStatusId,
            DoTRefreshThreshold(context),
            dotAction.Range,
            context.Player);

        if (target == null)
        {
            SetDpsState(context, "DoT: no target");
            return false;
        }

        if (!IsActionEnabled(context, dotAction))
            return false;

        if (context.ActionService.ExecuteGcd(dotAction, target.GameObjectId))
        {
            SetPlannedAction(context, dotAction.Name);
            SetDpsState(context, "DoT");
            return true;
        }

        SetDpsState(context, $"DoT rejected: {dotAction.Name}");
        return false;
    }

    protected virtual bool TryAoEDamage(TContext context)
    {
        if (!IsAoEDamageEnabled(context))
            return false;

        var aoeAction = GetAoEDamageAction(context);
        if (aoeAction == null)
            return false;

        if (!IsActionEnabled(context, aoeAction))
            return false;

        var aoeCastTime = context.HasSwiftcast ? 0f : aoeAction.CastTime;
        if (ShouldBlockCastForMechanic(context, aoeCastTime))
        {
            SetAoEDpsState(context, MechanicCastGate.FormatBlockedState(context, aoeCastTime));
            return false;
        }

        var pack = context.TargetingService.CountEnemyPack(aoeAction.Radius, context.Player);
        SetAoEDpsEnemyCount(context, pack.AoeRange);
        SetAoEDpsEngagedCount(context, pack.Engaged);

        var minTargets = AoEMinTargets(context);
        if (pack.AoeRange < minTargets)
        {
            SetAoEDpsState(context, $"{pack.AoeRange} < {minTargets} min");
            return false;
        }

        var targetId = aoeAction.TargetType == ActionTargetType.Self
            ? context.Player.GameObjectId
            : FindBestAoETarget(context, aoeAction);

        if (targetId == 0)
            return false;

        if (context.ActionService.ExecuteGcd(aoeAction, targetId))
        {
            SetPlannedAction(context, aoeAction.Name);
            SetDpsState(context, $"AoE ({pack.AoeRange} targets)");
            SetAoEDpsState(context, $"{pack.AoeRange} enemies");
            return true;
        }

        return false;
    }

    protected virtual bool TrySingleTargetDamage(TContext context, bool isMoving)
    {
        if (!IsDamageEnabled(context))
        {
            SetDpsState(context, "Damage disabled");
            return false;
        }

        var action = GetSingleTargetAction(context, isMoving);
        if (!IsActionEnabled(context, action))
        {
            SetDpsState(context, $"Action disabled: {action.Name}");
            return false;
        }

        var stCastTime = context.HasSwiftcast ? 0f : action.CastTime;
        if (ShouldBlockCastForMechanic(context, stCastTime))
        {
            SetDpsState(context, MechanicCastGate.FormatBlockedState(context, stCastTime));
            return false;
        }

        var target = context.TargetingService.FindEnemy(
            context.Configuration.Targeting.EnemyStrategy,
            action.Range,
            context.Player);

        if (target == null)
        {
            SetDpsState(context, "No enemy found");
            return false;
        }

        if (context.ActionService.ExecuteGcd(action, target.GameObjectId))
        {
            SetPlannedAction(context, action.Name);
            SetDpsState(context, action.Name);
            return true;
        }

        SetDpsState(context, $"GCD rejected: {action.Name}");
        return false;
    }

    protected virtual ulong FindBestAoETarget(TContext context, ActionDefinition aoeAction)
    {
        var (target, _) = context.TargetingService.FindBestAoETarget(
            aoeAction.Radius,
            aoeAction.Range,
            context.Player);

        return target?.GameObjectId ?? 0;
    }

    #endregion
}

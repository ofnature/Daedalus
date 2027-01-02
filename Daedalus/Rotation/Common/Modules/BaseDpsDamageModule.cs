using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services;
using Daedalus.Services.Targeting;

namespace Daedalus.Rotation.Common.Modules;

public abstract class BaseDpsDamageModule<TContext> : IRotationModule<TContext>
    where TContext : IRotationContext
{
    protected readonly IBurstWindowService? BurstWindowService;

    private readonly ISmartAoEService? _smartAoEService;

    protected BaseDpsDamageModule(IBurstWindowService? burstWindowService = null, ISmartAoEService? smartAoEService = null)
    {
        BurstWindowService = burstWindowService;
        _smartAoEService = smartAoEService;
    }

    public virtual int Priority => 30;

    public virtual string Name => "Damage";

    /// <summary>Refreshed from GetConfiguredAoEThreshold on each TryExecute.</summary>
    private int _currentAoeThreshold = 3;

    protected int AoeThreshold => _currentAoeThreshold;

    #region Abstract Methods - Must be implemented by job-specific modules

    /// <summary>Yalms.</summary>
    protected abstract float GetTargetingRange();

    /// <summary>Yalms, radius for counting enemies for AoE decisions.</summary>
    protected abstract float GetAoECountRange();

    protected abstract bool TryOgcdDamage(TContext context, IBattleChara target, int enemyCount);

    protected abstract bool TryGcdDamage(TContext context, IBattleChara target, int enemyCount, bool isMoving);

    protected abstract void SetDamageState(TContext context, string state);

    protected abstract void SetEnemyPackCounts(TContext context, EnemyPackCounts counts);

    protected abstract void SetPlannedAction(TContext context, string action);

    #endregion

    #region Burst Window Helpers

    protected bool IsInBurst => BurstWindowService?.IsInBurstWindow == true;

    /// <summary>Burst starts within <paramref name="thresholdSeconds"/> and is not active yet.</summary>
    protected bool ShouldHoldForBurst(float thresholdSeconds = 8f) =>
        BurstWindowService?.IsBurstImminent(thresholdSeconds) == true && !IsInBurst;

    #endregion

    #region Virtual Methods - Can be overridden for customization

    /// <summary>When false, the enemy count is passed as 0 so every AoE branch is skipped.</summary>
    protected virtual bool IsAoEEnabled(TContext context) => true;

    protected virtual int GetConfiguredAoEThreshold(TContext context) => 3;

    /// <summary>Returns false to abort the damage pass.</summary>
    protected virtual bool PreExecuteChecks(TContext context)
    {
        return context.InCombat;
    }

    /// <summary>Action id for the game's range and line-of-sight check; 0 uses distance instead.</summary>
    protected virtual uint GetRangeCheckActionId() => 0;

    protected virtual IBattleChara? AcquireTarget(TContext context)
    {
        var actionId = GetRangeCheckActionId();
        if (actionId != 0)
            return context.TargetingService.FindEnemyForAction(
                context.Configuration.Targeting.EnemyStrategy,
                actionId,
                context.Player);

        return context.TargetingService.FindEnemy(
            context.Configuration.Targeting.EnemyStrategy,
            GetTargetingRange(),
            context.Player);
    }

    protected virtual void OnNoActionAvailable(TContext context)
    {
        SetDamageState(context, "No action available");
    }

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (!PreExecuteChecks(context))
        {
            SetDamageState(context, "Not in combat");
            return false;
        }

        if (context.TargetingService.IsDamageTargetingPaused())
        {
            SetDamageState(context, "Paused (no target)");
            return false;
        }

        // Cast-time GCDs fail every frame under March or Confusion; buffs can still weave.
        if (context.Configuration.Targeting.SuppressDamageOnForcedMovement
            && PlayerSafetyHelper.IsForcedMovementActive(context.Player))
        {
            SetDamageState(context, "Paused (forced movement)");
            return false;
        }

        var target = AcquireTarget(context);
        if (target == null)
        {
            SetDamageState(context, "No target");
            return false;
        }

        _currentAoeThreshold = GetConfiguredAoEThreshold(context);
        var pack = EnemyPackDebugHelper.Count(context.TargetingService, GetAoECountRange(), context.Player);
        SetEnemyPackCounts(context, pack);
        var enemyCount = IsAoEEnabled(context) ? pack.AoeRange : 0;

        if (enemyCount > 0)
            UpdateSmartAoE(context, target, pack.AoeRange);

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

        OnNoActionAvailable(context);
        return false;
    }

    public virtual void UpdateDebugState(TContext context)
    {
    }

    #region Protected Utility Methods

    protected bool ShouldUseAoE(int enemyCount) => enemyCount >= AoeThreshold;

    protected bool ExecuteGcdWithDebug(TContext context, Models.Action.ActionDefinition action, ulong targetId, string? stateOverride = null)
    {
        // Directional AoEs target the chosen enemy so the auto-face aims the cone or line.
        var svc = _smartAoEService;
        if (_lastSmartAoETargetId.HasValue && svc != null && svc.IsDirectionalAoE(action.ActionId))
        {
            if (context.ActionService.ExecuteDirectionalGcd(action, _lastSmartAoETargetId.Value))
            {
                SetPlannedAction(context, action.Name);
                SetDamageState(context, stateOverride ?? $"{action.Name} (smart target)");
                _lastSmartAoETargetId = null;
                return true;
            }
        }

        if (context.ActionService.ExecuteGcd(action, targetId))
        {
            SetPlannedAction(context, action.Name);
            SetDamageState(context, stateOverride ?? action.Name);
            return true;
        }
        return false;
    }

    protected bool ExecuteOgcdWithDebug(TContext context, Models.Action.ActionDefinition action, ulong targetId, string? stateOverride = null)
    {
        if (context.ActionService.ExecuteOgcd(action, targetId))
        {
            SetPlannedAction(context, action.Name);
            SetDamageState(context, stateOverride ?? action.Name);
            return true;
        }
        return false;
    }

    #endregion

    #region Smart AoE Integration

    /// <summary>Next directional AoE the rotation plans to use, 0 when none.</summary>
    protected virtual uint GetNextDirectionalAoEActionId(TContext context, IBattleChara target, int enemyCount) => 0;

    private uint _lastSmartAoEActionId;
    private ulong? _lastSmartAoETargetId;
    // BaseRotation runs every module twice per frame (oGCD and GCD pass); this keeps the prediction recorded once.
    private ulong _smartAoELastFrame = ulong.MaxValue;

    protected void UpdateSmartAoE(TContext context, IBattleChara target, int enemyCount)
    {
        // FrameCache is null in tests with a mocked context.
        if (context.FrameCache != null)
        {
            var currentFrame = context.FrameCache.FrameNumber;
            if (currentFrame == _smartAoELastFrame) return;
            _smartAoELastFrame = currentFrame;
        }

        var svc = _smartAoEService;
        if (svc == null) return;

        var actionId = GetNextDirectionalAoEActionId(context, target, enemyCount);

        if (actionId == 0)
        {
            _lastSmartAoEActionId = 0;
            _lastSmartAoETargetId = null;
            return;
        }

        if (!svc.IsDirectionalAoE(actionId)) return;

        var isNewAction = actionId != _lastSmartAoEActionId;
        _lastSmartAoEActionId = actionId;

        var result = svc.FindBestAoETarget(actionId, GetTargetingRange(), context.Player, recordPrediction: isNewAction);

        _lastSmartAoETargetId = result.Target != null ? result.Target.GameObjectId : null;
    }

    #endregion
}

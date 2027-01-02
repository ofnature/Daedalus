using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Models.Action;
using Daedalus.Services.Party;

namespace Daedalus.Rotation.Common.Modules;

/// <summary>Shared healer raise logic: Swiftcast raise, hardcast raise, and cross-instance reservation.</summary>
public abstract class BaseResurrectionModule<TContext> : IHealerRotationModule<TContext>
    where TContext : IHealerRotationContext
{
    public virtual int Priority => 5;
    public virtual string Name => "Resurrection";

    #region Abstract Properties - Must be implemented by job-specific modules

    protected abstract ActionDefinition RaiseAction { get; }

    protected abstract ActionDefinition SwiftcastAction { get; }

    protected abstract int RaiseMpCost { get; }

    #endregion

    #region Abstract Methods - Must be implemented by job-specific modules

    protected abstract IBattleChara? FindDeadPartyMemberNeedingRaise(TContext context);

    protected abstract bool HasSwiftcast(TContext context);

    protected abstract void SetRaiseState(TContext context, string state);

    protected static string DescribeMissingRaiseTarget(
        float? nearestDeadDistance, float raiseRangeYalms, bool resurrectionBlocked = false)
        => RaiseTargetDescription.Describe(nearestDeadDistance, raiseRangeYalms, resurrectionBlocked);

    private string? _lastLoggedRaiseState;

    /// <summary>Sets the job's raise state and reports it to the Revive tab; use this, not SetRaiseState.</summary>
    private void ReportRaiseState(TContext context, string state)
    {
        SetRaiseState(context, state);
        Daedalus.Services.Diagnostics.ReviveDiagnostics.Report(
            Daedalus.Services.Diagnostics.ReviveSource.HealerRaise, state);
    }

    /// <summary>
    /// Logs raise-state transitions to the Debug Log. Resting states must be skipped before the dedupe
    /// key is touched: two different resting states are written every frame, so storing them would log
    /// every frame. They clear the key, so a raise need after a lull still logs.
    /// </summary>
    protected void LogRaiseState(string state)
    {
        var (shouldLog, nextKey) = RaiseStateLogPolicy.Decide(state, _lastLoggedRaiseState);
        _lastLoggedRaiseState = nextKey;

        if (!shouldLog)
            return;

        Daedalus.Rotation.Base.RotationServices.DebugLog?.Log(
            Daedalus.Services.Debug.DebugLogCategory.Action,
            Daedalus.Services.Debug.DebugLogSeverity.Info,
            $"Raise: {state}");
    }

    protected abstract void SetRaiseTarget(TContext context, string target);

    protected abstract void SetPlanningState(TContext context, string state);

    protected abstract void SetPlannedAction(TContext context, string action);

    /// <summary>Null when party coordination is unsupported or disabled.</summary>
    protected abstract IPartyCoordinationService? GetPartyCoordinationService(TContext context);

    #endregion

    #region Virtual Methods - Can be overridden for job-specific behavior

    /// <summary>For a buff cast before the raise, such as Thin Air on WHM.</summary>
    protected virtual bool ShouldWaitForPreRaiseBuff(TContext context) => false;

    protected virtual string GetRaiseSuccessNote(TContext context, bool hasSwiftcast)
    {
        return hasSwiftcast ? " (Swiftcast)" : "";
    }

    /// <summary>Called after a raise executes.</summary>
    protected virtual void RecordRaiseTraining(TContext context, string targetName, bool hasSwiftcast, bool isHardcast)
    {
    }

    #endregion

    public virtual bool TryExecute(TContext context, bool isMoving)
    {
        if (context.CanExecuteOgcd && TrySwiftcastForRaise(context))
            return true;

        if (context.CanExecuteGcd && TryExecuteRaise(context, isMoving))
        {
            SetPlanningState(context, "Raise");
            return true;
        }

        return false;
    }

    public virtual void UpdateDebugState(TContext context)
    {
        var deadMember = FindDeadPartyMemberNeedingRaise(context);

        if (deadMember != null)
        {
            var partyCoord = GetPartyCoordinationService(context);
            if (partyCoord?.IsRaiseTargetReservedByOther((uint)deadMember.GameObjectId) == true)
            {
                ReportRaiseState(context, "Reserved by other");
            }
            else
            {
                ReportRaiseState(context, "Dead member found");
            }
            SetRaiseTarget(context, deadMember.Name?.TextValue ?? "Unknown");
        }
        else
        {
            ReportRaiseState(context, "None needed");
            SetRaiseTarget(context, "");
        }
    }

    #region Protected Implementation Methods

    protected virtual bool TryExecuteRaise(TContext context, bool isMoving)
    {
        var config = context.Configuration;
        var player = context.Player;

        if (!config.Resurrection.EnableRaise)
        {
            ReportRaiseState(context, "Disabled");
            return false;
        }

        if (player.Level < RaiseAction.MinLevel)
        {
            ReportRaiseState(context, $"Level {player.Level} < {RaiseAction.MinLevel}");
            return false;
        }

        var mpPercent = (float)player.CurrentMp / player.MaxMp;
        if (mpPercent < config.Resurrection.RaiseMpThreshold)
        {
            ReportRaiseState(context, $"MP {mpPercent:P0} < {config.Resurrection.RaiseMpThreshold:P0}");
            return false;
        }

        if (player.CurrentMp < RaiseMpCost)
        {
            ReportRaiseState(context, $"MP {player.CurrentMp} < {RaiseMpCost}");
            return false;
        }

        var target = FindDeadPartyMemberNeedingRaise(context);
        if (target is null)
        {
            ReportRaiseState(context, "No target");
            SetRaiseTarget(context, "None");
            return false;
        }

        var targetName = target.Name?.TextValue ?? "Unknown";
        SetRaiseTarget(context, targetName);

        var partyCoord = GetPartyCoordinationService(context);
        if (partyCoord?.IsRaiseTargetReservedByOther((uint)target.GameObjectId) == true)
        {
            ReportRaiseState(context, "Reserved by other");
            return false;
        }

        var hasSwiftcast = HasSwiftcast(context);

        if (hasSwiftcast)
        {
            if (ShouldWaitForPreRaiseBuff(context))
            {
                ReportRaiseState(context, "Waiting for buff");
                return false;
            }

            if (partyCoord?.ReserveRaiseTarget((uint)target.GameObjectId, RaiseAction.ActionId, 0, usingSwiftcast: true) == false)
            {
                ReportRaiseState(context, "Failed to reserve");
                return false;
            }

            ReportRaiseState(context, "Swiftcast Raise");
            var success = context.ActionService.ExecuteGcd(RaiseAction, target.GameObjectId);
            if (success)
            {
                var note = GetRaiseSuccessNote(context, hasSwiftcast: true);
                SetPlannedAction(context, $"{RaiseAction.Name}{note}");
                RecordRaiseTraining(context, targetName, hasSwiftcast: true, isHardcast: false);
            }
            else
            {
                partyCoord?.ClearRaiseReservation((uint)target.GameObjectId);
            }
            return success;
        }

        // Movement is held for a hardcast: BMR AI's micro-follow would otherwise keep isMoving true all fight.
        if (config.Resurrection.AllowHardcastRaise)
        {
            var swiftcastCooldown = context.ActionService.GetCooldownRemaining(SwiftcastAction.ActionId);

            // oGCD dispatch is combat-gated, so out of combat Swiftcast can never come up.
            var canWaitForSwiftcast = context.InCombat
                && swiftcastCooldown <= RaiseModePolicy.SwiftcastWaitThresholdSeconds(config.Resurrection.RaiseMode);
            // The cast hold pauses BMR dodging for 8s, so do not start it on unsafe ground or when too hurt.
            // Without BMR, QueryPositionSafety reports Safe.
            if (!canWaitForSwiftcast && context.InCombat)
            {
                var casterHpPct = player.MaxHp > 0 ? (float)player.CurrentHp / player.MaxHp : 1f;
                if (casterHpPct < 0.40f)
                {
                    ReportRaiseState(context, $"Too hurt to hardcast ({casterHpPct:P0})");
                    return false;
                }

                if (Daedalus.Rotation.Base.RotationServices.BossModSafety is { IsAvailable: true } bmrSafety
                    && bmrSafety.QueryPositionSafety(player.Position, 9f)
                        is Daedalus.Services.Positional.Navigation.PositionSafety.Unsafe
                        or Daedalus.Services.Positional.Navigation.PositionSafety.Imminent)
                {
                    ReportRaiseState(context, "Hardcast unsafe here — ground danger inside the cast window");
                    return false;
                }
            }

            if (!canWaitForSwiftcast && isMoving)
            {
                Daedalus.Services.Positional.RaiseCastHold.Request(10f);
                ReportRaiseState(context, "Stopping to hardcast raise");
                return false;
            }

            if (!canWaitForSwiftcast)
            {
                if (ShouldWaitForPreRaiseBuff(context))
                {
                    ReportRaiseState(context, "Waiting for buff");
                    return false;
                }

                const int hardcastMs = 8000;
                if (partyCoord?.ReserveRaiseTarget((uint)target.GameObjectId, RaiseAction.ActionId, hardcastMs, usingSwiftcast: false) == false)
                {
                    ReportRaiseState(context, "Failed to reserve");
                    return false;
                }

                ReportRaiseState(context, "Hardcast Raise");
                var success = context.ActionService.ExecuteGcd(RaiseAction, target.GameObjectId);
                if (success)
                {
                    Daedalus.Services.Positional.RaiseCastHold.Request(9f); // cover the 8s cast
                    var note = GetRaiseSuccessNote(context, hasSwiftcast: false);
                    SetPlannedAction(context, $"{RaiseAction.Name} (Hardcast){note}");
                    RecordRaiseTraining(context, targetName, hasSwiftcast: false, isHardcast: true);
                }
                else
                {
                    partyCoord?.ClearRaiseReservation((uint)target.GameObjectId);
                }
                return success;
            }
            else
            {
                ReportRaiseState(context, config.Resurrection.RaiseMode == Daedalus.Config.RaiseExecutionMode.HealFirst
                    ? $"Heal-first — Swiftcast raises only ({swiftcastCooldown:F1}s)"
                    : $"Waiting for Swiftcast ({swiftcastCooldown:F1}s)");
            }
        }
        else if (!hasSwiftcast && !config.Resurrection.AllowHardcastRaise)
        {
            ReportRaiseState(context, "No Swiftcast (hardcast disabled)");
        }
        else if (isMoving)
        {
            ReportRaiseState(context, "Moving (can't hardcast)");
        }

        return false;
    }

    protected virtual bool TrySwiftcastForRaise(TContext context)
    {
        var config = context.Configuration;
        var player = context.Player;

        if (!config.Resurrection.EnableRaise)
            return false;

        if (player.Level < SwiftcastAction.MinLevel)
            return false;

        if (HasSwiftcast(context))
            return false;

        var deadMember = FindDeadPartyMemberNeedingRaise(context);
        if (deadMember is null)
            return false;

        if (player.CurrentMp < RaiseMpCost)
            return false;

        if (!context.ActionService.IsActionReady(SwiftcastAction.ActionId))
            return false;

        return context.ActionService.ExecuteOgcd(SwiftcastAction, player.GameObjectId);
    }

    #endregion
}

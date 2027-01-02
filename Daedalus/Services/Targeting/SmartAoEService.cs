using System;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Models;
using Daedalus.Models.Action;

namespace Daedalus.Services.Targeting;

/// <summary>Picks the facing for cone and line abilities from the Action sheet shape; other shapes use circle targeting.</summary>
public sealed class SmartAoEService : ISmartAoEService, IDisposable
{
    private readonly ITargetingService _targetingService;
    private readonly IDataManager _dataManager;
    private readonly AoETracker _tracker;
    private readonly IPluginLog _log;
    private ICombatEventService? _subscribedCombatEventService;
    private uint _lastPredictedActionId;
    private bool _disposed;

    public SmartAoEService(ITargetingService targetingService, IDataManager dataManager, AoETracker tracker, IPluginLog log)
    {
        _targetingService = targetingService;
        _dataManager = dataManager;
        _tracker = tracker;
        _log = log;
    }

    public void SubscribeToCombatEvents(ICombatEventService combatEventService)
    {
        _subscribedCombatEventService?.OnLocalAbilityResolved -= OnAbilityResolved;
        _subscribedCombatEventService = combatEventService;
        combatEventService.OnLocalAbilityResolved += OnAbilityResolved;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;

        if (_subscribedCombatEventService != null)
            _subscribedCombatEventService.OnLocalAbilityResolved -= OnAbilityResolved;
    }

    private void OnAbilityResolved(uint actionId, int targetCount)
    {
        if (_lastPredictedActionId != 0 && actionId == _lastPredictedActionId && _tracker.History.Count > 0)
        {
            var last = _tracker.History[^1];
            if (!last.Resolved)
                _tracker.RecordActual(targetCount);
            _lastPredictedActionId = 0;
        }
    }

    /// <summary>Best target for the action's shape, recorded in the AoETracker. CastType: 2/5/6/7 circle, 3 cone, 4/8/12 line.</summary>
    public AoEResult FindBestAoETarget(uint actionId, float maxRange, IPlayerCharacter player, bool recordPrediction = true)
    {
        var actionRow = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(actionId);
        if (!actionRow.HasValue)
            return new AoEResult(null, 0, 0f, AoEShape.Circle);

        var action = actionRow.Value;
        var effectRange = (float)action.EffectRange;
        var xAxisModifier = (float)action.XAxisModifier;
        var castType = action.CastType;
        var actionName = action.Name.ToString();

        AoEResult result;

        switch (castType)
        {
            case 3: // Cone
            {
                // Half-angle from the Omen path when it names one, else 45 degrees.
                var halfAngle = DetermineConeHalfAngle(action);
                var (target, hitCount, angle) = _targetingService.FindBestConeAoETarget(
                    halfAngle, effectRange, maxRange, player);
                result = new AoEResult(target, hitCount, angle, AoEShape.Cone);
                break;
            }

            case 4 or 8 or 12: // Line / Rect
            {
                var width = xAxisModifier > 0 ? xAxisModifier : 4f;
                var (target, hitCount, angle) = _targetingService.FindBestLineAoETarget(
                    width, effectRange, maxRange, player);
                result = new AoEResult(target, hitCount, angle, AoEShape.Line);
                break;
            }

            default: // Circle (CastType 2, 5, 6, 7, etc.)
            {
                var (target, hitCount) = _targetingService.FindBestAoETarget(effectRange, maxRange, player);
                var angle = 0f;
                if (target != null)
                {
                    var dx = target.Position.X - player.Position.X;
                    var dz = target.Position.Z - player.Position.Z;
                    angle = MathF.Atan2(dx, dz);
                }
                result = new AoEResult(target, hitCount, angle, AoEShape.Circle);
                break;
            }
        }

        _tracker.LastResult = result;
        _tracker.LastPlayerPosition = player.Position;

        if (recordPrediction && result.HitCount > 0)
        {
            _lastPredictedActionId = actionId;
            _tracker.RecordPrediction(
                string.IsNullOrEmpty(actionName) ? $"Action#{actionId}" : actionName,
                result.Shape, result.HitCount, player.Position, result.OptimalAngle);
        }

        return result;
    }

    public bool IsDirectionalAoE(uint actionId)
    {
        var actionRow = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(actionId);
        if (!actionRow.HasValue) return false;
        return actionRow.Value.CastType is 3 or 4 or 8 or 12;
    }

    public bool IsAoE(uint actionId)
    {
        var actionRow = _dataManager.GetExcelSheet<Lumina.Excel.Sheets.Action>()?.GetRowOrDefault(actionId);
        if (!actionRow.HasValue) return false;
        return actionRow.Value.CastType is >= 2 and not 1 && actionRow.Value.EffectRange > 0;
    }

    private static float DetermineConeHalfAngle(Lumina.Excel.Sheets.Action action)
    {
        // Omen paths like "fan120" give the full cone angle.
        var omenPath = action.Omen.ValueNullable?.Path.ToString() ?? "";
        if (!string.IsNullOrEmpty(omenPath) && omenPath.Contains("fan", StringComparison.OrdinalIgnoreCase))
        {
            var idx = omenPath.IndexOf("fan", StringComparison.OrdinalIgnoreCase) + 3;
            var numStr = "";
            while (idx < omenPath.Length && char.IsDigit(omenPath[idx]))
            {
                numStr += omenPath[idx];
                idx++;
            }
            if (int.TryParse(numStr, out var degrees) && degrees > 0 && degrees <= 360)
                return degrees * 0.5f * MathF.PI / 180f;
        }

        // Default 90 degrees total, the most common cone.
        return 45f * MathF.PI / 180f;
    }
}

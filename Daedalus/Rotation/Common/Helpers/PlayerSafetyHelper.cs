using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>Status- and engine-driven safety gates on the player.</summary>
public static class PlayerSafetyHelper
{
    public static bool IsForcedMovementStatusId(uint statusId) =>
        FFXIVConstants.ForcedMovementStatusIds.Contains(statusId);

    /// <summary>
    /// True while bound by an instanced duty. True when the Condition service is missing (unit tests).
    /// </summary>
    public static bool IsInInstancedDuty() =>
        Daedalus.Rotation.Base.RotationServices.Condition?[
            Dalamud.Game.ClientState.Conditions.ConditionFlag.BoundByDuty] ?? true;

    /// <summary>
    /// True inside a sanctuary (towns, aetheryte camps). False when the native read is unavailable (unit tests).
    /// </summary>
    public static unsafe bool IsInSanctuary()
    {
        try
        {
            var info = FFXIVClientStructs.FFXIV.Client.Game.UI.TerritoryInfo.Instance();
            return info != null && info->InSanctuary;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Gaze signal from a mechanics engine (Minerva's <c>minerva.MustNotTurn</c>), covering gazes the id list lacks.
    /// Null when no engine is wired; a source that throws counts as no gaze.
    /// </summary>
    public static System.Func<bool>? ExternalLookAway { get; set; }

    /// <summary>
    /// True during a gaze or a forced march, so auto-face does not turn the character. Sources: a cast from
    /// <see cref="FFXIVConstants.GazeCastActionIds"/>, or <see cref="ExternalLookAway"/>.
    /// </summary>
    public static bool IsLookAwayMechanicActive(Dalamud.Plugin.Services.IObjectTable? objectTable)
    {
        // A forced march takes its direction from our facing, which the boss engine sets.
        if (HasMarchFacingStatus(objectTable?.LocalPlayer))
            return true;

        if (ExternalLookAway is { } external)
        {
            try
            {
                if (external())
                    return true;
            }
            catch
            {
            }
        }

        if (objectTable == null || FFXIVConstants.GazeCastActionIds.Count == 0)
            return false;

        foreach (var obj in objectTable)
        {
            if (obj is not Dalamud.Game.ClientState.Objects.Types.IBattleChara npc)
                continue;
            if (obj.ObjectKind != Dalamud.Game.ClientState.Objects.Enums.ObjectKind.BattleNpc)
                continue;
            if (npc.IsCasting && FFXIVConstants.GazeCastActionIds.Contains(npc.CastActionId))
                return true;
        }
        return false;
    }

    /// <summary>True while a forced march is pending or running.</summary>
    public static bool HasMarchFacingStatus(IBattleChara? player)
    {
        if (player?.StatusList == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status != null && FFXIVConstants.MarchFacingStatusIds.Contains(status.StatusId))
                return true;
        }

        return false;
    }

    /// <summary>True under a forced-movement debuff. StatusList can be null for despawning actors.</summary>
    public static bool IsForcedMovementActive(IBattleChara? player)
    {
        if (player?.StatusList == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status == null)
                continue;
            if (FFXIVConstants.ForcedMovementStatusIds.Contains(status.StatusId))
                return true;
        }

        return false;
    }

    /// <summary>Pyretic-family status ids.</summary>
    public static bool IsStandStillPunisherStatusId(uint statusId) =>
        FFXIVConstants.StandStillPunisherStatusIds.Contains(statusId);

    /// <summary>
    /// "Any action kills you" signal from a mechanics engine (Minerva's <c>minerva.MustNotAct</c>), raised before
    /// the status appears. Null when no engine is wired; a source that throws counts as no.
    /// </summary>
    public static System.Func<bool>? ExternalStandStill { get; set; }

    /// <summary>
    /// True under a Pyretic-style debuff, or when <see cref="ExternalStandStill"/> says one is landing; all modules halt.
    /// </summary>
    public static bool IsStandStillPunisherActive(IBattleChara? player)
    {
        if (ExternalStandStill is { } external)
        {
            try
            {
                if (external())
                    return true;
            }
            catch
            {
            }
        }

        if (player?.StatusList == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status == null)
                continue;
            if (FFXIVConstants.StandStillPunisherStatusIds.Contains(status.StatusId))
                return true;
        }

        return false;
    }

    public static bool IsPlayerIntentChannelStatusId(uint statusId) =>
        FFXIVConstants.PlayerIntentChannelStatusIds.Contains(statusId);

    /// <summary>
    /// True during a channel any other action would cancel (Passage of Arms, Flamethrower, Meditate,
    /// Collective Unconscious, Improvisation); the rotation halts until the player releases it.
    /// </summary>
    public static bool IsPlayerIntentChannelActive(IBattleChara? player)
    {
        if (player?.StatusList == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status == null)
                continue;
            if (FFXIVConstants.PlayerIntentChannelStatusIds.Contains(status.StatusId))
                return true;
        }

        return false;
    }
}

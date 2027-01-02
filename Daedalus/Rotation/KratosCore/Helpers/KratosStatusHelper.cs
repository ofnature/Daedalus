using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Rotation.KratosCore.Context;

namespace Daedalus.Rotation.KratosCore.Helpers;

public sealed class KratosStatusHelper : BaseStatusHelper
{
    #region Form Detection

    public MonkForm GetCurrentForm(IBattleChara player)
    {
        if (HasStatus(player, MNKActions.StatusIds.FormlessFist))
            return MonkForm.Formless;
        if (HasStatus(player, MNKActions.StatusIds.OpoOpoForm))
            return MonkForm.OpoOpo;
        if (HasStatus(player, MNKActions.StatusIds.RaptorForm))
            return MonkForm.Raptor;
        if (HasStatus(player, MNKActions.StatusIds.CoeurlForm))
            return MonkForm.Coeurl;
        return MonkForm.None;
    }

    public bool HasFormlessFist(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.FormlessFist);
    }

    public bool HasPerfectBalance(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.PerfectBalance);
    }

    public int GetPerfectBalanceStacks(IBattleChara player)
    {
        return GetStatusStacks(player, MNKActions.StatusIds.PerfectBalance);
    }

    #endregion

    #region Damage Buffs

    public bool HasDisciplinedFist(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.DisciplinedFist);
    }

    public float GetDisciplinedFistRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, MNKActions.StatusIds.DisciplinedFist);
    }

    public bool HasLeadenFist(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.LeadenFist);
    }

    public bool HasRiddleOfFire(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.RiddleOfFire);
    }

    public float GetRiddleOfFireRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, MNKActions.StatusIds.RiddleOfFire);
    }

    public bool HasBrotherhood(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.Brotherhood);
    }

    public bool HasRiddleOfWind(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.RiddleOfWind);
    }

    #endregion

    #region Proc Detection

    public bool HasRaptorsFury(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.RaptorsFury);
    }

    public bool HasCoeurlsFury(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.CoeurlsFury);
    }

    public bool HasOpooposFury(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.OpooposFury);
    }

    public bool HasFiresRumination(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.FiresRumination);
    }

    public bool HasWindsRumination(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.WindsRumination);
    }

    #endregion

    #region DoT Tracking

    public bool HasDemolish(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == MNKActions.StatusIds.Demolish && status.SourceId == playerId)
                return true;
        }
        return false;
    }

    public float GetDemolishRemaining(IBattleChara target, uint playerId)
    {
        foreach (var status in target.StatusList)
        {
            if (status.StatusId == MNKActions.StatusIds.Demolish && status.SourceId == playerId)
                return status.RemainingTime;
        }
        return 0f;
    }

    #endregion

    #region Role Buffs

    public bool HasTrueNorth(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.TrueNorth);
    }

    #endregion

    #region Defensive Buffs

    public bool HasRiddleOfEarth(IBattleChara player)
    {
        return HasStatus(player, MNKActions.StatusIds.RiddleOfEarth);
    }

    #endregion

}

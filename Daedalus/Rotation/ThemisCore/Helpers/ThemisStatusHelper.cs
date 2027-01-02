using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.ThemisCore.Helpers;

public sealed class ThemisStatusHelper : BaseStatusHelper
{
    public bool HasIronWill(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.IronWill);
    }

    public bool HasFightOrFlight(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.FightOrFlight);
    }

    /// <summary>Goring Blade is a proc weaponskill gated by this status, granted by Fight or Flight.</summary>
    public bool HasGoringBladeReady(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.GoringBladeReady);
    }

    public float GetFightOrFlightRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PLDActions.StatusIds.FightOrFlight);
    }

    public bool HasRequiescat(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.Requiescat);
    }

    public int GetRequiescatStacks(IBattleChara player)
    {
        return GetStatusStacks(player, PLDActions.StatusIds.Requiescat);
    }

    /// <summary>Granted by Royal Authority; makes the next Holy Spirit instant.</summary>
    public bool HasDivineMight(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.DivineMight);
    }

    /// <summary>Granted by Royal Authority. Status 1902 is a single proc with no stacks.</summary>
    public bool HasAtonementReady(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.AtonementReady);
    }

    public bool HasSwordOath(IBattleChara player) => HasAtonementReady(player);

    /// <summary>1 when Atonement Ready is up, else 0; the status has no stack count.</summary>
    public int GetSwordOathStacks(IBattleChara player)
    {
        return HasAtonementReady(player) ? 1 : 0;
    }

    public bool HasSheltron(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.Sheltron) ||
               HasStatus(player, PLDActions.StatusIds.HolySheltron);
    }

    public bool HasRampart(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.Rampart);
    }

    public bool HasSentinel(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.Sentinel) ||
               HasStatus(player, PLDActions.StatusIds.Guardian);
    }

    public bool HasHallowedGround(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.HallowedGround);
    }

    public bool HasBulwark(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.Bulwark);
    }

    public bool HasArmsLength(IBattleChara player)
    {
        return HasStatus(player, PLDActions.StatusIds.ArmsLength);
    }

    public bool HasActiveMitigation(IBattleChara player)
    {
        return HasSheltron(player) ||
               HasRampart(player) ||
               HasSentinel(player) ||
               HasHallowedGround(player) ||
               HasBulwark(player) ||
               HasArmsLength(player);
    }

    public string GetActiveMitigations(IBattleChara player)
    {
        var active = new System.Collections.Generic.List<string>();

        if (HasHallowedGround(player)) active.Add("Hallowed");
        if (HasSentinel(player)) active.Add("Sentinel");
        if (HasRampart(player)) active.Add("Rampart");
        if (HasSheltron(player)) active.Add("Sheltron");
        if (HasBulwark(player)) active.Add("Bulwark");
        if (HasArmsLength(player)) active.Add("Arm's Length");

        return FormatActiveList(active);
    }

    public float GetGoringBladeRemaining(IBattleChara? target, uint playerId)
    {
        if (target == null) return 0f;
        return GetStatusRemainingFromSource(target, PLDActions.StatusIds.GoringBladeDot, playerId);
    }
}

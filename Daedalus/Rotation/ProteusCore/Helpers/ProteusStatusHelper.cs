using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Config.DPS;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.ProteusCore.Helpers;

public sealed class ProteusStatusHelper
{
    public bool HasMightyGuard(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.MightyGuard);

    public bool HasDiamondback(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.Diamondback);

    public bool HasWaxingNocturne(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.WaxingNocturne);

    /// <summary>Moon Flute hangover: 15s with no actions at all.</summary>
    public bool HasWaningNocturne(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.WaningNocturne);

    /// <summary>Bristle's +50% is armed; spend it on a DoT, not filler.</summary>
    public bool HasBoost(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.Boost);

    /// <summary>Cold Fog converted: White Death is castable.</summary>
    public bool HasTouchOfFrost(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.TouchOfFrost);

    /// <summary>Mid-Surpanakha dump: the next press must also be Surpanakha.</summary>
    public bool HasSurpanakhasFury(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.SurpanakhasFury);

    public bool HasBasicInstinct(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.BasicInstinct);

    public bool HasToadOil(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.ToadOil);

    public bool HasGobskin(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.Gobskin);

    public bool HasHealerMimicry(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryHealer);

    public bool HasMimicryForRole(IBattleChara player, BluRole role)
        => BaseStatusHelper.HasStatus(player, MimicryStatusFor(role));

    /// <summary>Any of the three mimicry buffs is active.</summary>
    public bool HasAnyMimicry(IBattleChara player)
        => BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryTank)
           || BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryDps)
           || BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryHealer);

    /// <summary>"Tank", "DPS", "Healer", or "" for none.</summary>
    public string GetActiveMimicryName(IBattleChara player)
    {
        if (BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryTank)) return "Tank";
        if (BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryDps)) return "DPS";
        if (BaseStatusHelper.HasStatus(player, BLUActions.StatusIds.AethericMimicryHealer)) return "Healer";
        return "";
    }

    public static uint MimicryStatusFor(BluRole role) => role switch
    {
        BluRole.Tank => BLUActions.StatusIds.AethericMimicryTank,
        BluRole.Healer => BLUActions.StatusIds.AethericMimicryHealer,
        _ => BLUActions.StatusIds.AethericMimicryDps,
    };
}

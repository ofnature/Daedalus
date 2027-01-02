using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.IrisCore.Helpers;

public sealed class IrisStatusHelper : BaseStatusHelper
{
    #region Role Buffs

    public float GetSwiftcastRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.Swiftcast);
    }

    #endregion

    #region Pictomancer Core Buffs

    public bool HasSubtractivePalette(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.SubtractivePalette);
    }

    public float GetSubtractivePaletteRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.SubtractivePalette);
    }

    public bool HasMonochromeTones(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.MonochromeTones);
    }

    public bool HasStarryMuse(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.StarryMuse);
    }

    public float GetStarryMuseRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.StarryMuse);
    }

    public bool HasStarstruck(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.Starstruck);
    }

    public float GetStarstruckRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.Starstruck);
    }

    public bool HasHyperphantasia(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.Hyperphantasia);
    }

    public float GetHyperphantasiaRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.Hyperphantasia);
    }

    public int GetHyperphantasiaStacks(IBattleChara player)
    {
        return GetStatusStacks(player, PCTActions.StatusIds.Hyperphantasia);
    }

    public bool HasInspiration(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.Inspiration);
    }

    public bool HasSubtractiveSpectrum(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.SubtractiveSpectrum);
    }

    public bool HasRainbowBright(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.RainbowBright);
    }

    public float GetRainbowBrightRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.RainbowBright);
    }

    public bool HasHammerTime(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.HammerTime);
    }

    public float GetHammerTimeRemaining(IBattleChara player)
    {
        return GetStatusRemaining(player, PCTActions.StatusIds.HammerTime);
    }

    public int GetHammerTimeStacks(IBattleChara player)
    {
        return GetStatusStacks(player, PCTActions.StatusIds.HammerTime);
    }

    public bool HasAetherhues(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.Aetherhues);
    }

    public int GetAetherhuesStacks(IBattleChara player)
    {
        return GetStatusStacks(player, PCTActions.StatusIds.Aetherhues);
    }

    #endregion

    #region Mitigation

    public bool HasTemperaCoat(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.TemperaCoat);
    }

    public bool HasTemperaGrassa(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.TemperaGrassa);
    }

    public bool HasSmudge(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.Smudge);
    }

    public bool HasSurecast(IBattleChara player)
    {
        return HasStatus(player, PCTActions.StatusIds.Surecast);
    }

    #endregion

}

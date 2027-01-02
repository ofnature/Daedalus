using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.AstraeaCore.Helpers;

public sealed class AstraeaStatusHelper : BaseStatusHelper
{
    #region Buff Status IDs

    // Tank stances, used to spot Trust NPC tanks.
    private const ushort IronWillStatusId = 79;      // PLD
    private const ushort DefianceStatusId = 91;      // WAR
    private const ushort GritStatusId = 743;         // DRK
    private const ushort RoyalGuardStatusId = 1833;  // GNB

    #endregion

    #region Buff Checks

    public bool HasLightspeed(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.LightspeedStatusId);
    }

    public bool HasNeutralSect(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.NeutralSectStatusId);
    }

    public bool HasDivining(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.DiviningStatusId);
    }

    public bool HasDivination(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.DivinationStatusId);
    }

    public bool HasSuntouched(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.SuntouchedStatusId);
    }

    public static bool HasCollectiveUnconscious(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.CollectiveUnconsciousStatusId);
    }

    /// <summary>Counts a GCD as 2.5 s.</summary>
    public bool WillSuntouchedExpireWithinGcds(IPlayerCharacter player, int gcdCount)
    {
        if (!HasSuntouched(player)) return false;
        var remaining = GetStatusRemaining(player, ASTActions.SuntouchedStatusId);
        return remaining <= gcdCount * 2.5f;
    }

    public bool HasHoroscope(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.HoroscopeStatusId);
    }

    public bool HasHoroscopeHelios(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.HoroscopeHeliosStatusId);
    }

    public bool HasMacrocosmos(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.MacrocosmosStatusId);
    }

    public bool HasSynastry(IPlayerCharacter player)
    {
        return HasStatus(player, ASTActions.SynastryStatusId);
    }

    #endregion

    #region Target Buff Checks

    public bool HasAspectedBenefic(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, ASTActions.AspectedBeneficStatusId);
    }

    /// <summary>Aspected Helios or Helios Conjunction regen is on this character.</summary>
    public bool HasAspectedHeliosRegen(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, ASTActions.AspectedHeliosStatusId)
               || HasStatus(battleChara, ASTActions.HeliosConjunctionStatusId);
    }

    public float GetAspectedBeneficDuration(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return 0f;

        return GetStatusRemaining(battleChara, ASTActions.AspectedBeneficStatusId);
    }

    public bool HasExaltation(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, ASTActions.ExaltationStatusId);
    }

    public bool HasSynastryLink(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, ASTActions.SynastryStatusId);
    }

    public bool HasBalanceBuff(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, ASTActions.TheBalanceStatusId);
    }

    public bool HasSpearBuff(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        return HasStatus(battleChara, ASTActions.TheSpearStatusId);
    }

    public bool HasAnyCardBuff(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        if (battleChara.StatusList == null)
            return false;

        foreach (var status in battleChara.StatusList)
        {
            if (status.StatusId is ASTActions.TheBalanceStatusId or
                ASTActions.TheSpearStatusId or
                ASTActions.TheBoleStatusId or
                ASTActions.TheArrowStatusId or
                ASTActions.TheEwerStatusId or
                ASTActions.TheSpireStatusId or
                ASTActions.LordOfCrownsStatusId)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Trust NPC tanks carry no ClassJob, so their stance is what marks them.</summary>
    public bool HasTankStance(IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        if (battleChara.StatusList == null)
            return false;

        foreach (var status in battleChara.StatusList)
        {
            if (status.StatusId is IronWillStatusId or
                DefianceStatusId or
                GritStatusId or
                RoyalGuardStatusId)
            {
                return true;
            }
        }
        return false;
    }

    #endregion

    #region Enemy Debuff Checks

    public bool HasOurDot(IPlayerCharacter player, IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return false;

        if (battleChara.StatusList == null)
            return false;

        foreach (var status in battleChara.StatusList)
        {
            if (status.SourceId != player.EntityId)
                continue;

            if (status.StatusId is ASTActions.CombustStatusId or
                ASTActions.CombustIIStatusId or
                ASTActions.CombustIIIStatusId)
            {
                return true;
            }
        }

        return false;
    }

    public float GetDotDuration(IPlayerCharacter player, IGameObject target)
    {
        if (target is not IBattleChara battleChara)
            return 0f;

        if (battleChara.StatusList == null)
            return 0f;

        foreach (var status in battleChara.StatusList)
        {
            if (status.SourceId != player.EntityId)
                continue;

            if (status.StatusId is ASTActions.CombustStatusId or
                ASTActions.CombustIIStatusId or
                ASTActions.CombustIIIStatusId)
            {
                return status.RemainingTime;
            }
        }

        return 0f;
    }

    #endregion
}

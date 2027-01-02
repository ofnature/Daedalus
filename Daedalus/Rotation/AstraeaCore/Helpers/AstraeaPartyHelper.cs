using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.AstraeaCore.Helpers;

public class AstraeaPartyHelper : HealerPartyHelper
{
    private readonly AstraeaStatusHelper _statusHelper;

    public AstraeaPartyHelper(
        IObjectTable objectTable,
        IPartyList partyList,
        HpPredictionService hpPredictionService,
        Configuration configuration,
        AstraeaStatusHelper statusHelper)
        : base(objectTable, partyList, hpPredictionService, configuration)
    {
        _statusHelper = statusHelper;
    }

    #region IPartyHelper-style Methods

    public IBattleChara? FindLowestHpPartyMember(IPlayerCharacter player, int healAmount = 0)
    {
        return FindLowestHpPartyMember(player, ASTActions.Benefic.RangeSquared, healAmount);
    }

    public IBattleChara? FindDeadPartyMemberNeedingRaise(IPlayerCharacter player, bool includeAlliance = false)
    {
        return FindDeadPartyMemberNeedingRaise(player, RoleActions.Ascend.RangeSquared, includeAlliance);
    }

    #endregion

    #region AoE Heal Counting

    public (int count, List<uint> targetIds) CountPartyMembersNeedingAoEHeal(IPlayerCharacter player, int healAmount)
    {
        return CountPartyMembersNeedingAoEHeal(player, ASTActions.Helios.RadiusSquared, healAmount);
    }

    #endregion

    #region Card Targeting

    /// <inheritdoc />
    public override IBattleChara? FindTankInParty(IPlayerCharacter player) =>
        TrustPartyRoleHelper.FindTankInParty(
            player,
            GetAllPartyMembers(player),
            ObjectTable,
            PartyList,
            _statusHelper.HasTankStance);

    /// <summary>Melee DPS first, then ranged; never a tank or healer.</summary>
    public IBattleChara? FindBalanceTarget(IPlayerCharacter player)
    {
        IBattleChara? bestMelee = null;
        IBattleChara? bestRanged = null;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (!IsEligibleCardTarget(player, member, ASTActions.TheBalance.RangeSquared, ASTActions.TheBalanceStatusId))
                continue;

            if (TrustPartyRoleHelper.IsMeleeDps(member, PartyList))
                bestMelee ??= member;
            else if (TrustPartyRoleHelper.IsRangedOrCasterDps(member, PartyList))
                bestRanged ??= member;
        }

        return bestMelee ?? bestRanged;
    }

    /// <summary>Ranged DPS first, then melee; never a tank or healer.</summary>
    public IBattleChara? FindSpearTarget(IPlayerCharacter player)
    {
        IBattleChara? bestRanged = null;
        IBattleChara? bestMelee = null;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (!IsEligibleCardTarget(player, member, ASTActions.TheSpear.RangeSquared, ASTActions.TheSpearStatusId))
                continue;

            if (TrustPartyRoleHelper.IsRangedOrCasterDps(member, PartyList))
                bestRanged ??= member;
            else if (TrustPartyRoleHelper.IsMeleeDps(member, PartyList))
                bestMelee ??= member;
        }

        return bestRanged ?? bestMelee;
    }

    /// <summary>The main tank, else the lowest ally below the threshold.</summary>
    public IBattleChara? FindBoleTarget(IPlayerCharacter player, float hpThreshold)
    {
        var tank = FindTankInParty(player);
        if (tank != null
            && !tank.IsDead
            && Vector3.DistanceSquared(player.Position, tank.Position) <= ASTActions.TheBole.RangeSquared
            && !HasCardBuff(tank, ASTActions.TheBoleStatusId))
        {
            return tank;
        }

        IBattleChara? bestInjured = null;
        var lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead) continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.TheBole.RangeSquared) continue;
            if (HasCardBuff(member, ASTActions.TheBoleStatusId)) continue;

            var hp = GetHpPercent(member);
            if (hp <= hpThreshold && hp < lowestHp)
            {
                lowestHp = hp;
                bestInjured = member;
            }
        }

        return bestInjured ?? tank ?? player;
    }

    public IBattleChara? FindHealingCardTarget(IPlayerCharacter player, float hpThreshold, ushort statusId)
    {
        IBattleChara? best = null;
        var lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead) continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.TheArrow.RangeSquared) continue;
            if (HasCardBuff(member, statusId)) continue;

            var hp = GetHpPercent(member);
            if (hp <= hpThreshold && hp < lowestHp)
            {
                lowestHp = hp;
                best = member;
            }
        }

        return best;
    }

    /// <summary>Lowest MP ally below the threshold, else lowest HP below it.</summary>
    public IBattleChara? FindSpireTarget(IPlayerCharacter player, float hpThreshold)
    {
        IBattleChara? bestMp = null;
        var lowestMp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead) continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.TheSpire.RangeSquared) continue;
            if (HasCardBuff(member, ASTActions.TheSpireStatusId)) continue;

            if (member is IPlayerCharacter pc && pc.MaxMp > 0)
            {
                var mpRatio = (float)pc.CurrentMp / pc.MaxMp;
                if (mpRatio <= hpThreshold && mpRatio < lowestMp)
                {
                    lowestMp = mpRatio;
                    bestMp = member;
                }
            }
        }

        if (bestMp != null) return bestMp;
        return FindHealingCardTarget(player, hpThreshold, ASTActions.TheSpireStatusId) ?? player;
    }

    public IBattleChara? ResolveCardTarget(IPlayerCharacter player, ActionDefinition action, AstrologianConfig config)
    {
        return action.ActionId switch
        {
            var id when id == ASTActions.TheBalance.ActionId => FindBalanceTarget(player),
            var id when id == ASTActions.TheSpear.ActionId => FindSpearTarget(player),
            var id when id == ASTActions.TheBole.ActionId => FindBoleTarget(player, config.CardTankSupportThreshold),
            var id when id == ASTActions.TheArrow.ActionId => FindHealingCardTarget(player, config.CardHealingThreshold, ASTActions.TheArrowStatusId),
            var id when id == ASTActions.TheEwer.ActionId => FindHealingCardTarget(player, config.CardHealingThreshold, ASTActions.TheEwerStatusId),
            var id when id == ASTActions.TheSpire.ActionId => FindSpireTarget(player, config.CardHealingThreshold),
            _ => null,
        };
    }

    /// <summary>True when a support card has a real target rather than the dump fallback.</summary>
    public bool HasValidSupportTarget(IPlayerCharacter player, ActionDefinition action, AstrologianConfig config)
    {
        return action.ActionId switch
        {
            var id when id == ASTActions.TheBole.ActionId =>
                FindBoleTarget(player, config.CardTankSupportThreshold) is { } bole
                && (TrustPartyRoleHelper.IsTank(bole, PartyList, _statusHelper.HasTankStance)
                    || GetHpPercent(bole) <= config.CardTankSupportThreshold),

            var id when id == ASTActions.TheArrow.ActionId =>
                FindHealingCardTarget(player, config.CardHealingThreshold, ASTActions.TheArrowStatusId) != null,

            var id when id == ASTActions.TheEwer.ActionId =>
                FindHealingCardTarget(player, config.CardHealingThreshold, ASTActions.TheEwerStatusId) != null,

            var id when id == ASTActions.TheSpire.ActionId => HasSpireTarget(player, config.CardHealingThreshold),

            _ => true,
        };
    }

    private bool HasSpireTarget(IPlayerCharacter player, float threshold)
    {
        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead) continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.TheSpire.RangeSquared) continue;
            if (HasCardBuff(member, ASTActions.TheSpireStatusId)) continue;

            if (member is IPlayerCharacter pc && pc.MaxMp > 0)
            {
                if ((float)pc.CurrentMp / pc.MaxMp <= threshold) return true;
            }

            if (GetHpPercent(member) <= threshold) return true;
        }

        return false;
    }

    private static bool HasCardBuff(IBattleChara member, ushort statusId)
    {
        if (member.StatusList == null) return false;
        foreach (var status in member.StatusList)
        {
            if (status.StatusId == statusId) return true;
        }
        return false;
    }

    private bool IsEligibleCardTarget(
        IPlayerCharacter player,
        IBattleChara member,
        float rangeSquared,
        ushort buffStatusId)
    {
        if (member.IsDead) return false;
        if (member.EntityId == player.EntityId) return false;
        if (Vector3.DistanceSquared(player.Position, member.Position) > rangeSquared) return false;
        if (HasCardBuff(member, buffStatusId)) return false;
        if (TrustPartyRoleHelper.IsHealer(member, PartyList)) return false;
        if (TrustPartyRoleHelper.IsTank(member, PartyList, _statusHelper.HasTankStance)) return false;
        return true;
    }

    #endregion

    #region Essential Dignity Target

    /// <summary>Essential Dignity scales with missing HP, so the lowest member wins.</summary>
    public IBattleChara? FindEssentialDignityTarget(IPlayerCharacter player, float hpThreshold = 0.4f)
    {
        IBattleChara? bestTarget = null;
        float lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.EssentialDignity.RangeSquared)
                continue;

            var hpPercent = GetHpPercent(member);

            if (hpPercent < hpThreshold && hpPercent < lowestHp)
            {
                lowestHp = hpPercent;
                bestTarget = member;
            }
        }

        return bestTarget;
    }

    #endregion

    #region Synastry Target

    public IBattleChara? FindSynastryTarget(IPlayerCharacter player)
    {
        var tank = FindTankInParty(player);
        if (tank != null && !_statusHelper.HasSynastryLink(tank))
        {
            var hpPercent = GetHpPercent(tank);
            if (hpPercent < 0.8f)
                return tank;
        }

        // Synastry cannot target self (Action sheet row 3612, CanTargetSelf false).
        IBattleChara? lowest = null;
        var lowestHp = float.MaxValue;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId || member.IsDead || HasTranscendent(member))
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.Synastry.RangeSquared)
                continue;

            var hpPercent = GetHpPercent(member);
            if (hpPercent >= 1f)
                continue;
            if (NeedsPriorityHealing(member))
                hpPercent = 0.01f;
            if (hpPercent < lowestHp)
            {
                lowestHp = hpPercent;
                lowest = member;
            }
        }

        return lowest;
    }

    #endregion

    #region Exaltation Target

    public IBattleChara? FindExaltationTarget(IPlayerCharacter player)
    {
        var tank = FindTankInParty(player);
        if (tank != null && !_statusHelper.HasExaltation(tank))
        {
            var hpPercent = GetHpPercent(tank);
            if (hpPercent < 0.8f)
                return tank;
        }

        IBattleChara? lowestMember = null;
        float lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > ASTActions.Exaltation.RangeSquared)
                continue;
            if (_statusHelper.HasExaltation(member))
                continue;

            var hpPercent = GetHpPercent(member);
            if (hpPercent < lowestHp && hpPercent < 0.7f)
            {
                lowestHp = hpPercent;
                lowestMember = member;
            }
        }

        return lowestMember ?? tank;
    }

    #endregion
}

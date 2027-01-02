using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.AthenaCore.Helpers;

public class AthenaPartyHelper : HealerPartyHelper
{
    private readonly AthenaStatusHelper _statusHelper;

    public AthenaPartyHelper(
        IObjectTable objectTable,
        IPartyList partyList,
        HpPredictionService hpPredictionService,
        Configuration configuration,
        AthenaStatusHelper statusHelper)
        : base(objectTable, partyList, hpPredictionService, configuration)
    {
        _statusHelper = statusHelper;
    }

    #region IPartyHelper-style Methods

    public IBattleChara? FindLowestHpPartyMember(IPlayerCharacter player, int healAmount = 0)
    {
        return FindLowestHpPartyMember(player, SCHActions.Physick.RangeSquared, healAmount);
    }

    public IBattleChara? FindDeadPartyMemberNeedingRaise(IPlayerCharacter player, bool includeAlliance = false)
    {
        return FindDeadPartyMemberNeedingRaise(player, RoleActions.Resurrection.RangeSquared, includeAlliance);
    }

    #endregion

    #region AoE Heal Counting

    public (int count, List<uint> targetIds) CountPartyMembersNeedingAoEHeal(IPlayerCharacter player, int healAmount)
    {
        return CountPartyMembersNeedingAoEHeal(player, SCHActions.Succor.RadiusSquared, healAmount);
    }

    #endregion

    #region Scholar-Specific Targeting

    /// <summary>First member in range with a Galvanize to spread (Catalyze does not spread).</summary>
    public IBattleChara? FindDeploymentTarget(IPlayerCharacter player)
    {
        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > SCHActions.DeploymentTactics.RangeSquared)
                continue;

            if (_statusHelper.HasGalvanize(member))
            {
                return member;
            }
        }

        return null;
    }

    /// <summary>The tank once hurt, else the lowest member below 70%, else the tank.</summary>
    public IBattleChara? FindExcogitationTarget(IPlayerCharacter player)
    {
        var tank = FindTankInParty(player);
        if (tank != null && !_statusHelper.HasExcogitation(tank))
        {
            var hpPercent = GetHpPercent(tank);
            if (hpPercent < 0.9f)
                return tank;
        }

        IBattleChara? lowestMember = null;
        float lowestHp = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > SCHActions.Excogitation.RangeSquared)
                continue;
            if (_statusHelper.HasExcogitation(member))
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

    public IBattleChara? FindFeyUnionTarget(IPlayerCharacter player, float hpThreshold = 0.7f)
    {
        var tank = FindTankInParty(player);
        if (tank != null && !_statusHelper.HasFeyUnion(tank))
        {
            var hpPercent = GetHpPercent(tank);
            if (hpPercent < hpThreshold)
                return tank;
        }

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;
            if (_statusHelper.HasFeyUnion(member))
                continue;

            var hpPercent = GetHpPercent(member);
            if (hpPercent < hpThreshold)
                return member;
        }

        return null;
    }

    #endregion
}

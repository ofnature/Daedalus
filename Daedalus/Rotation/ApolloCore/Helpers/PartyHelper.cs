using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.ApolloCore.Helpers;

public class PartyHelper : HealerPartyHelper, IPartyHelper
{
    private readonly IBattleChara?[] _cureIIIMembers = new IBattleChara?[MaxPartySize];
    private readonly Vector3[] _cureIIIPositions = new Vector3[MaxPartySize];
    private readonly bool[] _cureIIINeedsHeal = new bool[MaxPartySize];

    private static readonly List<uint> _emptyTargetIds = new();

    public PartyHelper(
        IObjectTable objectTable,
        IPartyList partyList,
        HpPredictionService hpPredictionService,
        Configuration configuration)
        : base(objectTable, partyList, hpPredictionService, configuration)
    {
    }

    #region IPartyHelper Implementation

    public IBattleChara? FindLowestHpPartyMember(IPlayerCharacter player, int healAmount = 0)
    {
        return FindLowestHpPartyMember(player, WHMActions.Cure.RangeSquared, healAmount);
    }

    public IBattleChara? FindDeadPartyMemberNeedingRaise(IPlayerCharacter player, bool includeAlliance = false)
    {
        return FindDeadPartyMemberNeedingRaise(player, RoleActions.Raise.RangeSquared, includeAlliance);
    }

    #endregion

    #region WHM-Specific Tank Finding

    public override IBattleChara? FindTankInParty(IPlayerCharacter player)
    {
        IBattleChara? effectiveTank = null;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.EntityId == player.EntityId)
                continue;
            if (member.IsDead)
                continue;
            if (IsTankRole(member))
                return member;
        }

        // No tank by job (Trust): take the member an NPC is targeting. 0xE0000000 is no target.
        foreach (var obj in ObjectTable)
        {
            if (obj is not IBattleNpc enemy)
                continue;
            if (enemy.TargetObjectId == 0 || enemy.TargetObjectId == 0xE0000000)
                continue;

            foreach (var member in GetAllPartyMembers(player))
            {
                if (member.EntityId == player.EntityId)
                    continue;
                if (member.IsDead)
                    continue;
                if (member.GameObjectId == enemy.TargetObjectId)
                {
                    effectiveTank = member;
                    break;
                }
            }

            if (effectiveTank != null)
                break;
        }

        return effectiveTank;
    }

    #endregion

    #region Cure III Targeting

    /// <summary>The member with the most injured allies inside Cure III's radius.</summary>
    public (IBattleChara? target, int count, List<uint> targetIds) FindBestCureIIITarget(
        IPlayerCharacter player, int healAmount)
    {
        if (player.Level < WHMActions.CureIII.MinLevel)
            return (null, 0, _emptyTargetIds);

        var rangeSquared = WHMActions.CureIII.RangeSquared;
        var radiusSquared = WHMActions.CureIII.RadiusSquared;
        var playerPos = player.Position;

        var injuredCount = 0;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;

            if (Vector3.DistanceSquared(playerPos, member.Position) > rangeSquared)
                continue;

            var predictedHp = GetPredictedHp(member);
            var missingHp = member.MaxHp - predictedHp;

            _cureIIIMembers[injuredCount] = member;
            _cureIIIPositions[injuredCount] = member.Position;
            _cureIIINeedsHeal[injuredCount] = healAmount <= missingHp;
            injuredCount++;

            if (injuredCount >= MaxPartySize)
                break;
        }

        if (injuredCount == 0)
            return (null, 0, _emptyTargetIds);

        var totalNeedingHeal = 0;
        for (var i = 0; i < injuredCount; i++)
        {
            if (_cureIIINeedsHeal[i])
                totalNeedingHeal++;
        }

        if (totalNeedingHeal == 0)
            return (null, 0, _emptyTargetIds);

        IBattleChara? bestTarget = null;
        int bestCount = 0;

        for (var centerIdx = 0; centerIdx < injuredCount; centerIdx++)
        {
            var centerPos = _cureIIIPositions[centerIdx];
            var countNearby = 0;

            for (var memberIdx = 0; memberIdx < injuredCount; memberIdx++)
            {
                if (!_cureIIINeedsHeal[memberIdx])
                    continue;

                if (Vector3.DistanceSquared(centerPos, _cureIIIPositions[memberIdx]) <= radiusSquared)
                {
                    countNearby++;
                }
            }

            if (countNearby == totalNeedingHeal)
            {
                bestTarget = _cureIIIMembers[centerIdx];
                bestCount = countNearby;
                break;
            }

            if (countNearby > bestCount)
            {
                bestCount = countNearby;
                bestTarget = _cureIIIMembers[centerIdx];
            }
        }

        var bestTargetIds = new List<uint>(bestCount);
        if (bestTarget is not null && bestCount > 0)
        {
            var bestPos = bestTarget.Position;
            for (var i = 0; i < injuredCount; i++)
            {
                if (_cureIIINeedsHeal[i] && Vector3.DistanceSquared(bestPos, _cureIIIPositions[i]) <= radiusSquared)
                {
                    bestTargetIds.Add(_cureIIIMembers[i]!.EntityId);
                }
            }
        }

        return (bestTarget, bestCount, bestTargetIds);
    }

    #endregion

    #region AoE Heal Counting

    /// <summary>allTargets lists every living member in Medica range, injured or not.</summary>
    public (int count, bool anyHaveRegen, List<(uint entityId, string name)> allTargets, int averageMissingHp)
        CountPartyMembersNeedingAoEHeal(IPlayerCharacter player, int healAmount)
    {
        int count = 0;
        bool anyHaveRegen = false;
        var allTargets = new List<(uint entityId, string name)>();
        long totalMissingHp = 0;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (Vector3.DistanceSquared(player.Position, member.Position) >
                WHMActions.Medica.RadiusSquared)
                continue;
            if (member.IsDead)
                continue;

            allTargets.Add((member.EntityId, member.Name.TextValue));

            if (CheckMemberNeedsAoEHeal(member, healAmount, out var memberHasRegen, out var missingHp))
            {
                count++;
                totalMissingHp += missingHp;
                anyHaveRegen |= memberHasRegen;
            }
        }

        var averageMissingHp = count > 0 ? (int)(totalMissingHp / count) : 0;
        return (count, anyHaveRegen, allTargets, averageMissingHp);
    }

    private bool CheckMemberNeedsAoEHeal(IBattleChara chara, int healAmount, out bool hasRegen, out int missingHp)
    {
        hasRegen = false;
        missingHp = 0;

        if (chara.IsDead)
            return false;

        hasRegen = StatusHelper.HasMedicaRegen(chara);

        var predictedHp = GetPredictedHp(chara);
        missingHp = (int)(chara.MaxHp - predictedHp);

        var hpPercent = chara.MaxHp > 0 ? (float)predictedHp / chara.MaxHp : 1f;
        return hpPercent < Configuration.Healing.AoEHealHpThreshold;
    }

    #endregion

    #region Regen Targeting

    /// <summary>First tank that needs Regen, else the lowest non-tank.</summary>
    public IBattleChara? FindRegenTarget(IPlayerCharacter player, float tankHpThreshold, float nonTankHpThreshold, float regenRefreshThreshold)
    {
        IBattleChara? tankTarget = null;
        IBattleChara? otherTarget = null;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;

            if (Vector3.DistanceSquared(player.Position, member.Position) >
                WHMActions.Regen.RangeSquared)
                continue;

            var isTank = IsTankRole(member);
            var threshold = isTank ? tankHpThreshold : nonTankHpThreshold;

            if (!NeedsRegen(member, threshold, regenRefreshThreshold))
                continue;

            if (isTank)
            {
                tankTarget ??= member;
            }
            else if (otherTarget == null || GetHpPercent(member) < GetHpPercent(otherTarget))
            {
                otherTarget = member;
            }
        }

        return tankTarget ?? otherTarget;
    }

    /// <summary>Below the HP threshold, with no Regen or one about to expire.</summary>
    public bool NeedsRegen(IBattleChara target, float hpThreshold, float refreshThreshold)
    {
        var hpPercent = GetHpPercent(target);
        if (hpPercent >= hpThreshold)
            return false;

        if (!StatusHelper.HasRegenActive(target, out var remaining))
            return true;

        return remaining < refreshThreshold;
    }

    #endregion

    #region Endangered Member Triage

    public IBattleChara? FindMostEndangeredPartyMember(
        IPlayerCharacter player,
        IDamageIntakeService damageIntakeService,
        int healAmount = 0,
        IDamageTrendService? damageTrendService = null,
        IShieldTrackingService? shieldTrackingService = null)
    {
        return base.FindMostEndangeredPartyMember(
            player, damageIntakeService, healAmount, damageTrendService, shieldTrackingService,
            WHMActions.Cure.RangeSquared);
    }

    #endregion

    #region AoE Range Counting

    public int CountInjuredInAoERange(IPlayerCharacter player, float radius, float hpThreshold)
    {
        var count = 0;
        var radiusSquared = radius * radius;
        var playerPos = player.Position;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;

            if (Vector3.DistanceSquared(playerPos, member.Position) > radiusSquared)
                continue;

            var predictedHp = GetPredictedHp(member);
            var hpPercent = (float)predictedHp / member.MaxHp;

            if (hpPercent < hpThreshold)
                count++;
        }

        return count;
    }

    #endregion
}

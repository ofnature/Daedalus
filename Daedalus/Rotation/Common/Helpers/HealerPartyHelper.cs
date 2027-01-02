using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Config;
using Daedalus.Data;
using Daedalus.Services.Party;
using Daedalus.Services.Prediction;

namespace Daedalus.Rotation.Common.Helpers;

/// <summary>Party helper for healers, with HP prediction and heal target selection.</summary>
public abstract class HealerPartyHelper : BasePartyHelper, ISpikeTargetSource
{
    protected readonly HpPredictionService HpPredictionService;
    protected readonly Configuration Configuration;

    /// <summary>30y squared, the cast range of Cure, Physick, Diagnosis and Benefic.</summary>
    protected const float DefaultHealingRangeSquared = 900f;

    // Reused per frame for endangered-member triage.
    private readonly IBattleChara?[] _endangeredMembers = new IBattleChara?[MaxPartySize];
    private readonly float[] _endangeredDamageRates = new float[MaxPartySize];
    private readonly float[] _endangeredMissingHpPcts = new float[MaxPartySize];
    private readonly float[] _endangeredTankBonuses = new float[MaxPartySize];
    private readonly float[] _endangeredDamageAccelerations = new float[MaxPartySize];
    private readonly float[] _endangeredShieldPcts = new float[MaxPartySize];
    private readonly float[] _endangeredMitigations = new float[MaxPartySize];
    private readonly float[] _endangeredHealerBonuses = new float[MaxPartySize];
    private readonly float[] _endangeredTtdScores = new float[MaxPartySize];

    /// <summary>Raise status: a resurrection is pending.</summary>
    protected const ushort RaiseStatusId = 148;

    /// <summary>Post-raise invulnerability status; healing its wearer is wasted.</summary>
    protected const ushort TranscendentStatusId = 2656;

    /// <summary>
    /// Statuses that make a single-target oGCD heal (Benediction, Tetragrammaton, Lustrate,
    /// Essential Dignity, Druochole) a waste: tank invulns and delayed heals already covering the target.
    /// </summary>
    // Walking Dead (811) is left out: the DRK must be healed to full during it or dies.
    private static readonly ushort[] NoHealStatusIds =
    {
        82,   // Hallowed Ground (PLD)
        409,  // Holmgang (WAR)
        810,  // Living Dead (DRK)
        1836, // Superbolide (GNB)
        1220, // Excogitation (SCH delayed heal)
        2685, // Catharsis of Corundum (GNB delayed heal from Heart of Corundum)
    };

    /// <summary>Doom statuses; they clear only when the target reaches 100% HP.</summary>
    private static readonly ushort[] DoomStatusIds =
    {
        910,  // Doom (ARR/HW)
        1769, // Doom (ShB)
        2976, // Doom (EW)
    };

    /// <summary>DoTs heavy enough that the victim is healed before everyone else while they last.</summary>
    private static readonly ushort[] PriorityHealDotStatusIds =
    {
        4269, // False Prediction (Phantom Oracle): 50,000 potency to self when every prophecy expires unplayed
    };

    protected HealerPartyHelper(
        IObjectTable objectTable,
        IPartyList partyList,
        HpPredictionService hpPredictionService,
        Configuration configuration)
        : base(objectTable, partyList)
    {
        HpPredictionService = hpPredictionService;
        Configuration = configuration;
    }

    #region HP Prediction

    /// <summary>Predicted HP fraction, after pending heals and damage.</summary>
    public float GetHpPercent(IBattleChara target)
    {
        return HpPredictionService.GetPredictedHpPercent(target.EntityId, target.CurrentHp, target.MaxHp);
    }

    public uint GetPredictedHp(IBattleChara target)
    {
        return HpPredictionService.GetPredictedHp(target.EntityId, target.CurrentHp, target.MaxHp);
    }

    #endregion

    #region Heal Target Finding

    /// <param name="healAmount">Skips members missing less HP than this; 0 disables the check.</param>
    public IBattleChara? FindLowestHpPartyMember(IPlayerCharacter player, float rangeSquared, int healAmount = 0)
    {
        IBattleChara? lowestHpMember = null;
        float lowestHpPercent = 1f;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;
            if (HasTranscendent(member))
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > rangeSquared)
                continue;

            var predictedHp = GetPredictedHp(member);
            var hpPercent = (float)predictedHp / member.MaxHp;

            if (predictedHp >= member.MaxHp)
                continue;

            if (NeedsPriorityHealing(member))
                hpPercent = 0.01f;

            // Priority-heal members skip the overheal check.
            if (hpPercent > 0.01f && healAmount > 0)
            {
                var missingHp = member.MaxHp - predictedHp;
                if (healAmount > missingHp)
                    continue;
            }

            if (hpPercent < lowestHpPercent)
            {
                lowestHpPercent = hpPercent;
                lowestHpMember = member;
            }
        }

        return lowestHpMember;
    }

    /// <summary>
    /// Occult statuses 4262 "Resurrection Restricted" and 4263 "Resurrection Denied"; only Occult
    /// Raise lands on their wearer.
    /// </summary>
    public static readonly uint[] ResurrectionBlockedStatusIds = [4262, 4263];

    public static bool IsResurrectionBlocked(IBattleChara chara)
    {
        if (chara.StatusList is null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status is null)
                continue;
            foreach (var blocked in ResurrectionBlockedStatusIds)
            {
                if (status.StatusId == blocked)
                    return true;
            }
        }

        return false;
    }

    /// <summary>Any dead ally carrying a resurrection block, at any range.</summary>
    public bool AnyDeadAllyResurrectionBlocked(IPlayerCharacter player)
    {
        foreach (var member in GetAllPartyMembers(player, includeDead: true))
        {
            if (member.EntityId == player.EntityId || !member.IsDead)
                continue;
            if (IsResurrectionBlocked(member))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Distance to the nearest unraised dead party member at any range, or null when nobody is down.
    /// Tells "no target" apart from "a body out of raise range".
    /// </summary>
    public float? DistanceToNearestDeadPartyMember(IPlayerCharacter player)
    {
        float? nearest = null;

        foreach (var member in GetAllPartyMembers(player, includeDead: true))
        {
            if (member.EntityId == player.EntityId || !member.IsDead)
                continue;
            if (HasRaiseStatus(member))
                continue;

            var distance = Vector3.Distance(player.Position, member.Position);
            if (nearest is null || distance < nearest)
                nearest = distance;
        }

        return nearest;
    }

    /// <summary>
    /// Dead party member to raise, in triage order: healers, then tanks, then the rest; ties keep party order.
    /// </summary>
    /// <param name="includeAlliance">When the party has no candidate, also scan alliance members (instanced duties only).</param>
    public IBattleChara? FindDeadPartyMemberNeedingRaise(
        IPlayerCharacter player, float rangeSquared, bool includeAlliance = false)
    {
        IBattleChara? best = null;
        var bestRank = int.MaxValue;

        foreach (var member in GetAllPartyMembers(player, includeDead: true))
        {
            if (member.EntityId == player.EntityId)
                continue;
            if (!member.IsDead)
                continue;

            if (HasRaiseStatus(member))
                continue;

            if (Vector3.DistanceSquared(player.Position, member.Position) > rangeSquared)
                continue;

            var rank = RaiseTriageRank(member);
            if (rank < bestRank)
            {
                best = member;
                bestRank = rank;
                if (rank == 0)
                    break; // a dead healer always wins
            }
        }

        // Raise spells can target alliance members outside the party.
        if (best == null && includeAlliance)
            best = FindDeadAllianceMemberNeedingRaise(ObjectTable, player, rangeSquared);

        return best;
    }

    /// <summary>
    /// Dead player outside the party, in the same triage order as the party scan. Instanced duties
    /// only, so strangers in the open world are never raised.
    /// </summary>
    public static IBattleChara? FindDeadAllianceMemberNeedingRaise(
        IObjectTable? objectTable, IPlayerCharacter player, float rangeSquared)
    {
        // Null in mocked contexts and during zone transitions.
        if (objectTable == null)
            return null;

        if (!PlayerSafetyHelper.IsInInstancedDuty())
            return null;

        IBattleChara? best = null;
        var bestRank = int.MaxValue;
        foreach (var obj in objectTable)
        {
            if (obj is not IPlayerCharacter pc)
                continue;
            if (pc.EntityId == player.EntityId)
                continue;
            if (!pc.IsDead || !pc.IsTargetable)
                continue;
            if (HasRaiseStatus(pc))
                continue;
            if (Vector3.DistanceSquared(player.Position, pc.Position) > rangeSquared)
                continue;

            var jobId = pc.ClassJob.RowId;
            var rank = JobRegistry.IsHealer(jobId) ? 0 : JobRegistry.IsTank(jobId) ? 1 : 2;
            if (rank < bestRank)
            {
                best = pc;
                bestRank = rank;
                if (rank == 0)
                    break;
            }
        }

        return best;
    }

    /// <summary>Raise triage rank: healer 0, tank 1, everyone else (and unresolved jobs) 2.</summary>
    public int RaiseTriageRank(IBattleChara member)
    {
        var jobId = TrustPartyRoleHelper.ResolveJobId(member, PartyList);
        if (JobRegistry.IsHealer(jobId)) return 0;
        if (JobRegistry.IsTank(jobId)) return 1;
        return 2;
    }

    protected static bool HasRaiseStatus(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == RaiseStatusId)
                return true;
        }
        return false;
    }

    protected static bool HasTranscendent(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status.StatusId == TranscendentStatusId)
                return true;
        }
        return false;
    }

    /// <summary>
    /// True when a single-target oGCD heal on this target is wasted. Use only from single-target
    /// oGCD heal handlers: shields, regens and AoE heals stay useful during an invuln.
    /// </summary>
    public static bool HasNoHealStatus(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            // Holmgang and Superbolide stop counting in their last seconds: they end with the tank at 1 HP.
            if (IsNoHealStatusId(status.StatusId)
                && Daedalus.Services.Party.InvulnerabilityHealRule.StillSparesHealing(status.StatusId, status.RemainingTime))
                return true;
        }
        return false;
    }

    public static bool IsNoHealStatusId(uint statusId)
    {
        for (int i = 0; i < NoHealStatusIds.Length; i++)
        {
            if (NoHealStatusIds[i] == statusId)
                return true;
        }
        return false;
    }

    public static bool HasDoom(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (IsDoomStatusId(status.StatusId))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Heal this member before anyone else until full: Doom, a heavy DoT, or a top-off request announced from another box.
    /// </summary>
    public static bool NeedsPriorityHealing(IBattleChara chara)
        => HasDoom(chara) || HasPriorityHealDot(chara) || NeedsAnnouncedTopOff(chara);

    /// <summary>
    /// Lowest-HP healable member in range who needs priority healing and is below full, or null.
    /// Heal handlers use this instead of their HP thresholds, which a Doomed member at 85% passes.
    /// </summary>
    /// <param name="needsTopOff">Defaults to <see cref="NeedsPriorityHealing"/>.</param>
    public static IBattleChara? FindMemberNeedingTopOff(IPlayerCharacter player, System.Collections.Generic.IEnumerable<IBattleChara> members,
        float range, System.Func<IBattleChara, bool>? needsTopOff = null)
    {
        needsTopOff ??= NeedsPriorityHealing;
        IBattleChara? best = null;
        var bestPercent = float.MaxValue;
        foreach (var member in members)
        {
            if (member.IsDead || member.MaxHp == 0 || member.CurrentHp >= member.MaxHp)
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > range * range)
                continue;
            if (!needsTopOff(member) || HasTranscendent(member) || HasNoHealStatus(member))
                continue;

            var percent = (float)member.CurrentHp / member.MaxHp;
            if (percent < bestPercent)
            {
                bestPercent = percent;
                best = member;
            }
        }

        return best;
    }

    public static bool HasPriorityHealDot(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            if (status != null && IsPriorityHealDotStatusId(status.StatusId))
                return true;
        }
        return false;
    }

    public static bool IsPriorityHealDotStatusId(uint statusId)
    {
        for (int i = 0; i < PriorityHealDotStatusIds.Length; i++)
        {
            if (PriorityHealDotStatusIds[i] == statusId)
                return true;
        }
        return false;
    }

    /// <summary>
    /// A "heal me to full" request announced over LAN, for members whose status list this client cannot read.
    /// </summary>
    public static bool NeedsAnnouncedTopOff(IBattleChara chara)
        => Daedalus.Services.Occult.DoomTopOffWatch.NeedsTopOff(chara.Name?.TextValue ?? string.Empty);

    public static bool IsDoomStatusId(uint statusId)
    {
        for (int i = 0; i < DoomStatusIds.Length; i++)
        {
            if (DoomStatusIds[i] == statusId)
                return true;
        }
        return false;
    }

    #endregion

    #region Endangered Member Triage

    /// <summary>Most endangered member by the configured triage weights; priority-heal members win outright.</summary>
    /// <param name="healAmount">Skips members missing less HP than this; 0 disables the check.</param>
    public IBattleChara? FindMostEndangeredPartyMember(
        IPlayerCharacter player,
        IDamageIntakeService damageIntakeService,
        int healAmount = 0,
        IDamageTrendService? damageTrendService = null,
        IShieldTrackingService? shieldTrackingService = null,
        float rangeSquared = DefaultHealingRangeSquared)
    {
        var candidateCount = 0;
        float maxDamageRate = 1f;
        float maxAcceleration = 1f;

        var playerPos = player.Position;

        // The weighted triage would rank a Doomed member at 90% below any bleeding tank.
        if (FindPriorityHealMember(player, rangeSquared) is { } priority)
            return priority;

        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead)
                continue;

            if (candidateCount >= MaxPartySize)
                break;

            if (Vector3.DistanceSquared(playerPos, member.Position) > rangeSquared)
                continue;

            var predictedHp = GetPredictedHp(member);

            if (predictedHp >= member.MaxHp)
                continue;

            if (healAmount > 0)
            {
                var missingHp = member.MaxHp - predictedHp;
                if (healAmount > missingHp)
                    continue;
            }

            var hpPercent = (float)predictedHp / member.MaxHp;
            var damageRate = damageIntakeService.GetDamageRate(member.EntityId, 5f);

            if (damageRate > maxDamageRate)
                maxDamageRate = damageRate;

            var damageAccel = 0f;
            if (damageTrendService is not null)
            {
                damageAccel = damageTrendService.GetDamageAcceleration(member.EntityId, 5f);
                if (damageAccel > maxAcceleration)
                    maxAcceleration = damageAccel;
            }

            _endangeredMembers[candidateCount] = member;
            _endangeredDamageRates[candidateCount] = damageRate;
            _endangeredMissingHpPcts[candidateCount] = 1f - hpPercent;
            _endangeredTankBonuses[candidateCount] = IsTankRole(member) ? 1f : 0f;
            _endangeredDamageAccelerations[candidateCount] = damageAccel;

            var shieldPct = 0f;
            var mitigation = 0f;
            if (shieldTrackingService != null)
            {
                var shieldValue = shieldTrackingService.GetTotalShieldValue(member.EntityId);
                shieldPct = member.MaxHp > 0 ? (float)shieldValue / member.MaxHp : 0f;
                mitigation = shieldTrackingService.GetCombinedMitigation(member.EntityId);
            }
            _endangeredShieldPcts[candidateCount] = shieldPct;
            _endangeredMitigations[candidateCount] = mitigation;

            var isHealer = false;
            if (member is IPlayerCharacter pc)
            {
                isHealer = JobRegistry.IsHealer(pc.ClassJob.RowId);
            }
            _endangeredHealerBonuses[candidateCount] = isHealer ? 1f : 0f;

            var ttdScore = 0f;
            var survivability = HpPredictionService.GetSurvivabilityInfo(member.EntityId, member.CurrentHp, member.MaxHp);
            if (survivability.TimeUntilDeath < 10f)
            {
                ttdScore = 1f - (survivability.TimeUntilDeath / 10f);
            }
            _endangeredTtdScores[candidateCount] = ttdScore;

            candidateCount++;
        }

        if (candidateCount == 0)
            return null;

        IBattleChara? mostEndangered = null;
        float highestScore = float.MinValue;

        var weights = Configuration.Healing.GetEffectiveTriageWeights();

        for (var i = 0; i < candidateCount; i++)
        {
            var normalizedDamageRate = _endangeredDamageRates[i] / maxDamageRate;

            var normalizedAcceleration = 0f;
            if (_endangeredDamageAccelerations[i] > 0 && maxAcceleration > 0)
            {
                normalizedAcceleration = _endangeredDamageAccelerations[i] / maxAcceleration;
            }

            var score = (normalizedDamageRate * weights.DamageRate) +
                        (_endangeredTankBonuses[i] * weights.TankBonus) +
                        (_endangeredMissingHpPcts[i] * weights.MissingHp) +
                        (normalizedAcceleration * weights.DamageAcceleration) +
                        (_endangeredHealerBonuses[i] * weights.HealerBonus) +
                        (_endangeredTtdScores[i] * weights.TtdUrgency) -
                        (_endangeredShieldPcts[i] * weights.ShieldPenalty) -
                        (_endangeredMitigations[i] * weights.MitigationPenalty);

            if (score > highestScore)
            {
                highestScore = score;
                mostEndangered = _endangeredMembers[i];
            }
        }

        return mostEndangered;
    }

    #endregion

    /// <summary>Lowest predicted-HP member in range who needs priority healing and is below full.</summary>
    private IBattleChara? FindPriorityHealMember(IPlayerCharacter player, float rangeSquared)
    {
        IBattleChara? best = null;
        var bestPct = float.MaxValue;
        foreach (var member in GetAllPartyMembers(player))
        {
            if (member.IsDead || member.MaxHp == 0 || HasTranscendent(member))
                continue;
            if (Vector3.DistanceSquared(player.Position, member.Position) > rangeSquared)
                continue;

            var predictedHp = GetPredictedHp(member);
            if (predictedHp >= member.MaxHp || !NeedsPriorityHealing(member))
                continue;

            var pct = (float)predictedHp / member.MaxHp;
            if (pct < bestPct)
            {
                best = member;
                bestPct = pct;
            }
        }

        return best;
    }

    #region Party Health Metrics

    public (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealthMetrics(IPlayerCharacter player)
    {
        return CalculatePartyHealthMetrics(GetAllPartyMembers(player));
    }

    public static (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealthMetrics(IEnumerable<IBattleChara> members)
    {
        float totalHpPercent = 0;
        float lowestHp = 1f;
        int count = 0;
        int injured = 0;

        foreach (var member in members)
        {
            if (member.IsDead)
                continue;

            var hpPct = member.MaxHp > 0 ? (float)member.CurrentHp / member.MaxHp : 1f;
            totalHpPercent += hpPct;
            count++;

            if (hpPct < lowestHp)
                lowestHp = hpPct;

            if (hpPct < FFXIVConstants.InjuredHpThreshold)
                injured++;
        }

        return (count > 0 ? totalHpPercent / count : 1f, lowestHp, injured);
    }

    /// <summary>Members within the radius missing at least <paramref name="healAmount"/> HP.</summary>
    public (int count, List<uint> targetIds) CountPartyMembersNeedingAoEHeal(
        IPlayerCharacter player,
        float radiusSquared,
        int healAmount)
    {
        int count = 0;
        var targetIds = new List<uint>();

        foreach (var member in GetAllPartyMembers(player))
        {
            if (Vector3.DistanceSquared(player.Position, member.Position) > radiusSquared)
                continue;
            if (member.IsDead)
                continue;
            if (HasTranscendent(member))
                continue;

            var predictedHp = GetPredictedHp(member);
            var missingHp = member.MaxHp - predictedHp;

            if (healAmount <= missingHp)
            {
                count++;
                targetIds.Add(member.EntityId);
            }
        }

        return (count, targetIds);
    }

    #endregion
}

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

/// <summary>
/// Base class for healer party helpers.
/// Extends BasePartyHelper with HP prediction integration and common healing target logic.
/// </summary>
public abstract class HealerPartyHelper : BasePartyHelper, ISpikeTargetSource
{
    protected readonly HpPredictionService HpPredictionService;
    protected readonly Configuration Configuration;

    /// <summary>
    /// Default healing range squared (30y × 30y) used when subclass doesn't
    /// override. Matches the standard GCD-heal cast range shared by Cure,
    /// Physick, Diagnosis, and Benefic.
    /// </summary>
    protected const float DefaultHealingRangeSquared = 900f;

    // Pre-allocated arrays for endangered-member triage (avoids per-frame allocation).
    // Sized to MaxPartySize (8) — the hard cap on FFXIV party size.
    private readonly IBattleChara?[] _endangeredMembers = new IBattleChara?[MaxPartySize];
    private readonly float[] _endangeredDamageRates = new float[MaxPartySize];
    private readonly float[] _endangeredMissingHpPcts = new float[MaxPartySize];
    private readonly float[] _endangeredTankBonuses = new float[MaxPartySize];
    private readonly float[] _endangeredDamageAccelerations = new float[MaxPartySize];
    private readonly float[] _endangeredShieldPcts = new float[MaxPartySize];
    private readonly float[] _endangeredMitigations = new float[MaxPartySize];
    private readonly float[] _endangeredHealerBonuses = new float[MaxPartySize];
    private readonly float[] _endangeredTtdScores = new float[MaxPartySize];

    /// <summary>
    /// Raise status ID used to check for pending resurrections.
    /// </summary>
    protected const ushort RaiseStatusId = 148;

    /// <summary>
    /// Transcendent status ID — post-raise invulnerability where the player cannot act.
    /// Healing targets with this buff is wasteful since they are invulnerable.
    /// </summary>
    protected const ushort TranscendentStatusId = 2656;

    /// <summary>
    /// Status IDs where casting a single-target direct oGCD heal (Benediction,
    /// Tetragrammaton, Lustrate, Essential Dignity, Druochole) is guaranteed
    /// waste. Covers tank invulnerability abilities and delayed-trigger heals
    /// that overlap any heal we would cast in the same window.
    /// </summary>
    /// <remarks>
    /// This does NOT cover shields, regens, ground-targeted heals, or AoE
    /// party heals — those can still be useful during an invuln window
    /// (duration outlasts the invuln, party members other than the invuln
    /// tank still benefit, etc). Check only from handlers that cast a
    /// target-specific instant heal.
    /// </remarks>
    // NOTE: Walking Dead (811) is NOT in this list. Walking Dead kicks in
    // when Living Dead expires — the DRK MUST be healed back to full during
    // that window or they die. Skipping heals during Walking Dead would kill
    // the player. Only the pure invuln (Living Dead, 810) is included.
    private static readonly ushort[] NoHealStatusIds =
    {
        82,   // Hallowed Ground (PLD invuln)
        409,  // Holmgang (WAR invuln)
        810,  // Living Dead (DRK invuln — Walking Dead 811 intentionally excluded)
        1836, // Superbolide (GNB invuln)
        1220, // Excogitation (SCH delayed heal — triggers before our heal lands)
        2685, // Catharsis of Corundum (GNB delayed heal from Heart of Corundum)
    };

    /// <summary>
    /// Doom status IDs that only clear when the target reaches 100% HP.
    /// A Doomed player at 85% looks healthy to normal heuristics but will
    /// die if not topped off before Doom expires.
    /// </summary>
    private static readonly ushort[] DoomStatusIds =
    {
        910,  // Doom (ARR/HW — Pharos Sirius, Tam-Tara Hard, etc.)
        1769, // Doom (ShB — Eden's Verse, The Seat of Sacrifice, etc.)
        2976, // Doom (EW — TOP phase 6, Abyssos, etc.)
    };

    /// <summary>
    /// Damage-over-time effects heavy enough that the victim must be healed ahead of everyone else for
    /// as long as they last. Unlike Doom they don't clear at full HP; they just keep hitting.
    /// </summary>
    private static readonly ushort[] PriorityHealDotStatusIds =
    {
        4269, // False Prediction (Occult Crescent Phantom Oracle) — 50,000 potency to self when every
              // prophecy expires unplayed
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

    /// <summary>
    /// Gets predicted HP percent for a target using HP prediction service.
    /// </summary>
    public float GetHpPercent(IBattleChara target)
    {
        return HpPredictionService.GetPredictedHpPercent(target.EntityId, target.CurrentHp, target.MaxHp);
    }

    /// <summary>
    /// Gets predicted HP value for a target.
    /// </summary>
    public uint GetPredictedHp(IBattleChara target)
    {
        return HpPredictionService.GetPredictedHp(target.EntityId, target.CurrentHp, target.MaxHp);
    }

    #endregion

    #region Heal Target Finding

    /// <summary>
    /// Finds the lowest HP party member that needs healing.
    /// </summary>
    /// <param name="player">The player character.</param>
    /// <param name="rangeSquared">Maximum range squared for healing.</param>
    /// <param name="healAmount">Optional heal amount to check for overheal prevention.</param>
    /// <returns>The lowest HP party member or null if none need healing.</returns>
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

            // Doom forces max priority — Doom only clears at 100% HP, so even a
            // target at 85% will die if not topped. Treat as near-zero effective HP.
            // The LAN board covers the same case announced from another box (Necromancer
            // Deep Freeze, Oracle False Prediction) for members whose status list we can't
            // read from here. A heavy DoT (False Prediction) gets the same treatment.
            if (NeedsPriorityHealing(member))
                hpPercent = 0.01f;

            // Overheal prevention (skip for Doom targets — they need every heal)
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
    /// Finds a dead party member that needs resurrection, in raid TRIAGE order: healers first
    /// (they raise everyone else), then tanks (fight stability), then DPS — not raw party-list
    /// order (raid prep 2026-07-18; with two dead in an 8-man the old first-found pick could
    /// raise a DPS while the other healer stayed on the floor). Ties keep party order.
    /// </summary>
    /// <param name="player">The player character.</param>
    /// <param name="rangeSquared">Maximum range squared for resurrection.</param>
    /// <param name="includeAlliance">Also scan for dead alliance members OUTSIDE the party
    /// (instanced duties only) when the party has no raise candidate.</param>
    /// <returns>The highest-priority dead party member without raise pending, or null.</returns>
    /// <summary>
    /// Occult statuses 4262 "Resurrection Restricted" and 4263 "Resurrection Denied", which
    /// ordinary raises cannot beat.
    /// <para>
    /// NOT the cause of the CE raise failures — field-corrected 2026-08-02: normal revives DO
    /// work inside CE arenas. Kept because the check is cheap and its SILENCE is now evidence:
    /// if a raise fails in a CE and this never fires, resurrection blocking is ruled out rather
    /// than merely unexamined. Where it does apply, only Occult Raise lands.
    /// </para>
    /// </summary>
    public static readonly uint[] ResurrectionBlockedStatusIds = [4262, 4263];

    /// <summary>True when this corpse cannot be raised by ordinary means.</summary>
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

    /// <summary>Any dead ally carrying a resurrection block, whatever the range.</summary>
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
    /// Distance to the nearest dead party member IGNORING raise range, or null when nobody is
    /// down. Exists so "no target" can be told apart from "there is a body, it is just too far":
    /// the finder below filters by range, so an out-of-reach corpse is indistinguishable from an
    /// empty party — and nothing moves a healer toward a body, so in an open zone that state can
    /// persist for the whole fight while reading as though nobody needed raising.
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

            // Skip if already has Raise pending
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

        // Alliance fallback (2026-07-19 field report: SGE never raised a corpse in another
        // alliance party — raise spells CAN target them, but only the party list was scanned).
        // Own party always wins; the object-table scan only runs when the party has nobody.
        if (best == null && includeAlliance)
            best = FindDeadAllianceMemberNeedingRaise(ObjectTable, player, rangeSquared);

        return best;
    }

    /// <summary>
    /// Scans the object table for a dead PLAYER outside the party (any alliance member is a
    /// legal raise target). Instanced duties ONLY — never auto-raise strangers in the open
    /// world. Same triage order and pending-Raise skip as the party scan.
    /// </summary>
    public static IBattleChara? FindDeadAllianceMemberNeedingRaise(
        IObjectTable? objectTable, IPlayerCharacter player, float rangeSquared)
    {
        // Null-guard: mocked contexts (and the zone-transition window) may have no table.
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

    /// <summary>Raise triage: healer 0 → tank 1 → everyone else 2 (unresolvable jobs last-ish).</summary>
    public int RaiseTriageRank(IBattleChara member)
    {
        var jobId = TrustPartyRoleHelper.ResolveJobId(member, PartyList);
        if (JobRegistry.IsHealer(jobId)) return 0;
        if (JobRegistry.IsTank(jobId)) return 1;
        return 2;
    }

    /// <summary>
    /// Checks if a target has Raise status pending.
    /// </summary>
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

    /// <summary>
    /// Checks if a target has the Transcendent (post-raise invulnerability) buff.
    /// Players with this status are invulnerable and should not be healed.
    /// </summary>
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
    /// Checks whether a target is in a state where a single-target direct
    /// oGCD heal (Benediction/Tetragrammaton/Lustrate/Essential Dignity/
    /// Druochole) would be wasted — tank invuln active, or a delayed heal
    /// (Excogitation, Catharsis of Corundum) already covering them.
    /// </summary>
    /// <remarks>
    /// Call this from oGCD ST heal handlers only. Do not apply to shields,
    /// regens, ground targets, or AoE party heals — those have legitimate
    /// use during invuln windows (duration outlasts the invuln, or other
    /// non-invuln party members benefit).
    /// </remarks>
    public static bool HasNoHealStatus(IBattleChara chara)
    {
        if (chara.StatusList == null)
            return false;

        foreach (var status in chara.StatusList)
        {
            // Holmgang and Superbolide stop counting in their last seconds: they end with the tank at 1 HP
            if (IsNoHealStatusId(status.StatusId)
                && Daedalus.Services.Party.InvulnerabilityHealRule.StillSparesHealing(status.StatusId, status.RemainingTime))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Pure predicate: is the given status ID one of the NoHeal status IDs?
    /// Extracted from <see cref="HasNoHealStatus"/> so unit tests can exercise
    /// the ID list without having to fake Dalamud's <c>StatusList</c>.
    /// </summary>
    public static bool IsNoHealStatusId(uint statusId)
    {
        for (int i = 0; i < NoHealStatusIds.Length; i++)
        {
            if (NoHealStatusIds[i] == statusId)
                return true;
        }
        return false;
    }

    /// <summary>
    /// Checks whether a target has a Doom status that clears only at 100% HP.
    /// Doomed targets must be topped off or they die when Doom expires —
    /// normal HP-percent heuristics will under-prioritize them.
    /// </summary>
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
    /// Heal this member before anyone else, for as long as it isn't full: Doom (clears only at 100%),
    /// a heavy DoT such as the Oracle's False Prediction, or a request announced from another box.
    /// </summary>
    public static bool NeedsPriorityHealing(IBattleChara chara)
        => HasDoom(chara) || HasPriorityHealDot(chara) || NeedsAnnouncedTopOff(chara);

    /// <summary>
    /// The party member who must be healed to FULL now: Doomed (it clears only at 100%), under a heavy priority DoT,
    /// or announced from another box -- alive, below full, healable and within <paramref name="range"/>; the lowest
    /// HP of them when there are several. Null when nobody is.
    /// <para>Target selection already put such a member first (<see cref="FindLowestHpPartyMember"/> treats them as
    /// 1% HP), but every heal handler then read the member's real HP against its own threshold and let a Doomed
    /// tank at 85% through. Korha, 2026-09-26, died twice to his own Deep Freeze Doom at 83-85% HP while the Sage
    /// cast Dosis. The healers' DoomTopOffHandlers answer this instead of the thresholds.</para>
    /// </summary>
    /// <param name="needsTopOff">Who counts; <see cref="NeedsPriorityHealing"/> unless a test supplies another.</param>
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

    /// <summary>True when the member carries a DoT from <see cref="PriorityHealDotStatusIds"/>.</summary>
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

    /// <summary>Pure predicate over <see cref="PriorityHealDotStatusIds"/>.</summary>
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
    /// A LAN-announced "heal me to full" request (Necromancer Deep Freeze Dooms its caster).
    /// Complements <see cref="HasDoom"/>: the status read only works for members whose status
    /// list this client can see, the announcement crosses boxes regardless.
    /// </summary>
    public static bool NeedsAnnouncedTopOff(IBattleChara chara)
        => Daedalus.Services.Occult.DoomTopOffWatch.NeedsTopOff(chara.Name?.TextValue ?? string.Empty);

    /// <summary>
    /// Pure predicate: is the given status ID one of the Doom status IDs?
    /// </summary>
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

    /// <summary>
    /// Finds the most endangered party member using enhanced damage intake triage.
    /// Uses configurable weights including damage rate, tank bonus, missing HP,
    /// damage acceleration, shield/mitigation penalties, healer bonus, and TTD urgency.
    /// Single-pass algorithm with deferred normalization.
    /// </summary>
    /// <param name="player">The local player.</param>
    /// <param name="damageIntakeService">Service providing damage intake data.</param>
    /// <param name="healAmount">Minimum missing HP to consider (prevents overhealing). 0 skips the check.</param>
    /// <param name="damageTrendService">Optional service for damage acceleration data.</param>
    /// <param name="shieldTrackingService">Optional service for shield/mitigation data.</param>
    /// <param name="rangeSquared">Cast range squared for target filtering. Defaults to 30y.</param>
    /// <returns>The most endangered party member, or null if none need healing.</returns>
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

        // Doom / heavy DoT / announced top-off first, whatever the damage-intake scores say. The
        // triage below weighs damage rate and missing HP, and a Doomed member at 90% loses to any
        // bleeding tank — the inversion FindLowestHpPartyMember already corrects for.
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

    /// <summary>
    /// The lowest-HP member who needs priority healing (<see cref="NeedsPriorityHealing"/>) and isn't
    /// full, in range; null when there is none.
    /// </summary>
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

    /// <summary>
    /// Calculates party health metrics.
    /// </summary>
    public (float avgHpPercent, float lowestHpPercent, int injuredCount) CalculatePartyHealthMetrics(IPlayerCharacter player)
    {
        return CalculatePartyHealthMetrics(GetAllPartyMembers(player));
    }

    /// <summary>
    /// Calculates party health metrics from a pre-built member list.
    /// Use this overload when the caller already holds the party member list
    /// to avoid a second object-table scan.
    /// </summary>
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

    /// <summary>
    /// Counts party members needing AoE heal within a radius.
    /// </summary>
    /// <param name="player">The player character.</param>
    /// <param name="radiusSquared">AoE heal radius squared.</param>
    /// <param name="healAmount">The heal amount to consider for overheal prevention.</param>
    /// <returns>Count and list of target entity IDs.</returns>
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

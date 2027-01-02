using System;
using System.Collections.Generic;
using System.Numerics;
using Daedalus.Ipc;

namespace Daedalus.Services.Party;

/// <summary>
/// From the coordination window's off-tank picker; the tiebreaker when live aggro is ambiguous, so
/// both tanks never cross-Provoke.
/// </summary>
public enum TankSwapRole
{
    /// <summary>Live aggro decides the swap direction.</summary>
    Undesignated,
    /// <summary>Another tank is the designated off-tank.</summary>
    DesignatedMainTank,
    DesignatedOffTank,
}

/// <summary>
/// Coordination between Daedalus instances: heal overlap, cooldowns, reservations and tank swaps.
/// </summary>
public interface IPartyCoordinationService
{
    bool IsPartyCoordinationEnabled { get; }

    int RemoteInstanceCount { get; }

    bool HasRemoteHealers { get; }

    Guid InstanceId { get; }

    bool IsTargetReservedByOther(uint entityId);

    /// <param name="castTimeMs">0 for instant.</param>
    bool ReserveTarget(uint entityId, int healAmount, uint actionId, int castTimeMs = 0);

    /// <summary>
    /// Clears the local reservation and broadcasts.
    /// </summary>
    void OnHealLanded(uint entityId, int amount, uint actionId);

    void OnCooldownUsed(uint actionId, int recastTimeMs);

    /// <summary>
    /// Keyed by target entity id.
    /// </summary>
    IReadOnlyDictionary<uint, HealReservation> GetRemoteReservations();

    IReadOnlyList<RemoteDaedalusInstance> GetRemoteInstances();

    int GetRemotePendingHealAmount(uint entityId);

    #region AoE Heal Coordination

    bool IsAoEHealReservedByOther();

    /// <param name="castTimeMs">0 for instant.</param>
    void ReserveAoEHeal(uint actionId, int healPotency, int castTimeMs);

    #endregion

    #region Cooldown Coordination

    bool IsCooldownActiveRemotely(uint actionId);

    int GetRemoteCooldownCount(uint actionId);

    /// <summary>
    /// Seconds, or 0 when no remote has it on cooldown.
    /// </summary>
    float GetShortestRemoteCooldownRemaining(uint actionId);

    bool WasPartyMitigationUsedRecently(float withinSeconds = 3f);

    /// <summary>
    /// For staggering tank defensives.
    /// </summary>
    bool WasPersonalDefensiveUsedRecently(float withinSeconds = 3f);

    /// <summary>
    /// So both tanks do not spend invulns at once.
    /// </summary>
    bool WasInvulnerabilityUsedRecently(float withinSeconds = 5f);

    IReadOnlyList<RemoteCooldownInfo> GetRemoteCooldowns(uint actionId);

    /// <summary>
    /// For skipping an overlapping fire, e.g. Reprisal on Reprisal.
    /// </summary>
    /// <param name="withinSeconds">Match the effect duration: ~10s for Reprisal, ~15s for Feint and Addle.</param>
    bool WasActionUsedByOther(uint actionId, float withinSeconds);

    #endregion

    #region Raid Buff Coordination

    bool HasPendingRaidBuffIntent(float withinSeconds = 5f);

    IReadOnlyList<RemoteRaidBuffState> GetPendingRaidBuffIntents();

    bool IsInBurstWindow();

    /// <summary>
    /// Seconds, or 0 when not in burst.
    /// </summary>
    float GetBurstWindowRemaining();

    /// <param name="secondsUntilActivation">0 for immediate.</param>
    void AnnounceRaidBuffIntent(uint actionId, float secondsUntilActivation = 0f);

    /// <summary>
    /// Broadcasts the burst window start.
    /// </summary>
    void OnRaidBuffUsed(uint actionId, int recastTimeMs);

    /// <summary>
    /// True when aligned or when there is no remote data; false when desync exceeds the tolerance.
    /// </summary>
    /// <param name="toleranceSeconds">0 uses the config value.</param>
    bool IsRaidBuffAligned(uint actionId, float toleranceSeconds = 0f);

    bool HasRemoteDps { get; }

    BurstWindowState GetBurstWindowState();

    bool IsBurstImminentOrActive(float imminentSeconds = 5f);

    /// <summary>
    /// 0 when already active, -1 when unknown.
    /// </summary>
    float GetSecondsUntilBurst();

    #endregion

    #region Healer Gauge Coordination

    /// <param name="primary">Lily, Aetherflow, etc.</param>
    /// <param name="secondary">Blood Lily progress, Fairy Gauge, etc.</param>
    /// <param name="tertiary">Cards, Addersting, etc.</param>
    void BroadcastGaugeState(uint jobId, int primary, int secondary, int tertiary);

    RemoteHealerGaugeState? GetRemoteHealerGaugeState(Guid instanceId);

    IReadOnlyList<RemoteHealerGaugeState> GetAllRemoteHealerGaugeStates();

    bool IsAnyRemoteHealerResourceRich(int minimumPrimaryResource = 2);

    #endregion

    #region Healer Role Coordination

    void DeclareHealerRole(uint jobId, HealerRole role);

    /// <summary>
    /// With role Auto, decided by job priority.
    /// </summary>
    bool IsPrimaryHealer { get; }

    RemoteHealerRole? GetRemoteHealerRole(Guid instanceId);

    IReadOnlyList<RemoteHealerRole> GetAllRemoteHealerRoles();

    /// <summary>
    /// Lower is higher priority: WHM=1, AST=2, SCH=3, SGE=4.
    /// </summary>
    int GetHealerJobPriority(uint jobId);

    #endregion

    #region Ground Effect Coordination

    /// <param name="overlapThreshold">0-1, where 1 is complete overlap.</param>
    bool WouldOverlapWithRemoteGroundEffect(Vector3 position, uint actionId, float overlapThreshold = 0.5f);

    void OnGroundEffectPlaced(uint actionId, Vector3 position);

    IReadOnlyList<RemoteGroundEffect> GetActiveRemoteGroundEffects();

    bool IsRemoteGroundEffectActiveNear(Vector3 position, float radius = 8f);

    #endregion

    #region Resurrection Coordination

    bool IsRaiseTargetReservedByOther(uint entityId);

    /// <param name="castTimeMs">0 with Swiftcast.</param>
    bool ReserveRaiseTarget(uint entityId, uint actionId, int castTimeMs, bool usingSwiftcast);

    void ClearRaiseReservation(uint entityId);

    /// <summary>
    /// Keyed by target entity id.
    /// </summary>
    IReadOnlyDictionary<uint, RaiseReservation> GetRemoteRaiseReservations();

    #endregion

    #region Cleanse Coordination

    bool IsCleanseTargetReservedByOther(uint entityId);

    bool ReserveCleanseTarget(uint entityId, uint statusId, uint actionId, int debuffPriority);

    void ClearCleanseReservation(uint entityId);

    /// <summary>
    /// Keyed by target entity id.
    /// </summary>
    IReadOnlyDictionary<uint, CleanseReservation> GetRemoteCleanseReservations();

    #endregion

    #region Interrupt Coordination

    bool IsInterruptTargetReservedByOther(uint entityId);

    /// <param name="castTimeMs">The enemy's remaining cast time.</param>
    bool ReserveInterruptTarget(uint entityId, uint actionId, int castTimeMs);

    void ClearInterruptReservation(uint entityId);

    /// <summary>
    /// Keyed by target entity id.
    /// </summary>
    IReadOnlyDictionary<uint, InterruptReservation> GetRemoteInterruptReservations();

    #endregion

    #region Phantom Action Coordination

    bool IsPhantomActionReservedByOther(uint entityId, uint actionId);

    /// <summary>
    /// Call when the action dispatches, not while deciding, or every frame goes out on the wire.
    /// </summary>
    /// <returns>False when another instance already holds it.</returns>
    bool ReservePhantomAction(uint entityId, uint actionId);

    IReadOnlyDictionary<(uint EntityId, uint ActionId), PhantomActionReservation> GetRemotePhantomActionReservations();

    #endregion

    #region Tank Swap Coordination

    bool HasRemoteTank { get; }

    TankSwapReservation? GetPendingTankSwapRequest(uint targetEntityId);

    /// <summary>
    /// True while either tank has announced intent and awaits confirmation.
    /// </summary>
    bool IsTankSwapInProgress(uint targetEntityId);

    /// <param name="wantToTakeAggro">True to Provoke, false to Shirk.</param>
    bool RequestTankSwap(uint targetEntityId, bool wantToTakeAggro, int priority = 0);

    /// <summary>
    /// Call before the matching Provoke or Shirk.
    /// </summary>
    bool ConfirmTankSwap(uint targetEntityId);

    void ClearTankSwapReservation(uint targetEntityId);

    /// <summary>
    /// Keyed by target entity id.
    /// </summary>
    IReadOnlyDictionary<uint, TankSwapReservation> GetRemoteTankSwapReservations();

    /// <summary>
    /// The deliberate-swap Provoke gate.
    /// </summary>
    bool HasSwapConfirmation(uint targetEntityId);

    /// <summary>
    /// When aggro was given away, the giver is kept from Provoking the boss back for a short window.
    /// </summary>
    void RecordSwapCompleted(uint targetEntityId, bool tookAggro);

    bool WasRecentSwapGiver(uint targetEntityId);

    /// <summary>
    /// Set by the plugin each frame from the LAN off-tank designation.
    /// </summary>
    TankSwapRole LocalTankSwapRole { get; set; }

    /// <summary>
    /// Both tanks see it; only the one not holding aggro initiates.
    /// </summary>
    void ArmManualSwap();

    bool IsManualSwapArmed();

    #endregion

    /// <summary>
    /// Call once per frame.
    /// </summary>
    void Update(uint playerEntityId, uint jobId, bool isEnabled);

    /// <summary>
    /// Clears reservations and remote instances; called on leaving combat or changing zones.
    /// </summary>
    void Clear();
}

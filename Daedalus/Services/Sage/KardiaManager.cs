using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Data;
using Daedalus.Rotation.AsclepiusCore.Helpers;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Services.Sage;

/// <summary>Sage Kardia placement tracking. Swaps share a 5 s cooldown.</summary>
public sealed class KardiaManager : IKardiaManager
{
    private readonly IPartyList _partyList;
    private readonly IObjectTable _objectTable;
    private DateTime _lastSwapTime = DateTime.MinValue;
    private DateTime _sessionResetTime = DateTime.MinValue;
    private ulong _lastKnownKardiaTarget;
    private uint _lastKnownEntityId;
    // Set once Kardion is confirmed on an ally (any bearer, not only the tank). Survives Trust status-scan flicker.
    private bool _tankKardionConfirmed;
    private uint _confirmedTankEntityId;
    private DateTime _bearerAbsentSinceUtc = DateTime.MinValue;

    public const float SwapCooldown = 5f;

    // Wait after a zone change so the new party's tank has spawned before Kardia is placed.
    public const float PostZoneWarmupSeconds = 5f;

    // How long the confirmed bearer may be unresolvable before the latch drops (absorbs object-table flicker).
    // A dead bearer drops it at once: Kardion strips on death.
    public const float BearerAbsenceGraceSeconds = 3f;

    public const int KardiaHealPotency = 170;

    // Kardia healing bonus while Soteria is up, as a fraction.
    public const float SoteriaBoostPerStack = 0.70f;

    public KardiaManager(IPartyList partyList, IObjectTable objectTable)
    {
        _partyList = partyList;
        _objectTable = objectTable;
    }

    /// <summary>Game object id of the Kardia target; 0 when none.</summary>
    public ulong CurrentKardiaTarget => _lastKnownKardiaTarget;

    /// <summary>True if Kardion (status 2605) is on a tracked ally.</summary>
    public bool HasKardia => _hasKardionPlaced;

    private bool _hasKardionPlaced;

    public bool CanSwapKardia => (DateTime.Now - _lastSwapTime).TotalSeconds >= SwapCooldown;

    public float SwapCooldownRemaining
    {
        get
        {
            var elapsed = (float)(DateTime.Now - _lastSwapTime).TotalSeconds;
            return Math.Max(0f, SwapCooldown - elapsed);
        }
    }

    /// <summary>Refreshes Kardia placement from status effects; call every frame.</summary>
    public void UpdateKardiaTarget(IPlayerCharacter player)
    {
        if (player == null)
        {
            _lastKnownKardiaTarget = 0;
            _lastKnownEntityId = 0;
            _hasKardionPlaced = false;
            return;
        }

        // Verify the latched bearer still exists before trusting the latch.
        InvalidateLatchIfBearerGone(player);

        var tank = FindTankAlly(player);
        var allies = EnumerateAllies(player);

        if (_tankKardionConfirmed)
        {
            // The latch survives Trust status-scan failures and Kardia recast windows.
            _hasKardionPlaced = true;
            if (_lastKnownKardiaTarget == 0 && tank != null)
                RememberBearer(tank.GameObjectId, tank.EntityId);
            return;
        }

        if (AsclepiusStatusHelper.TryFindKardionBearer(
                player,
                _objectTable,
                _partyList,
                allies,
                tank,
                out var detectedId))
        {
            RememberBearer(detectedId);
            TryConfirmTankFromBearer(tank, detectedId);
            return;
        }

        if (AsclepiusStatusHelper.HasKardia(player))
        {
            _hasKardionPlaced = true;
            if (_lastKnownKardiaTarget == 0 && tank != null)
                RememberBearer(tank.GameObjectId, tank.EntityId);
            return;
        }

        if (HasRecentPlacementMemory())
        {
            _hasKardionPlaced = true;
            return;
        }

        if (_lastKnownKardiaTarget != 0)
        {
            if (_objectTable.SearchById(_lastKnownKardiaTarget) is IBattleChara lastTarget
                && AsclepiusStatusHelper.HasKardion(lastTarget, _objectTable, _partyList))
            {
                _hasKardionPlaced = true;
                return;
            }

            if (tank != null
                && MatchesTrackedTarget(tank)
                && AsclepiusStatusHelper.InferKardionOnTank(player, tank, _objectTable, _partyList))
            {
                _hasKardionPlaced = true;
                return;
            }
        }

        if (tank != null
            && AsclepiusStatusHelper.InferKardionOnTank(player, tank, _objectTable, _partyList))
        {
            RememberBearer(tank.GameObjectId, tank.EntityId);
            ConfirmTankKardion(tank);
            return;
        }

        if (!_tankKardionConfirmed)
        {
            _hasKardionPlaced = false;
            _lastKnownKardiaTarget = 0;
            _lastKnownEntityId = 0;
        }
    }

    /// <summary>Clears latched tank state (duty exit, disconnect, etc.).</summary>
    public void ResetSession()
    {
        ClearBearerState();
        _sessionResetTime = DateTime.Now;
    }

    private void ClearBearerState()
    {
        _tankKardionConfirmed = false;
        _confirmedTankEntityId = 0;
        _hasKardionPlaced = false;
        _lastKnownKardiaTarget = 0;
        _lastKnownEntityId = 0;
        _bearerAbsentSinceUtc = DateTime.MinValue;
    }

    /// <summary>Drops the bearer latch when the bearer is dead, or unresolvable for <see cref="BearerAbsenceGraceSeconds"/>.</summary>
    private void InvalidateLatchIfBearerGone(IPlayerCharacter player)
    {
        if (!_tankKardionConfirmed || _confirmedTankEntityId == 0)
        {
            _bearerAbsentSinceUtc = DateTime.MinValue;
            return;
        }

        var bearer = ResolveConfirmedBearer(player);
        if (bearer != null)
        {
            if (bearer.CurrentHp > 0)
            {
                _bearerAbsentSinceUtc = DateTime.MinValue;
                return;
            }

            // Kardion strips on death, so no grace.
            ClearBearerState();
            return;
        }

        if (_bearerAbsentSinceUtc == DateTime.MinValue)
        {
            _bearerAbsentSinceUtc = DateTime.Now;
            return;
        }

        if ((DateTime.Now - _bearerAbsentSinceUtc).TotalSeconds >= BearerAbsenceGraceSeconds)
            ClearBearerState();
    }

    private IBattleChara? ResolveConfirmedBearer(IPlayerCharacter player)
    {
        if (player.EntityId == _confirmedTankEntityId)
            return player;

        if (_partyList.Length > 0)
        {
            foreach (var member in _partyList)
            {
                if (member?.EntityId == _confirmedTankEntityId && member.GameObject is IBattleChara fromParty)
                    return fromParty;
            }
        }

        return _objectTable.SearchByEntityId(_confirmedTankEntityId) as IBattleChara;
    }

    /// <summary>True during the grace after a zone change, while the new party loads.</summary>
    public bool IsPostZoneWarmupActive =>
        (DateTime.Now - _sessionResetTime).TotalSeconds < PostZoneWarmupSeconds;

    private bool HasRecentPlacementMemory() =>
        (_lastKnownKardiaTarget != 0 || _lastKnownEntityId != 0) && SwapCooldownRemaining > 0;

    private void RememberBearer(ulong gameObjectId, uint entityId = 0)
    {
        _lastKnownKardiaTarget = gameObjectId;
        _lastKnownEntityId = entityId != 0 ? entityId : ResolveEntityId(gameObjectId);
        _hasKardionPlaced = true;
    }

    private uint ResolveEntityId(ulong gameObjectId)
    {
        if (gameObjectId == 0)
            return 0;

        if (_objectTable.SearchById(gameObjectId) is IBattleChara fromTable)
            return fromTable.EntityId;

        if (_partyList.Length > 0)
        {
            foreach (var member in _partyList)
            {
                if (member?.GameObject is IBattleChara fromParty
                    && fromParty.GameObjectId == gameObjectId)
                {
                    return fromParty.EntityId;
                }
            }
        }

        return 0;
    }

    private bool MatchesTrackedTarget(IBattleChara target) =>
        (_lastKnownKardiaTarget != 0 && _lastKnownKardiaTarget == target.GameObjectId)
        || (_lastKnownEntityId != 0 && _lastKnownEntityId == target.EntityId);

    /// <summary>Syncs memory with a bearer found by status scan or inference; does not touch the swap cooldown.</summary>
    public void SyncDetectedBearer(ulong bearerGameObjectId)
    {
        if (bearerGameObjectId == 0)
            return;

        RememberBearer(bearerGameObjectId);
    }

    /// <summary>Latches Kardion as confirmed on this bearer (any ally, despite the name) to suppress recasts.</summary>
    public void ConfirmTankKardion(IBattleChara tank)
    {
        if (tank == null)
            return;

        _tankKardionConfirmed = true;
        _confirmedTankEntityId = tank.EntityId;
        _bearerAbsentSinceUtc = DateTime.MinValue;
        RememberBearer(tank.GameObjectId, tank.EntityId);
    }

    public bool IsTankKardionLatched(uint targetEntityId) =>
        _tankKardionConfirmed
        && _confirmedTankEntityId != 0
        && targetEntityId == _confirmedTankEntityId;

    public bool ShouldBlockKardiaUse(IPlayerCharacter player, ulong targetGameObjectId)
    {
        if (targetGameObjectId == 0)
            return false;

        if (_objectTable.SearchById(targetGameObjectId) is IBattleChara target)
        {
            var tank = FindTankAlly(player);
            return ShouldBlockKardiaRecast(player, target, _objectTable, _partyList, tank);
        }

        if (_lastKnownKardiaTarget != 0 && _lastKnownKardiaTarget == targetGameObjectId)
            return _tankKardionConfirmed || _hasKardionPlaced || SwapCooldownRemaining > 0;

        return _tankKardionConfirmed;
    }

    /// <summary>Single gate for redundant Kardia casts.</summary>
    public bool ShouldBlockKardiaRecast(
        IPlayerCharacter player,
        IBattleChara target,
        IObjectTable objectTable,
        IPartyList partyList,
        IBattleChara? tank = null)
    {
        if (IsTankKardionLatched(target.EntityId))
            return true;

        if (_tankKardionConfirmed
            && _confirmedTankEntityId != 0
            && target.EntityId == _confirmedTankEntityId)
        {
            return true;
        }

        // Trust allies often omit Kardion (2605) from status lists, but the Sage's Kardia buff (2604) is readable.
        // The inference yields when memory says Kardion sits on someone else after a smart swap.
        if (tank != null
            && target.EntityId == tank.EntityId
            && (_lastKnownKardiaTarget == 0 || _lastKnownKardiaTarget == target.GameObjectId)
            && AsclepiusStatusHelper.HasKardia(player)
            && AsclepiusStatusHelper.InferKardionOnTank(player, tank, objectTable, partyList))
        {
            ConfirmTankKardion(tank);
            return true;
        }

        if (IsKardionOnTarget(player, target, objectTable, partyList, tank))
        {
            if (tank != null && target.EntityId == tank.EntityId)
                ConfirmTankKardion(tank);

            return true;
        }

        return false;
    }

    public bool IsKardionOnTarget(
        IPlayerCharacter player,
        IBattleChara target,
        IObjectTable objectTable,
        IPartyList partyList,
        IBattleChara? tank = null)
    {
        if (target.EntityId == player.EntityId)
        {
            // Solo: Kardia sits on the Sage, and the self-buff (2604) is the placement signal.
            return IsSolo(player) && AsclepiusStatusHelper.HasKardia(player);
        }

        if (_tankKardionConfirmed
            && _confirmedTankEntityId != 0
            && target.EntityId == _confirmedTankEntityId)
        {
            return true;
        }

        if (MatchesTrackedTarget(target) && (_hasKardionPlaced || SwapCooldownRemaining > 0))
            return true;

        if (AsclepiusStatusHelper.HasKardionFrom(target, player, objectTable, partyList))
            return true;

        if (AsclepiusStatusHelper.HasKardion(target, objectTable, partyList))
            return true;

        if (tank != null
            && target.EntityId == tank.EntityId
            && AsclepiusStatusHelper.TankHasKardion(
                player, tank, objectTable, partyList, _lastKnownKardiaTarget))
        {
            return true;
        }

        return false;
    }

    public void RecordSwap(ulong newTargetId)
    {
        _lastSwapTime = DateTime.Now;
        RememberBearer(newTargetId);
    }

    public void RecordSwap(ulong newTargetId, uint entityId)
    {
        _lastSwapTime = DateTime.Now;
        RememberBearer(newTargetId, entityId);
    }

    private void TryConfirmTankFromBearer(IBattleChara? tank, ulong bearerGameObjectId)
    {
        if (tank == null || bearerGameObjectId == 0)
            return;

        if (bearerGameObjectId == tank.GameObjectId
            || (_lastKnownEntityId != 0 && _lastKnownEntityId == tank.EntityId))
        {
            ConfirmTankKardion(tank);
        }
    }

    private void TryClearTankConfirmation(IPlayerCharacter player, IBattleChara? tank)
    {
    }

    public bool ShouldSwapKardia(float currentTargetHpPercent, float newTargetHpPercent, float swapThreshold, bool newTargetIsTank = false)
    {
        if (!CanSwapKardia)
            return false;

        if (currentTargetHpPercent > swapThreshold && newTargetHpPercent < swapThreshold)
        {
            // Minimum HP gap, so Kardia does not swap back and forth.
            return currentTargetHpPercent - newTargetHpPercent > 0.15f;
        }

        if (newTargetIsTank && currentTargetHpPercent > swapThreshold)
        {
            return true;
        }

        return false;
    }

    public bool HasSoteriaActive(IPlayerCharacter player)
    {
        if (player == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.SoteriaStatusId)
                return true;
        }

        return false;
    }

    public int GetSoteriaStacks(IPlayerCharacter player)
    {
        if (player == null)
            return 0;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.SoteriaStatusId)
                return status.Param;
        }

        return 0;
    }

    public bool HasPhilosophiaActive(IPlayerCharacter player)
    {
        if (player == null)
            return false;

        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SGEActions.PhilosophiaStatusId)
                return true;
        }

        return false;
    }

    /// <summary>True with no party and no Trust allies; Kardia then sits on the Sage.</summary>
    public bool IsSolo(IPlayerCharacter player)
    {
        if (_partyList.Length > 0)
            return false;

        foreach (var _ in EnumerateAllies(player))
            return false;

        return true;
    }

    private IBattleChara? FindTankAlly(IPlayerCharacter player)
    {
        // Use the shared resolver so multi-tank parties latch the same main tank the module targets.
        IBattleChara? fallback = null;
        var allies = new List<IBattleChara>();
        foreach (var ally in EnumerateAllies(player))
        {
            fallback ??= ally;
            allies.Add(ally);
        }

        if (allies.Count == 0)
            return null;

        var tank = TrustPartyRoleHelper.FindTankInParty(player, allies, _objectTable, _partyList);
        if (tank != null && JobRegistry.IsTank(TrustPartyRoleHelper.ResolveJobId(tank, _partyList)))
            return tank;

        foreach (var ally in allies)
        {
            if (JobRegistry.IsTank(TrustPartyRoleHelper.ResolveJobId(ally, _partyList)))
                return ally;
        }

        return fallback;
    }

    private IEnumerable<IBattleChara> EnumerateAllies(IPlayerCharacter player)
    {
        if (_partyList.Length > 0)
        {
            foreach (var member in _partyList)
            {
                if (member.EntityId == player.EntityId)
                    continue;

                IBattleChara? fromParty = member.GameObject as IBattleChara;
                if (fromParty != null)
                    yield return fromParty;

                if (_objectTable.SearchByEntityId(member.EntityId) is IBattleChara fromTable
                    && (fromParty == null || fromTable.EntityId != fromParty.EntityId))
                {
                    yield return fromTable;
                }
            }

            yield break;
        }

        foreach (var obj in _objectTable)
        {
            if (BasePartyHelper.IsValidTrustNpc(obj, out var npc))
                yield return npc!;
        }
    }
}

public interface IKardiaManager
{
    ulong CurrentKardiaTarget { get; }

    bool HasKardia { get; }

    bool CanSwapKardia { get; }

    float SwapCooldownRemaining { get; }

    void UpdateKardiaTarget(IPlayerCharacter player);

    void RecordSwap(ulong newTargetId);

    void RecordSwap(ulong newTargetId, uint entityId);

    void SyncDetectedBearer(ulong bearerGameObjectId);

    void ConfirmTankKardion(IBattleChara tank);

    bool IsTankKardionLatched(uint targetEntityId);

    void ResetSession();

    bool IsPostZoneWarmupActive { get; }

    bool ShouldBlockKardiaUse(IPlayerCharacter player, ulong targetGameObjectId);

    bool ShouldBlockKardiaRecast(
        IPlayerCharacter player,
        IBattleChara target,
        IObjectTable objectTable,
        IPartyList partyList,
        IBattleChara? tank = null);

    bool IsKardionOnTarget(
        IPlayerCharacter player,
        IBattleChara target,
        IObjectTable objectTable,
        IPartyList partyList,
        IBattleChara? tank = null);

    bool ShouldSwapKardia(float currentTargetHpPercent, float newTargetHpPercent, float swapThreshold, bool newTargetIsTank = false);

    bool HasSoteriaActive(IPlayerCharacter player);

    int GetSoteriaStacks(IPlayerCharacter player);

    bool HasPhilosophiaActive(IPlayerCharacter player);
}

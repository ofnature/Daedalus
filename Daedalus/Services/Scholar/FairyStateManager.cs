using System;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Daedalus.Data;

namespace Daedalus.Services.Scholar;

public sealed class FairyStateManager : IFairyStateManager
{
    private readonly IObjectTable _objectTable;

    // Durations in seconds.
    public const float SeraphDuration = 22f;

    public const float SeraphismDuration = 20f;

    public const float DissipationDuration = 30f;

    public FairyStateManager(IObjectTable objectTable)
    {
        _objectTable = objectTable;
    }

    public FairyState CurrentState
    {
        get
        {
            var player = _objectTable.LocalPlayer;
            if (player == null)
                return FairyState.None;

            // Dissipation first: it dismisses the fairy.
            if (HasDissipation(player))
                return FairyState.Dissipated;

            if (HasSeraphism(player))
                return FairyState.Seraphism;

            if (IsSeraphActive())
                return FairyState.Seraph;

            if (IsEosActive())
                return FairyState.Eos;

            return FairyState.None;
        }
    }

    public bool IsFairyAvailable => CurrentState is FairyState.Eos or FairyState.Seraph or FairyState.Seraphism;

    public bool IsSeraphOrSeraphismActive => CurrentState is FairyState.Seraph or FairyState.Seraphism;

    public bool IsDissipationActive => CurrentState == FairyState.Dissipated;

    public bool NeedsSummon => CurrentState == FairyState.None;

    public bool CanUseSeraphAbilities => CurrentState is FairyState.Seraph or FairyState.Seraphism;

    public bool CanUseEosAbilities => CurrentState == FairyState.Eos;

    public bool ShouldAvoidDissipation => CurrentState is FairyState.Seraph or FairyState.Seraphism;

    /// <summary>Seconds left on Seraphism or Dissipation; 0 otherwise. Seraph is a pet, not a status.</summary>
    public float GetSpecialStateDuration(IPlayerCharacter player)
    {
        var seraphismStatus = GetStatusDuration(player, SCHActions.SeraphismStatusId);
        if (seraphismStatus > 0)
            return seraphismStatus;

        var dissipationStatus = GetStatusDuration(player, SCHActions.DissipationStatusId);
        if (dissipationStatus > 0)
            return dissipationStatus;

        return 0;
    }

    private static bool HasDissipation(IPlayerCharacter player)
    {
        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SCHActions.DissipationStatusId)
                return true;
        }
        return false;
    }

    private static bool HasSeraphism(IPlayerCharacter player)
    {
        foreach (var status in player.StatusList)
        {
            if (status.StatusId == SCHActions.SeraphismStatusId)
                return true;
        }
        return false;
    }

    private static float GetStatusDuration(IPlayerCharacter player, ushort statusId)
    {
        foreach (var status in player.StatusList)
        {
            if (status.StatusId == statusId)
                return status.RemainingTime;
        }
        return 0;
    }

    // A Scholar's only pet is its fairy, so any owned pet that is not Seraph is Eos or Selene.
    // Detect by owner and pet subkind, not name: pet glamours change the name.
    private bool IsEosActive()
    {
        var pet = FindOwnedPet();
        if (pet == null)
            return false;

        return !IsSeraphPet(pet);
    }

    private bool IsSeraphActive()
    {
        var pet = FindOwnedPet();
        if (pet == null)
            return false;

        return IsSeraphPet(pet);
    }

    private IBattleNpc? FindOwnedPet()
    {
        var localPlayer = _objectTable.LocalPlayer;
        if (localPlayer == null)
            return null;

        var playerEntityId = localPlayer.EntityId;
        foreach (var obj in _objectTable)
        {
            if (obj is IBattleNpc npc &&
                npc.OwnerId == playerEntityId &&
                npc.BattleNpcKind == BattleNpcSubKind.Pet)
            {
                return npc;
            }
        }
        return null;
    }

    // Pet BaseIds: Eos 6, Selene 7, Seraph 14.
    private static bool IsSeraphPet(IBattleNpc npc)
    {
        const uint seraphBaseId = 14;
        if (npc.BaseId == seraphBaseId)
            return true;

        // Name fallback; Seraph is rarely glamoured.
        var name = npc.Name?.TextValue ?? "";
        return name.Contains("Seraph", StringComparison.OrdinalIgnoreCase);
    }
}

public interface IFairyStateManager
{
    FairyState CurrentState { get; }

    bool IsFairyAvailable { get; }

    bool IsSeraphOrSeraphismActive { get; }

    bool IsDissipationActive { get; }

    bool NeedsSummon { get; }

    bool CanUseSeraphAbilities { get; }

    bool CanUseEosAbilities { get; }

    bool ShouldAvoidDissipation { get; }

    float GetSpecialStateDuration(IPlayerCharacter player);
}

public enum FairyState
{
    None,

    Eos,

    Seraph,

    /// <summary>Level 100 transformation.</summary>
    Seraphism,

    Dissipated
}

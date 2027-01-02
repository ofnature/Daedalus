using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game;
using Daedalus.Compat;
using Daedalus.Data;

namespace Daedalus.Services.Targeting;

/// <summary>Filters battle NPCs that look hostile but cannot be damaged, using the game's action-target check.</summary>
public static class EnemyAttackability
{
    // One melee and one ranged probe.
    private static readonly uint[] DamageProbeActionIds =
    [
        ActionIds.HeavySwing,
        BLMActions.Blizzard.ActionId,
    ];

    public static bool IsExcludedBattleNpcKind(IBattleNpc npc)
    {
        var kind = (byte)npc.BattleNpcKind;
        return kind is BattleNpcKinds.Pet
            or BattleNpcKinds.Chocobo
            or BattleNpcKinds.NpcPartyMember;
    }

    /// <summary>Kind check only: a combatant, a boss part (a target of its own), or the unclassified kind quest and overworld mobs report.</summary>
    public static bool IsHostileBattleNpcKind(IBattleNpc npc)
        => (byte)npc.BattleNpcKind is BattleNpcKinds.Combatant or BattleNpcKinds.Part || npc.SubKind == 0;

    /// <summary>Probe-free check for movement: CanUseActionOnTarget returns false while the mob is out of range,
    /// so gating movement on it would park the character outside melee.</summary>
    public static bool IsMovementApproachable(IGameObject? target)
    {
        if (target is not IBattleNpc npc)
            return false;

        if (IsExcludedBattleNpcKind(npc))
            return false;

        if (!IsHostileBattleNpcKind(npc))
            return false;

        return npc.IsTargetable && !npc.IsDead;
    }

    public static bool IsPlayerAttackable(IGameObject target)
    {
        if (target is not IBattleNpc npc)
            return false;

        if (IsExcludedBattleNpcKind(npc))
            return false;

        if (!target.IsTargetable || target.IsDead)
            return false;

        if (FFXIVConstants.NeverAttackNameIds.Contains(npc.NameId))
            return false;

        return CanUseDamageActionOnTarget(target);
    }

    private static unsafe bool CanUseDamageActionOnTarget(IGameObject target)
    {
        try
        {
            var targetStruct = (FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject*)target.Address;
            if (targetStruct == null)
                return false;

            foreach (var actionId in DamageProbeActionIds)
            {
                if (ActionManager.CanUseActionOnTarget(actionId, targetStruct))
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }
}

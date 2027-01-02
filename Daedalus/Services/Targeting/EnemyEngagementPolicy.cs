using System;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Party;
using Dalamud.Plugin.Services;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Services.Targeting;

/// <summary>Which hostiles are fighting our side (party, alliance when opted in, Trust allies, their pets), not just in some fight.</summary>
internal static class EnemyEngagementPolicy
{
    /// <summary>The object id the game uses for "no target".</summary>
    private const ulong NoTarget = 0xE0000000;

    internal static bool IsPlayerEffectivelyInCombat(
        IPlayerCharacter player,
        Configuration configuration,
        IPartyList partyList,
        IObjectTable objectTable)
    {
        if ((player.StatusFlags & StatusFlags.InCombat) != 0)
            return true;

        if (configuration.EnableOnPartyInCombat
            && PartyCombatHelper.IsAnyGroupMemberInCombat(player, partyList, objectTable))
            return true;

        return false;
    }

    /// <summary>Whether mobs fighting the rest of the alliance count; in alliance raids another party often tags a mob first, with no combat flag for us.</summary>
    internal static bool IncludesAlliance(Configuration configuration)
        => configuration.Targeting.IncludeHostilesWithoutPersonalCombatFlag;

    /// <summary>Players are judged by party and alliance status flags. Trust allies go through <see cref="BasePartyHelper.IsValidTrustNpc"/>,
    /// since status flags are wrong on Trust avatars. Pets are judged by their owner, one hop only.</summary>
    internal static bool IsOnOurSide(
        IGameObject? obj,
        ulong localPlayerId,
        bool includeAlliance,
        Func<uint, IGameObject?> byEntityId,
        bool isOwnerLookup = false)
    {
        if (obj is null)
            return false;

        if (localPlayerId != 0 && obj.GameObjectId == localPlayerId)
            return true;

        if (obj is IPlayerCharacter pc)
        {
            var ours = includeAlliance
                ? StatusFlags.PartyMember | StatusFlags.AllianceMember
                : StatusFlags.PartyMember;
            return (pc.StatusFlags & ours) != 0;
        }

        if (obj is IBattleNpc npc)
        {
            if (BasePartyHelper.IsValidTrustNpc(npc, out _))
                return true;

            // A mob chewing on a carbuncle, fairy or chocobo is fighting whoever owns it.
            if (!isOwnerLookup && npc.OwnerId is not (0 or (uint)NoTarget)
                && byEntityId(npc.OwnerId) is { } owner)
                return IsOnOurSide(owner, localPlayerId, includeAlliance, byEntityId, isOwnerLookup: true);
        }

        return false;
    }

    /// <summary>Our own id is recognised before any lookup, so it never depends on the object table this frame.</summary>
    internal static Func<ulong, bool> OurSideResolver(
        ulong localPlayerId,
        bool includeAlliance,
        Func<ulong, IGameObject?> byId,
        Func<uint, IGameObject?> byEntityId)
        => id => (localPlayerId != 0 && id == localPlayerId)
                 || IsOnOurSide(byId(id), localPlayerId, includeAlliance, byEntityId);

    /// <summary>The enemy's current target is on our side.</summary>
    internal static bool IsFightingOurSide(IBattleNpc enemy, Func<ulong, bool> isOurSide)
        => enemy.TargetObjectId is not (0 or NoTarget) && isOurSide(enemy.TargetObjectId);

    /// <summary>The enemy is on a player outside our side; its combat flag looks like ours. Only players count.</summary>
    internal static bool IsFightingStranger(
        IBattleNpc enemy,
        Func<ulong, bool> isOurSide,
        Func<ulong, IGameObject?> byId)
    {
        var victim = enemy.TargetObjectId;
        if (victim is 0 or NoTarget || isOurSide(victim))
            return false;

        return byId(victim) is IPlayerCharacter;
    }

    /// <summary>A mob hitting someone on our side who is neither us nor a tank: one the tank should be holding.</summary>
    internal static bool IsLooseOnAlly(
        IBattleNpc enemy,
        ulong localPlayerId,
        Func<ulong, bool> isOurSide,
        Func<ulong, bool> isTank)
    {
        var victim = enemy.TargetObjectId;
        if (victim is 0 or NoTarget || victim == localPlayerId)
            return false;

        return isOurSide(victim) && !isTank(victim);
    }

    /// <summary>Drives AoE counts, pack time-to-kill and the nearest pick; a wrong yes lets an AoE clip and pull the mob.</summary>
    internal static bool IsEnemyInTheFight(IBattleNpc enemy, Func<ulong, bool> isOurSide)
    {
        if ((enemy.StatusFlags & StatusFlags.InCombat) != 0)
            return true;

        return IsFightingOurSide(enemy, isOurSide);
    }

    /// <summary>Enemies for aggregate strategies, AoE counts and combat retarget; the alliance setting applies only while in combat.</summary>
    internal static bool ShouldIncludeEnemyForTargeting(
        IBattleNpc enemy,
        ulong currentTargetId,
        bool playerEffectivelyInCombat,
        Func<ulong, bool> isOurSide)
    {
        if ((enemy.StatusFlags & StatusFlags.InCombat) != 0)
            return true;

        // The user's own hard target is always deliberate, pulled or not.
        if (currentTargetId != 0 && enemy.GameObjectId == currentTargetId)
            return true;

        if (!playerEffectivelyInCombat)
            return false;

        return IsFightingOurSide(enemy, isOurSide);
    }
}

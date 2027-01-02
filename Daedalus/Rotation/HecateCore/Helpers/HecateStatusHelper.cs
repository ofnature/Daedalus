using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Rotation.HecateCore.Helpers;

public sealed class HecateStatusHelper : BaseStatusHelper
{
    #region Proc Buffs

    public bool HasFirestarter(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.Firestarter);

    public float GetFirestarterRemaining(IBattleChara player)
        => GetStatusRemaining(player, BLMActions.StatusIds.Firestarter);

    public bool HasThunderhead(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.Thunderhead);

    public float GetThunderheadRemaining(IBattleChara player)
        => GetStatusRemaining(player, BLMActions.StatusIds.Thunderhead);

    #endregion

    #region Self Buffs

    public bool HasTriplecast(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.Triplecast);

    public int GetTriplecastStacks(IBattleChara player)
        => GetStatusStacks(player, BLMActions.StatusIds.Triplecast);

    /// <summary>Whether a Ley Lines circle exists (status 737), whether or not the player stands in it.</summary>
    public bool HasLeyLines(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.LeyLines);

    /// <summary>Whether the player is inside their circle and getting the haste (status 738).</summary>
    public bool InCircleOfPower(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.CircleOfPower);

    public float GetLeyLinesRemaining(IBattleChara player)
        => GetStatusRemaining(player, BLMActions.StatusIds.LeyLines);

    public bool HasManaward(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.Manaward);

    public bool HasSurecast(IBattleChara player)
        => HasStatus(player, BLMActions.StatusIds.Surecast);

    #endregion

    #region Target Debuffs (Thunder DoTs)

    /// <summary>Whether any Thunder DoT from this player is on the target.</summary>
    public bool HasThunderDoT(IBattleChara target, uint sourceId)
    {
        return HasStatusFromSource(target, BLMActions.StatusIds.Thunder, sourceId) ||
               HasStatusFromSource(target, BLMActions.StatusIds.Thunder3, sourceId) ||
               HasStatusFromSource(target, BLMActions.StatusIds.HighThunder, sourceId) ||
               HasStatusFromSource(target, BLMActions.StatusIds.Thunder2, sourceId) ||
               HasStatusFromSource(target, BLMActions.StatusIds.Thunder4, sourceId) ||
               HasStatusFromSource(target, BLMActions.StatusIds.HighThunder2, sourceId);
    }

    /// <summary>Longest remaining duration of any Thunder DoT from this player on the target.</summary>
    public float GetThunderDoTRemaining(IBattleChara target, uint sourceId)
    {
        var remaining = 0f;

        remaining = System.Math.Max(remaining, GetStatusRemainingFromSource(target, BLMActions.StatusIds.Thunder, sourceId));
        remaining = System.Math.Max(remaining, GetStatusRemainingFromSource(target, BLMActions.StatusIds.Thunder3, sourceId));
        remaining = System.Math.Max(remaining, GetStatusRemainingFromSource(target, BLMActions.StatusIds.HighThunder, sourceId));
        remaining = System.Math.Max(remaining, GetStatusRemainingFromSource(target, BLMActions.StatusIds.Thunder2, sourceId));
        remaining = System.Math.Max(remaining, GetStatusRemainingFromSource(target, BLMActions.StatusIds.Thunder4, sourceId));
        remaining = System.Math.Max(remaining, GetStatusRemainingFromSource(target, BLMActions.StatusIds.HighThunder2, sourceId));

        return remaining;
    }

    #endregion

}

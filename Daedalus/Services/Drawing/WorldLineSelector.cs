using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Drawing;

public enum TreasureTier
{
    Unknown,
    Bronze,
    Silver,
    Gold,
}

/// <summary>Picks the world objects a guide line is drawn to. Occult Crescent ids and tier models from BOCCHI.</summary>
public static class WorldLineSelector
{
    /// <summary>EventObj BaseId of an Occult Crescent carrot spot, the same in both Horns.</summary>
    public const uint CarrotBaseId = 2010139;

    /// <summary>
    /// The pot FATE gold coffer: an EventObj, not Treasure, so the scenery-model path never sees it.
    /// The family is consecutive (2014743 is bronze, 2014742 probably silver).
    /// </summary>
    public const uint PotGoldCofferBaseId = 2014741;

    public const uint PotBronzeCofferBaseId = 2014743;

    // Other Occult EventObj ids: bunny chest 2012936, knowledge crystal 2007457, trap 2014584, big trap 2014585.

    /// <summary>
    /// ExportedSG rows of the coffer models sgbg_w_tbx_001_01a to _003_01a. Bronze and silver from BOCCHI; gold is
    /// inferred from the sequence.
    /// </summary>
    private const uint BronzeSceneryId = 1596;
    private const uint SilverSceneryId = 1597;
    private const uint GoldSceneryId = 1598;

    /// <summary>Everything that is not a creature.</summary>
    public static bool IsLabelCandidate(ObjectKind kind) =>
        kind is not (ObjectKind.None or ObjectKind.Pc or ObjectKind.BattleNpc or ObjectKind.Companion
            or ObjectKind.Retainer or ObjectKind.Mount or ObjectKind.Ornament);

    /// <summary>An opened coffer stops being targetable, which drops its line.</summary>
    public static bool IsChestLineCandidate(IGameObject obj, Vector3 origin, float maxDistance)
    {
        var isCoffer = obj.ObjectKind == ObjectKind.Treasure
            || (obj.ObjectKind == ObjectKind.EventObj && obj.BaseId == PotGoldCofferBaseId);
        if (!isCoffer) return false;
        if (obj.IsDead || !obj.IsTargetable) return false;

        return WithinRange(obj, origin, maxDistance);
    }

    /// <summary>For coffers outside the Treasure sheet.</summary>
    public static TreasureTier TierFromCofferBaseId(uint baseId) =>
        baseId == PotGoldCofferBaseId ? TreasureTier.Gold : TreasureTier.Unknown;

    /// <summary>Matched on BaseId: carrots share EventObj with every door and trigger and are not reliably targetable.</summary>
    public static bool IsCarrotLineCandidate(IGameObject obj, Vector3 origin, float maxDistance)
    {
        if (obj.ObjectKind != ObjectKind.EventObj) return false;
        if (obj.BaseId != CarrotBaseId) return false;
        if (obj.IsDead) return false;

        return WithinRange(obj, origin, maxDistance);
    }

    public static TreasureTier TierFromSceneryId(uint sceneryId) => sceneryId switch
    {
        BronzeSceneryId => TreasureTier.Bronze,
        SilverSceneryId => TreasureTier.Silver,
        GoldSceneryId => TreasureTier.Gold,
        _ => TreasureTier.Unknown,
    };

    private static bool WithinRange(IGameObject obj, Vector3 origin, float maxDistance)
    {
        if (maxDistance <= 0f) return false;

        return Vector3.DistanceSquared(origin, obj.Position) <= maxDistance * maxDistance;
    }
}

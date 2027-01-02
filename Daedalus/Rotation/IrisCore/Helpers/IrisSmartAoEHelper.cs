using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Daedalus.Data;
using Daedalus.Rotation.IrisCore.Context;
using Daedalus.Services;
using Daedalus.Services.Targeting;
namespace Daedalus.Rotation.IrisCore.Helpers;

public static class IrisSmartAoEHelper
{
    public static ulong ResolveGcdTargetId(
        ISmartAoEService? smartAoEService,
        IIrisContext context,
        IBattleChara defaultTarget,
        uint actionId,
        bool useAoeBranch)
    {
        if (!useAoeBranch || smartAoEService is null)
            return defaultTarget.GameObjectId;

        var minTargets = context.Configuration.Pictomancer.AoEMinTargets;
        if (context.NearbyEnemyCount < minTargets)
            return defaultTarget.GameObjectId;

        var result = smartAoEService.FindBestAoETarget(
            actionId,
            FFXIVConstants.CasterTargetingRange,
            context.Player,
            recordPrediction: true);

        return result.Target?.GameObjectId ?? defaultTarget.GameObjectId;
    }

    /// <summary>Raises the raw enemy count to the Smart AoE hit count for Fire II, only when the pack is within one of the threshold.</summary>
    public static int RefineEnemyCountForAoE(
        ISmartAoEService? smartAoEService,
        IIrisContext context,
        int rawEnemyCount)
        => RefineEnemyCountForAoE(smartAoEService, context.Player, context.Configuration, rawEnemyCount);

    public static int RefineEnemyCountForAoE(
        ISmartAoEService? smartAoEService,
        IPlayerCharacter player,
        Configuration configuration,
        int rawEnemyCount)
    {
        if (smartAoEService is null || !configuration.Pictomancer.EnableAoERotation)
            return rawEnemyCount;

        if (player.Level < PCTActions.Fire2InRed.MinLevel)
            return rawEnemyCount;

        // Smart geometry over-counts, so a pack far below the threshold keeps its raw count.
        var minTargets = configuration.Pictomancer.AoEMinTargets;
        if (rawEnemyCount + 1 < minTargets)
            return rawEnemyCount;

        var smart = smartAoEService.FindBestAoETarget(
            PCTActions.Fire2InRed.ActionId,
            FFXIVConstants.CasterTargetingRange,
            player,
            recordPrediction: false);

        return smart.HitCount > rawEnemyCount ? smart.HitCount : rawEnemyCount;
    }
}

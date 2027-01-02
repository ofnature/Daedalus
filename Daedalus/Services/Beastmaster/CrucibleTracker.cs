using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Daedalus.Data;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;

namespace Daedalus.Services.Beastmaster;

/// <param name="Board">Null outside the Crucible.</param>
/// <param name="Enemy">The target if it is a board enemy, else the nearest, or null.</param>
/// <param name="Lineup">Everyone in that enemy's battle, leader first.</param>
public sealed record CrucibleSnapshot(CrucibleBoard? Board, CrucibleEnemy? Enemy, IReadOnlyList<CrucibleEnemy> Lineup)
{
    public static readonly CrucibleSnapshot None = new(null, null, []);

    public bool OnBoard => Board != null;
}

/// <summary>
/// Which Crucible board the player is on and which enemy they are fighting. <see cref="Current"/> is static because
/// rotations read a copy of the configuration and would never see an instance value.
/// </summary>
public sealed class CrucibleTracker
{
    /// <summary>Reach for the nearest enemy when nothing is targeted.</summary>
    public const float NearbyYalms = 40f;

    private readonly CrucibleIndex _index;

    public CrucibleTracker(CrucibleIndex index)
    {
        _index = index;
        CurrentIndex = index;
    }

    /// <summary>For code without a tracker, such as the autopilot's shop picks.</summary>
    public static CrucibleIndex CurrentIndex { get; private set; } = CrucibleIndex.Empty;

    public static CrucibleSnapshot Current { get; private set; } = CrucibleSnapshot.None;

    public CrucibleIndex Index => _index;

    /// <summary>Framework thread, every frame.</summary>
    public void Update(uint territoryId, IPlayerCharacter? player, IGameObject? target, IObjectTable objects)
    {
        var board = _index.BoardForTerritory(territoryId);
        if (board == null || player == null)
        {
            Current = board == null ? CrucibleSnapshot.None : new CrucibleSnapshot(board, null, []);
            return;
        }

        var enemy = target is IBattleNpc targeted && !targeted.IsDead ? _index.FindEnemy(board, targeted.NameId) : null;
        if (enemy == null)
        {
            enemy = objects.OfType<IBattleNpc>()
                .Where(n => !n.IsDead && Vector3.Distance(n.Position, player.Position) <= NearbyYalms)
                .OrderBy(n => Vector3.Distance(n.Position, player.Position))
                .Select(n => _index.FindEnemy(board, n.NameId))
                .FirstOrDefault(e => e != null);
        }

        Current = new CrucibleSnapshot(board, enemy, enemy == null ? [] : _index.EnemiesInBattle(enemy.Battle));
    }
}

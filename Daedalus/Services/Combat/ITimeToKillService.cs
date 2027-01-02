using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Combat;

/// <summary>Estimates enemy time-to-kill by sampling HP over time, as RSR's ObjectHelper.GetTTK does.</summary>
public interface ITimeToKillService
{
    /// <summary>Call once per frame; sampling is throttled to about 1 Hz.</summary>
    void Update(IEnumerable<IBattleChara> enemies);

    /// <summary>Seconds, or float.MaxValue when unknown or HP is not falling.</summary>
    float GetTtkSeconds(IBattleChara enemy);

    float GetTtkSeconds(ulong gameObjectId);

    /// <summary>float.MaxValue when nothing is tracked.</summary>
    float AverageTtk { get; }

    void Clear();
}

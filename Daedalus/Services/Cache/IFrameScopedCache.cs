using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Cache;

/// <summary>Caches data that does not change within a frame; call InvalidateAll() at the start of each frame.</summary>
public interface IFrameScopedCache
{
    /// <summary>DateTime.UtcNow, read once per frame.</summary>
    DateTime CurrentTime { get; }

    ulong FrameNumber { get; }

    void InvalidateAll();

    /// <summary>Null results are not cached.</summary>
    T GetOrCompute<T>(string key, Func<T> compute);

    bool TryGetCached<T>(string key, out T? value);

    void SetCached<T>(string key, T value);

    /// <summary>Uses the "PartyMembers" key internally.</summary>
    IReadOnlyList<IBattleChara> GetPartyMembers(
        IPlayerCharacter player,
        Func<IPlayerCharacter, IEnumerable<IBattleChara>> computeMembers);

    /// <summary>Uses the "PlayerStats_{level}" key internally.</summary>
    (int Mind, int Determination, int WeaponDamage) GetPlayerStats(
        int level,
        Func<int, (int, int, int)> computeStats);
}

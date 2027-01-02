using System.Collections.Generic;
using Daedalus.Models;

namespace Daedalus.Services.Party;

public interface IShieldTrackingService
{
    /// <summary>
    /// Call each frame.
    /// </summary>
    void Update();

    IReadOnlyList<ShieldInfo> GetShields(uint targetId);

    IReadOnlyList<MitigationBuff> GetMitigations(uint targetId);

    int GetTotalShieldValue(uint targetId);

    /// <summary>
    /// Stacks multiplicatively: 20% and 10% give 1 - (0.8 * 0.9) = 28%.
    /// </summary>
    float GetCombinedMitigation(uint targetId);

    /// <summary>
    /// Current HP plus shields.
    /// </summary>
    uint GetEffectiveHp(uint targetId, uint currentHp);

    uint GetEffectiveHpWithPending(uint targetId, uint currentHp, int pendingHeals);

    bool HasAnyShield(uint targetId);

    bool HasShield(uint targetId, uint statusId);

    bool HasAnyMitigation(uint targetId);

    bool IsInvulnerable(uint targetId);

    IReadOnlyDictionary<uint, IReadOnlyList<ShieldInfo>> GetAllShields();

    IReadOnlyDictionary<uint, IReadOnlyList<MitigationBuff>> GetAllMitigations();

    /// <summary>
    /// Call on zone or party change.
    /// </summary>
    void Clear();
}

using System.Collections.Generic;

namespace Daedalus.Data;

/// <summary>Ground-targeted healing zones that Daedalus instances coordinate so they do not overlap.</summary>
public static class CoordinatedGroundEffects
{
    public readonly struct GroundEffectInfo
    {
        public uint ActionId { get; init; }

        /// <summary>Yalms.</summary>
        public float Radius { get; init; }

        /// <summary>Seconds.</summary>
        public float Duration { get; init; }

        public int RecastTimeMs { get; init; }
    }

    public static readonly GroundEffectInfo Asylum = new()
    {
        ActionId = ActionIds.Asylum,
        Radius = 8f,
        Duration = 24f,
        RecastTimeMs = 90_000,
    };

    public static readonly GroundEffectInfo SacredSoil = new()
    {
        ActionId = ActionIds.SacredSoil,
        Radius = 8f,
        Duration = 15f,
        RecastTimeMs = 30_000,
    };

    public static readonly GroundEffectInfo EarthlyStar = new()
    {
        ActionId = ActionIds.EarthlyStar,
        Radius = 8f,
        Duration = 20f, // time before it detonates on its own
        RecastTimeMs = 60_000,
    };

    public static readonly GroundEffectInfo Kerachole = new()
    {
        ActionId = ActionIds.Kerachole,
        Radius = 8f,
        Duration = 15f,
        RecastTimeMs = 30_000,
    };

    public static readonly Dictionary<uint, GroundEffectInfo> Effects = new()
    {
        { Asylum.ActionId, Asylum },
        { SacredSoil.ActionId, SacredSoil },
        { EarthlyStar.ActionId, EarthlyStar },
        { Kerachole.ActionId, Kerachole },
    };

    public static bool IsCoordinatedGroundEffect(uint actionId)
        => Effects.ContainsKey(actionId);

    public static GroundEffectInfo? GetEffectInfo(uint actionId)
        => Effects.TryGetValue(actionId, out var info) ? info : null;

    public static float GetRadius(uint actionId)
        => Effects.TryGetValue(actionId, out var info) ? info.Radius : 8f;

    public static float GetDuration(uint actionId)
        => Effects.TryGetValue(actionId, out var info) ? info.Duration : 15f;
}

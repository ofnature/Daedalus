using System;
using System.Numerics;

namespace Daedalus.Services.Targeting;

/// <summary>How an attack spreads past the enemy it is aimed at.</summary>
public enum AreaSplashKind : byte
{
    /// <summary>One enemy only.</summary>
    None,

    /// <summary>A circle around the aim point.</summary>
    Circle,

    /// <summary>A cone from the caster towards the aim point.</summary>
    Cone,

    /// <summary>A line from the caster through the aim point.</summary>
    Line,
}

/// <summary>
/// The area an attack hits besides its target — what <see cref="IdleSplashPolicy"/> needs to know whether
/// a mob standing next to the fight would be hit too.
/// <para>
/// Eureka Pyros, 2026-12-07: with the enemy-count checks already guarded, the attacks that splash without
/// asking how many enemies there are still pulled — Hammer Stamp, Mog of the Ages and Phlegma were each
/// followed within seconds by a fresh mob on the caster, and an Earthly Star's explosion brought the one
/// that killed both healers.
/// </para>
/// </summary>
/// <param name="Kind">The shape.</param>
/// <param name="Range">Circle radius, or cone / line length, in yalms.</param>
/// <param name="Width">Line width in yalms; unused for the other shapes.</param>
public readonly record struct AreaSplash(AreaSplashKind Kind, float Range, float Width = 0f)
{
    /// <summary>
    /// Half-angle credited to every cone. The game's cones are 90 or 120 degrees wide; the wider one is
    /// assumed, so a narrow cone is held slightly more often than it has to be and never too rarely.
    /// </summary>
    internal const float ConeHalfAngle = 60f * MathF.PI / 180f;

    /// <summary>Width used for a line whose sheet row carries none.</summary>
    internal const float DefaultLineWidth = 4f;

    public static AreaSplash Circle(float radius) => new(AreaSplashKind.Circle, radius);

    /// <summary>
    /// The shape from the game's Action sheet (CastType, EffectRange, XAxisModifier). Cast types this does
    /// not know are single target: an unknown shape is not guarded, as before.
    /// </summary>
    public static AreaSplash FromSheet(byte castType, float effectRange, float xAxisModifier)
    {
        if (effectRange <= 0f)
            return default;

        return castType switch
        {
            2 or 5 or 6 or 7 => Circle(effectRange),
            3 or 13 => new AreaSplash(AreaSplashKind.Cone, effectRange),
            4 or 8 or 12 => new AreaSplash(AreaSplashKind.Line, effectRange,
                xAxisModifier > 0f ? xAxisModifier : DefaultLineWidth),
            _ => default,
        };
    }

    /// <summary>
    /// Would the area reach a mob at <paramref name="mob"/>? Measured on the ground plane and to the edge
    /// of the mob's hitbox, as the game does.
    /// </summary>
    /// <param name="caster">Where the caster stands (origin of a cone or line).</param>
    /// <param name="aim">The target's position, or the ground point (centre of a circle).</param>
    public bool Reaches(Vector3 caster, Vector3 aim, Vector3 mob, float mobHitbox)
    {
        if (Kind == AreaSplashKind.None)
            return false;

        var reach = Range + mobHitbox;
        if (Kind == AreaSplashKind.Circle)
            return new Vector2(mob.X - aim.X, mob.Z - aim.Z).Length() <= reach;

        var toMob = new Vector2(mob.X - caster.X, mob.Z - caster.Z);
        var distance = toMob.Length();
        var facing = new Vector2(aim.X - caster.X, aim.Z - caster.Z);

        // Standing on the aim point there is no direction to speak of: anything in reach counts.
        if (facing.LengthSquared() < 0.0001f)
            return distance <= reach;

        facing = Vector2.Normalize(facing);
        var along = Vector2.Dot(toMob, facing);

        if (Kind == AreaSplashKind.Line)
        {
            var sideways = MathF.Abs(toMob.X * facing.Y - toMob.Y * facing.X);
            return along >= -mobHitbox && along <= reach && sideways <= Width * 0.5f + mobHitbox;
        }

        if (distance > reach)
            return false;
        if (distance <= mobHitbox)
            return true;

        var angle = MathF.Acos(Math.Clamp(along / distance, -1f, 1f));
        return angle <= ConeHalfAngle + MathF.Asin(MathF.Min(1f, mobHitbox / distance));
    }
}

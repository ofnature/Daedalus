using Daedalus.Data;
using Daedalus.Models.Action;
using Daedalus.Rotation.Common.Scheduling;

namespace Daedalus.Rotation.ProteusCore.Helpers;

/// <summary>How a plain damage spell reaches its targets — decides who it is cast at and what it can hit.</summary>
public enum BluFillerShape
{
    /// <summary>One enemy.</summary>
    Single,

    /// <summary>Cast at an enemy, splashes around it.</summary>
    TargetCircle,

    /// <summary>Point-blank around the caster — the count MUST be caster-anchored.</summary>
    SelfCircle,

    /// <summary>Cone in front of the caster — cast on SELF, so the game never turns the toon for it.</summary>
    SelfCone,

    /// <summary>Line through an enemy — cast at it, so auto-face applies.</summary>
    Line,
}

/// <summary>One plain-damage spell the filler ladder may pick.</summary>
/// <param name="Behavior">The scheduler behavior (carries the shared toggle).</param>
/// <param name="Shape">Reach.</param>
/// <param name="Physical">Physical spells eat Whistle / Tingle, so they are held while a Triple Trident is being set up.</param>
/// <param name="Jump">Moves the caster onto the target — only from close range.</param>
/// <param name="Falloff">False when every enemy takes full potency.</param>
public sealed record BluFillerSpell(
    AbilityBehavior Behavior, BluFillerShape Shape, bool Physical = false, bool Jump = false, bool Falloff = true);

/// <summary>
/// The plain damage spells of the Blue Mage spellbook — the ones with no gimmick worth scripting.
/// The rotation scores every slotted one against the enemies actually in reach and casts the best
/// only when it beats the usual filler, so a thin or odd spellbook still does its best damage.
/// <para>
/// Deliberately absent: knockbacks (Snort, Protean Wave, Malediction of Water, Right Round, Laser
/// Eye) scatter the pack, sleeps break on damage, and conditional potencies (Drill Cannons on a
/// petrified target, the Knight's Tours) are scored at their unconditional value.
/// </para>
/// </summary>
public static class BluSpellbookFillers
{
    private static AbilityBehavior B(ActionDefinition action)
        => new() { Action = action, Toggle = cfg => cfg.BlueMage.EnableSpellbookFillers };

    public static readonly BluFillerSpell[] All =
    [
        // Single target
        new(B(BLUActions.SharpenedKnife), BluFillerShape.Single, Physical: true),
        new(B(BLUActions.AbyssalTransfixion), BluFillerShape.Single, Physical: true),
        new(B(BLUActions.PerpetualRay), BluFillerShape.Single),
        new(B(BLUActions.Reflux), BluFillerShape.Single),

        // Splash on the target
        new(B(BLUActions.FireAngon), BluFillerShape.TargetCircle, Physical: true),
        new(B(BLUActions.Electrogenesis), BluFillerShape.TargetCircle),
        new(B(BLUActions.Blaze), BluFillerShape.TargetCircle),
        new(B(BLUActions.MustardBomb), BluFillerShape.TargetCircle),
        new(B(BLUActions.ChocoMeteor), BluFillerShape.TargetCircle),
        new(B(BLUActions.DeepClean), BluFillerShape.TargetCircle, Physical: true),
        new(B(BLUActions.FlyingFrenzy), BluFillerShape.TargetCircle, Physical: true, Jump: true),

        // Point-blank around the caster
        new(B(BLUActions.HighVoltage), BluFillerShape.SelfCircle),
        new(B(BLUActions.MindBlast), BluFillerShape.SelfCircle),
        new(B(BLUActions.HydroPull), BluFillerShape.SelfCircle),
        new(B(BLUActions.Stotram), BluFillerShape.SelfCircle, Falloff: false),

        // Cones in front of the caster
        new(B(BLUActions.FlameThrower), BluFillerShape.SelfCone),
        new(B(BLUActions.AquaBreath), BluFillerShape.SelfCone),
        new(B(BLUActions.TheLook), BluFillerShape.SelfCone),
        new(B(BLUActions.InkJet), BluFillerShape.SelfCone),
        new(B(BLUActions.Northerlies), BluFillerShape.SelfCone),
        new(B(BLUActions.Kaltstrahl), BluFillerShape.SelfCone, Physical: true),
        new(B(BLUActions.RubyDynamics), BluFillerShape.SelfCone, Physical: true),

        // Lines through the target
        new(B(BLUActions.DrillCannons), BluFillerShape.Line, Physical: true),
        new(B(BLUActions.Glower), BluFillerShape.Line),
        new(B(BLUActions.AlpineDraft), BluFillerShape.Line),
        new(B(BLUActions.WhiteKnightsTour), BluFillerShape.Line),
        new(B(BLUActions.BlackKnightsTour), BluFillerShape.Line),
        new(B(BLUActions.TatamiGaeshi), BluFillerShape.Line),
        new(B(BLUActions.FeculentFlood), BluFillerShape.Line),
        new(B(BLUActions.PeripheralSynthesis), BluFillerShape.Line, Physical: true),
        new(B(BLUActions.ConvictionMarcato), BluFillerShape.Line),
    ];

    /// <summary>
    /// Potency one GCD of this spell is worth on <paramref name="targetsHit"/> enemies. A cast
    /// longer than the 2.5s recast stretches the GCD, so it is charged for the extra time.
    /// </summary>
    public static float Score(ActionDefinition action, int targetsHit, bool falloff = true)
    {
        if (targetsHit <= 0) return 0f;
        var potency = falloff
            ? action.DamagePotency * (1f + 0.5f * (targetsHit - 1))
            : action.DamagePotency * (float)targetsHit;
        var gcdSeconds = System.MathF.Max(action.CastTime, 2.5f);
        return potency * 2.5f / gcdSeconds;
    }

    /// <summary>
    /// Enemies a cone is credited with when <paramref name="aroundCaster"/> stand inside its radius:
    /// the one we face, plus half of the rest (they are around us, not all in front of us).
    /// </summary>
    public static int ConeHits(int aroundCaster)
        => aroundCaster <= 1 ? aroundCaster : 1 + (aroundCaster - 1) / 2;
}

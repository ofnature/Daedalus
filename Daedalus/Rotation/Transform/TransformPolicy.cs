namespace Daedalus.Rotation.Transform;

/// <summary>The creature a deep-dungeon pomander turned the character into.</summary>
public enum TransformForm
{
    None,

    /// <summary>A form this table does not know: the job stands down and nothing is pressed.</summary>
    Unknown,
    Manticore,
    Succubus,
    Kuribu,
    Mudball,
    Bomb,
    Dreadnaught,
}

public enum TransformAim
{
    /// <summary>At the enemy; the game's own range applies.</summary>
    Enemy,

    /// <summary>Placed on the ground under the enemy.</summary>
    Ground,

    Self,

    /// <summary>A dash straight ahead: the character is turned to the enemy first.</summary>
    Forward,
}

/// <summary>
/// A form's one action. <paramref name="Reach"/> is how far the enemy may be for the action to hit it. Ids are Action
/// sheet rows.
/// </summary>
public readonly record struct TransformAction(uint ActionId, string Name, TransformAim Aim, float Reach, float CastTime);

/// <summary><paramref name="UsersTarget"/>: the enemy is the player's own target, not one the layer picked.</summary>
public readonly record struct TransformFacts(
    bool InCombat, bool UsersTarget, bool EnemyAlive, float DistanceToEnemy, float EnemyHitbox, bool IsMoving, bool Ready);

/// <summary>
/// Deep-dungeon pomander transformations, during which the job's actions are refused and the bar holds one action.
/// The form table and the reaches are from BossMod (Autorotation/Standard/xan/AI/DeepDungeon.cs).
/// </summary>
public static class TransformPolicy
{
    /// <summary>"Transfiguration": 565 in Palace of the Dead and Eureka Orthos, 4708 in Pilgrim's Traverse.</summary>
    public static bool IsTransformStatus(uint statusId) => statusId is 565 or 4708;

    /// <summary>The form is the low byte of the Transfiguration status's param.</summary>
    public static TransformForm FormOf(ushort statusParam) => (statusParam & 0xFF) switch
    {
        42 => TransformForm.Manticore,
        43 => TransformForm.Succubus,
        49 => TransformForm.Kuribu,
        54 => TransformForm.Mudball,
        55 => TransformForm.Bomb,
        244 => TransformForm.Dreadnaught,
        _ => TransformForm.Unknown,
    };

    public static TransformAction? ActionFor(TransformForm form) => form switch
    {
        TransformForm.Manticore => new(6273, "Pummel", TransformAim.Enemy, 3f, 0f),
        TransformForm.Succubus => new(6274, "Void Fire II", TransformAim.Enemy, 25f, 2.5f),
        TransformForm.Kuribu => new(6871, "Heavenly Judge", TransformAim.Ground, 25f, 2.5f),
        TransformForm.Dreadnaught => new(32781, "Rotosmash", TransformAim.Enemy, 3f, 0f),
        TransformForm.Mudball => new(44628, "Rocky Roll", TransformAim.Forward, 25f, 0f),
        TransformForm.Bomb => new(44629, "Big Burst", TransformAim.Self, 15f, 1.5f),
        _ => null,
    };

    /// <summary>
    /// Why the action is not pressed this frame, or null to press it. An enemy-aimed action's range is left to the
    /// scheduler. The player's own target is attacked out of combat too: the whole party is transformed at once, so
    /// waiting for combat would mean nobody starts the fight.
    /// </summary>
    public static string? Reject(in TransformAction action, in TransformFacts facts)
    {
        if (!facts.InCombat && !facts.UsersTarget)
            return "not in combat";
        if (!facts.EnemyAlive)
            return "no enemy";
        if (action.Aim != TransformAim.Enemy && facts.DistanceToEnemy > ReachOf(action, facts.EnemyHitbox))
            return "enemy out of reach";
        if (action.CastTime > 0f && facts.IsMoving)
            return "needs a hard cast (moving)";
        if (!facts.Ready)
            return "on recast";
        return null;
    }

    // A blast around the character reaches the enemy's edge; a placed circle or a dash is measured to its centre.
    private static float ReachOf(in TransformAction action, float enemyHitbox)
        => action.Aim == TransformAim.Self ? action.Reach + enemyHitbox : action.Reach;
}

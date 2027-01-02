using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;

namespace Daedalus.Services.Targeting;

public interface ITargetingService
{
    /// <summary>The boss engine's first "attack first" enemy, or 0 when it names none.</summary>
    ulong FirstFightPriority => 0;

    /// <summary>The boss engine's running fight module (its type name), or empty.</summary>
    string ActiveFightModule => "";

    IBattleNpc? FindEnemy(EnemyTargetingStrategy strategy, float maxRange, IPlayerCharacter player);

    IBattleNpc? FindEnemyNeedingDot(uint dotStatusId, float refreshThreshold, float maxRange, IPlayerCharacter player);

    /// <summary>Only for an enemy expected to live at least <paramref name="minTimeToKillSeconds"/>; an unknown time-to-kill passes.</summary>
    IBattleNpc? FindEnemyNeedingDot(uint dotStatusId, float refreshThreshold, float maxRange, IPlayerCharacter player,
        float minTimeToKillSeconds);

    /// <summary>
    /// Longest remaining time for any of <paramref name="statusIds"/> on in-range enemies.
    /// </summary>
    float GetBestStatusRemainingOnAnyEnemy(uint[] statusIds, float maxRange, IPlayerCharacter player);

    /// <summary>
    /// Longest remaining time for any of <paramref name="statusIds"/> from <paramref name="sourceId"/> on in-range enemies.
    /// </summary>
    float GetBestStatusRemainingFromSourceOnAnyEnemy(uint[] statusIds, uint sourceId, float maxRange, IPlayerCharacter player);

    /// <summary>Nearest valid enemy, bypassing <c>PauseWhenNoTarget</c>; an AoE fallback when there is no hard target.</summary>
    IBattleNpc? FindNearbyEnemy(float maxRange, IPlayerCharacter player);

    /// <summary>Nearest engaged enemy not focused on the player, for tanks tagging stray adds with a ranged GCD.</summary>
    IBattleNpc? FindEnemyNotTargetingPlayer(float maxRange, IPlayerCharacter player);

    /// <summary>Like <see cref="FindEnemyNotTargetingPlayer"/>, but idle mobs count too: for pulling the next pack.</summary>
    IBattleNpc? FindNearestTaggableEnemy(float maxRange, IPlayerCharacter player);

    /// <summary>Nearest enemy hitting a LAN roster toon that is not a tank, outside melee reach, for a tank's ranged GCD.
    /// Nothing is found while the LAN coordinator is off. <paramref name="skip"/> excludes ids.</summary>
    IBattleNpc? FindLooseEnemyOnAlly(float maxRange, IPlayerCharacter player, System.Func<ulong, bool>? skip = null)
        => null;

    /// <summary>Nearest enemy with a nameplate objective icon (quest, leve, hunt mark); ambient mobs never have one.</summary>
    IBattleNpc? FindNearestQuestFlaggedEnemy(float maxRange, IPlayerCharacter player);

    /// <summary>Nearest enemy aggroed on the player, from the hater list plus mobs targeting the player; never another player's mobs.</summary>
    IBattleNpc? FindNearestAggroedEnemy(float maxRange, IPlayerCharacter player);

    /// <summary>Nearest enemy by BNpcName id; with <paramref name="anchor"/>, only within <paramref name="anchorRadiusYalms"/> of it.</summary>
    IBattleNpc? FindNearestEnemyByNameIds(
        System.Collections.Generic.IReadOnlyCollection<uint> nameIds,
        float maxRange,
        IPlayerCharacter player,
        System.Numerics.Vector3? anchor = null,
        float anchorRadiusYalms = 0f);

    int CountEnemiesInRange(float radius, IPlayerCharacter player);

    /// <summary>Would an area attack of <paramref name="radius"/> around the player pull an idle mob? For attacks with no enemy-count threshold. False unless <c>Targeting.AvoidSplashOnIdleEnemies</c> is on.</summary>
    bool SplashWouldPullIdleEnemy(float radius, IPlayerCharacter player) => false;

    /// <summary>The same for an aimed attack; <paramref name="targetId"/> (0 for a ground point) never counts.</summary>
    bool SplashWouldPullIdleEnemy(AreaSplash splash, System.Numerics.Vector3 aim, ulong targetId, IPlayerCharacter player) => false;

    /// <summary>Total current HP of engaged enemies within radius, for pack time-to-kill.</summary>
    long SumEnemyCurrentHpInRange(float radius, IPlayerCharacter player);

    /// <summary>In-combat enemies in range, bypassing <c>PauseWhenNoTarget</c>; pairs with <see cref="FindNearbyEnemy"/>.</summary>
    int CountNearbyEnemiesInRange(float radius, IPlayerCharacter player);

    /// <summary>Pull size within <paramref name="scanRadius"/>, not the self-centred AoE hit count.</summary>
    int CountEngagedEnemies(float scanRadius, IPlayerCharacter player);

    EnemyPackCounts CountEnemyPack(float aoeRadiusYalms, IPlayerCharacter player);

    /// <summary>Engaged enemies in line of sight, and the subset in front of the player. Debug aid.</summary>
    (int inLineOfSight, int facing) CountEngagedLineOfSightAndFacing(float scanRadius, IPlayerCharacter player);

    /// <summary>Enemies within <paramref name="radius"/> of the target, gathered from those in range of the player; for targeted AoE.</summary>
    int CountEnemiesInRangeOfTarget(float radius, IBattleNpc target, IPlayerCharacter player);

    (IBattleNpc? target, int hitCount) FindBestAoETarget(float aoeRadius, float maxRange, IPlayerCharacter player);

    /// <summary>Uses the game's own range check (GetActionInRangeOrLoS), hitboxes included.</summary>
    IBattleNpc? FindEnemyForAction(EnemyTargetingStrategy strategy, uint actionId, IPlayerCharacter player);

    (IBattleNpc? target, int hitCount, float optimalAngle) FindBestConeAoETarget(
        float coneHalfAngle, float radius, float maxRange, IPlayerCharacter player);

    (IBattleNpc? target, int hitCount, float optimalAngle) FindBestLineAoETarget(
        float lineWidth, float length, float maxRange, IPlayerCharacter player);

    void InvalidateCache();

    /// <summary>Hard-targets the enemy so auto-face turns to it; no-op when already targeted or not a live enemy.</summary>
    void EnsureHardTarget(ulong enemyGameObjectId);

    /// <summary>Current game hard-target GameObjectId, or 0 if none. Used for stuck diagnostics.</summary>
    ulong GetGameHardTargetId();

    /// <summary>Hard-targets any object, corpses included, so auto-face handles the next submit. Returns the previous id (0 = none)
    /// for <see cref="RestoreHardTargetAfterSubmit"/>.</summary>
    ulong SwapHardTargetForSubmit(ulong gameObjectId);

    /// <summary>Undoes the swap, only if the swapped target is still current.</summary>
    void RestoreHardTargetAfterSubmit(ulong previousId, ulong swappedId);

    /// <summary>True when the player dropped their target and PauseWhenNoTarget is on; false in combat while a dead target is being replaced.</summary>
    bool IsDamageTargetingPaused();

    /// <summary>The player's selected target as an enemy; null when none or not an enemy.</summary>
    IBattleNpc? GetUserEnemyTarget();

    /// <summary>The hard target as a live hostile without the attackability probe, for movement only; never dispatch actions on it.</summary>
    IBattleNpc? GetRawEnemyHardTarget();

    /// <summary>Exposed here so rotations reach it through <c>context.TargetingService</c>.</summary>
    IGapCloserSafetyService GapCloserSafety { get; }
}

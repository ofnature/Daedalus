namespace Daedalus.Services;

/// <summary>
/// One damage effect from any caster, from the ActionEffect hook. Amounts over 65,535 are already unpacked.
/// </summary>
public readonly record struct DamageDealtEvent(
    uint CasterEntityId,
    uint TargetEntityId,
    int Amount,
    uint ActionId,
    bool IsCrit,
    bool IsDirectHit);

/// <summary>
/// One DoT tick from ActorControl category 23 or 1541 (ticks never appear in ActionEffect).
/// <see cref="EffectId"/> is 0 when the source's DoTs are aggregated; <see cref="PossibleSourceId"/> is 0 when absent.
/// </summary>
public readonly record struct DotTickEvent(
    uint TargetEntityId,
    uint EffectId,
    uint Kind,
    int Amount,
    uint PossibleSourceId);

/// <summary>
/// One healing effect from any caster, from the ActionEffect hook, unpacked like <see cref="DamageDealtEvent"/>.
/// <see cref="Overheal"/> is the part that landed on a full health bar.
/// </summary>
public readonly record struct HealDealtEvent(
    uint CasterEntityId,
    uint TargetEntityId,
    int Amount,
    int Overheal,
    uint ActionId,
    bool IsCrit)
{
    public int Effective => System.Math.Max(0, Amount - Overheal);
}

/// <summary>
/// One HoT tick from ActorControl category 1540: p1 status id, p2 heal amount, p3 source entity id, p4 = 1.
/// The source is in the packet, so attribution is exact.
/// </summary>
public readonly record struct HotTickEvent(
    uint TargetEntityId,
    uint StatusId,
    int Amount,
    uint SourceEntityId);

public interface ICombatEventService
{
    bool ActorControlHookActive => false;

    long ActorControlInvocations => 0;

    /// <summary>ActorControl DoT tick packets (categories 23 and 1541) this session.</summary>
    long ActorControlHotDotCount => 0;

    string DescribeActorControlCategories() => "";

    bool ScreenLogHookActive => false;

    long ScreenLogInvocations => 0;

    long ScreenLogHostileTargetCount => 0;

    /// <summary>
    /// Argument is the target entity id.
    /// </summary>
    event System.Action<uint>? OnLocalPlayerHealLanded;

    /// <summary>
    /// Damage taken by a party member: (entityId, damageAmount).
    /// </summary>
    event System.Action<uint, int>? OnDamageReceived;

    /// <summary>
    /// (targetEntityId, damageAmount, actionId).
    /// </summary>
    event System.Action<uint, int, uint>? OnLocalPlayerDamageDealt;

    /// <summary>
    /// Raised on the hook thread for every caster in range; subscribers must enqueue and process on the framework thread.
    /// </summary>
    event System.Action<DamageDealtEvent>? OnDamageDealt;

    /// <summary>
    /// Raised on the hook thread; subscribers must enqueue.
    /// </summary>
    event System.Action<DotTickEvent>? OnDotTick;

    /// <summary>
    /// Any heal from any source: (healerEntityId, targetEntityId, healAmount).
    /// </summary>
    event System.Action<uint, uint, int>? OnAnyHealReceived;

    /// <summary>
    /// Raised on the hook thread for every caster; subscribers must enqueue and process on the framework thread.
    /// </summary>
    event System.Action<HealDealtEvent>? OnHealDealt;

    /// <summary>
    /// Kept apart from <see cref="OnDotTick"/> so heals never reach the damage meter.
    /// </summary>
    event System.Action<HotTickEvent>? OnHotTick;

    /// <summary>
    /// (sourceEntityId, actionId).
    /// </summary>
    event System.Action<uint, uint>? OnAbilityUsed;

    /// <summary>
    /// (actionId, targetCount).
    /// </summary>
    event System.Action<uint, int>? OnLocalAbilityResolved;

    uint GetShadowHp(uint entityId, uint fallbackHp);

    void RegisterPredictionForCalibration(int predictedAmount);

    CombatEventService.OverhealStatistics GetOverhealStatistics();

    void ResetOverhealStatistics();

    void UpdateCombatState(bool inCombat);

    /// <summary>
    /// 0 out of combat.
    /// </summary>
    float GetCombatDurationSeconds();

    bool IsInCombat { get; }
}

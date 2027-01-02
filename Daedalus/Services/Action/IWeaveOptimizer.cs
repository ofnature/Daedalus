namespace Daedalus.Services.Action;

public interface IWeaveOptimizer
{
    WeaveMode RecommendedWeaveMode { get; }

    bool CanDoubleWeave { get; }

    /// <summary>Seconds until the next oGCD should go: 0 for now, negative to wait for the next GCD.</summary>
    float OptimalWeaveTime { get; }

    void RegisterPendingOgcd(uint actionId, OgcdPriority priority, float animationLock = 0.6f);

    /// <summary>Highest-priority pending oGCD, or 0.</summary>
    uint GetNextOgcd();

    void RemoveOgcd(uint actionId);

    void ClearPendingOgcds();

    /// <summary>Called every frame.</summary>
    void Update(float gcdRemaining, float gcdTotal, float animationLockRemaining, int ogcdsUsedThisCycle);

    bool CanWeaveNow(float animationLock = 0.6f);

    int RemainingWeaveSlots { get; }
}

public enum WeaveMode
{
    /// <summary>In animation lock or GCD not rolling.</summary>
    None,

    Single,

    Double,

    /// <summary>Only fast oGCDs fit.</summary>
    Late
}

/// <summary>Lower values are higher priority.</summary>
public enum OgcdPriority
{
    Emergency = 0,

    BuffMaintenance = 10,

    Damage = 20,

    Healing = 30,

    Resource = 40,

    Defensive = 50,

    Low = 100
}

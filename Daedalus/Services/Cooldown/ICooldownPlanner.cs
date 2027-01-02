namespace Daedalus.Services.Cooldown;

public enum CooldownPriority
{
    Hold = 0,
    Low = 1,
    Medium = 2,
    High = 3,
    Emergency = 4
}

/// <summary>Defensive and resource cooldown decisions shared by the healer jobs.</summary>
public interface ICooldownPlanner
{
    /// <summary>Call once per frame before any decision.</summary>
    void Update(float avgPartyHpPercent, float lowestHpPercent, int injuredCount, int criticalCount);

    /// <summary>Party-wide mitigation such as Temperance or Neutral Sect.</summary>
    bool ShouldUseMajorDefensive();

    /// <summary>Single-target mitigation such as Divine Benison or Exaltation.</summary>
    bool ShouldUseMinorDefensive();

    bool ShouldConserveResources();

    bool IsInEmergencyMode();

    CooldownPriority GetCooldownPriority(string cooldownType);

    bool IsDamageSpikeExpected();

    /// <summary>0 (none) to 1 (critical).</summary>
    float GetHealingUrgency();
}

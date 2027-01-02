namespace Daedalus.Services.Tank;

public interface ITankCooldownService
{
    /// <summary><paramref name="hpPercent"/> is 0 to 1; <paramref name="incomingDamageRate"/> is damage per second.</summary>
    bool ShouldUseMitigation(float hpPercent, float incomingDamageRate, bool hasActiveMitigation);

    bool ShouldUseMajorCooldown(float hpPercent, float incomingDamageRate);

    bool ShouldUseShortCooldown(float hpPercent, int gaugeValue, int minGauge);

    /// <summary>Called each frame.</summary>
    void Update(float hpPercent, float incomingDamageRate);

    /// <summary>Opens a 6 s window on the incoming tank, before it Provokes, to pop a personal mitigation.</summary>
    void RequestSwapMitigation();

    /// <summary>True while a swap-mitigation window opened by <see cref="RequestSwapMitigation"/> is active.</summary>
    bool ShouldUseSwapMitigation();
}

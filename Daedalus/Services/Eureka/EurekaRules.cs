using System;
using Daedalus.Config;

namespace Daedalus.Services.Eureka;

public static class EurekaRules
{
    /// <summary>TerritoryType ids: Anemos, Pagos, Pyros, Hydatos (the Baldesion Arsenal is Hydatos).</summary>
    public static bool IsEurekaTerritory(uint territory) => territory is 732 or 763 or 795 or 827;

    /// <summary>
    /// <c>ForayInfo.Element</c>, assumed numbered as Action.Aspect: 1 Fire, 2 Ice, 3 Wind, 4 Earth, 5 Lightning,
    /// 6 Water. Unconfirmed on a live mob.
    /// </summary>
    public const byte Wind = 3;

    private static readonly string[] ElementNames = ["None", "Fire", "Ice", "Wind", "Earth", "Lightning", "Water"];

    public static string ElementName(byte element) => element < ElementNames.Length ? ElementNames[element] : $"#{element}";

    /// <summary>The game refuses /magiaauto ("unavailable at this time") for a moment after zone-in.</summary>
    public static readonly TimeSpan SettleAfterArrival = TimeSpan.FromSeconds(8);

    public static readonly TimeSpan RetryAfterRefusal = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Magicite owned and placed. Turning the board leaves both unchanged, so a change means a magicite was gained or
    /// the Magia Melder used, and /magiaauto is sent again. The game silently accepts /magiaauto before the opening
    /// quest gives a board.
    /// </summary>
    public static int BoardSignature(byte magicite, System.Collections.Generic.IReadOnlyList<byte> placed)
    {
        var onBoard = 0;
        foreach (var count in placed)
            onBoard += count;
        return magicite * 100 + onBoard;
    }

    public static bool IsMagiaAutoRefused(string? message)
        => message != null && message.Contains("/magiaauto", StringComparison.OrdinalIgnoreCase)
                           && message.Contains("unavailable", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Null leaves the board alone. TankDefense goes by job only, so the board does not turn at every pull.
    /// </summary>
    public static string? WantedAuto(EurekaMagiaMode mode, bool isTank) => mode switch
    {
        EurekaMagiaMode.Attack => "attack",
        EurekaMagiaMode.Defense => "defense",
        EurekaMagiaMode.TankDefense => isTank ? "defense" : "attack",
        _ => null,
    };

    /// <summary>Feint L is renewed with this little Evasion Down left (it lasts 60 s).</summary>
    public const float FeintRefreshSeconds = 3f;

    /// <summary>
    /// Only on Wind-aligned enemies (raised evasion, as in BMR's Eureka module). <paramref name="element"/> null
    /// means not read.
    /// </summary>
    public static bool WantsFeint(byte? element, float? evasionDownLeft)
        => element == Wind && (evasionDownLeft is null || evasionDownLeft < FeintRefreshSeconds);

    /// <summary>BMR's threshold.</summary>
    public const float BloodbathHpPct = 0.5f;

    public static bool WantsBloodbath(float hpPct, bool hasBloodbath) => !hasBloodbath && hpPct < BloodbathHpPct;

    /// <summary>Unknown levels (0) never block.</summary>
    public static bool TooHighToPull(int myLevel, int enemyLevel, int maxLevelsAbove)
        => myLevel > 0 && enemyLevel > 0 && enemyLevel - myLevel > Math.Max(0, maxLevelsAbove);
}

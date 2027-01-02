namespace Daedalus.Data;

/// <summary>FFXIV ClassJob IDs and role predicates.</summary>
public static class JobRegistry
{
    // Healers
    public const uint WhiteMage = 24;
    public const uint Conjurer = 6;
    public const uint Scholar = 28;
    public const uint Arcanist = 26;
    public const uint Astrologian = 33;
    public const uint Sage = 40;

    // Tanks
    public const uint Paladin = 19;
    public const uint Gladiator = 1;
    public const uint Warrior = 21;
    public const uint Marauder = 3;
    public const uint DarkKnight = 32;
    public const uint Gunbreaker = 37;

    // Melee DPS
    public const uint Monk = 20;
    public const uint Pugilist = 2;
    public const uint Dragoon = 22;
    public const uint Lancer = 4;
    public const uint Ninja = 30;
    public const uint Rogue = 29;
    public const uint Samurai = 34;
    public const uint Reaper = 39;
    public const uint Viper = 41;

    // Ranged Physical DPS
    public const uint Bard = 23;
    public const uint Archer = 5;
    public const uint Machinist = 31;
    public const uint Dancer = 38;

    // Casters
    public const uint BlackMage = 25;
    public const uint Thaumaturge = 7;
    public const uint Summoner = 27;
    public const uint RedMage = 35;
    public const uint Pictomancer = 42;

    // Limited jobs
    public const uint BlueMage = 36;

    public const uint Beastmaster = 43;

    // Disciples of the Hand (8–15) and Land (16–18)
    public const uint Carpenter = 8;
    public const uint Culinarian = 15;
    public const uint Miner = 16;
    public const uint Fisher = 18;

    /// <summary>Crafter or gatherer (DoH 8-15, DoL 16-18).</summary>
    public static bool IsHandLand(uint jobId) => jobId is >= Carpenter and <= Fisher;

    /// <summary>
    /// BLU and BST: level-capped, no role actions, barred from most instanced content
    /// (<see cref="Rotation.Common.Helpers.LimitedJobContentPolicy"/>). Beastmaster is kept out of
    /// <see cref="IsMeleeDps"/>, which drives positionals and max-melee movement.
    /// </summary>
    public static bool IsLimitedJob(uint jobId) => jobId is BlueMage or Beastmaster;

    public static bool IsHealer(uint jobId) => jobId is
        WhiteMage or Conjurer or
        Scholar or Arcanist or
        Astrologian or
        Sage;

    public static bool IsTank(uint jobId) => jobId is
        Paladin or Gladiator or
        Warrior or Marauder or
        DarkKnight or
        Gunbreaker;

    public static bool IsDps(uint jobId) => jobId is
        // Melee DPS
        Monk or Pugilist or
        Dragoon or Lancer or
        Ninja or Rogue or
        Samurai or Reaper or Viper or
        // Ranged Physical DPS
        Bard or Archer or
        Machinist or Dancer or
        // Casters
        BlackMage or Thaumaturge or
        Summoner or RedMage or Pictomancer;

    public static bool IsMeleeDps(uint jobId) => jobId is
        Monk or Pugilist or
        Dragoon or Lancer or
        Ninja or Rogue or
        Samurai or Reaper or Viper;

    public static bool IsRangedPhysicalDps(uint jobId) => jobId is
        Bard or Archer or
        Machinist or Dancer;

    /// <summary>BLM, SMN, RDM, PCT and BLU.</summary>
    public static bool IsCasterDps(uint jobId) => jobId is
        BlackMage or Thaumaturge or
        Summoner or RedMage or Pictomancer or
        BlueMage;

    public static bool IsWhiteMage(uint jobId) => jobId is WhiteMage or Conjurer;

    public static bool IsScholar(uint jobId) => jobId is Scholar or Arcanist;

    public static bool IsAstrologian(uint jobId) => jobId == Astrologian;

    public static bool IsSage(uint jobId) => jobId == Sage;

    /// <summary>
    /// UI icon ID (62000 + job), or 0 outside the known range. Raise the upper bound with each new job.
    /// </summary>
    public static uint GetJobIconId(uint jobId) => jobId is >= 1 and <= Beastmaster ? 62000u + jobId : 0u;

    public static string GetJobName(uint jobId) => jobId switch
    {
        // Healers
        WhiteMage or Conjurer => "White Mage",
        Scholar or Arcanist => "Scholar",
        Astrologian => "Astrologian",
        Sage => "Sage",

        // Tanks
        Paladin or Gladiator => "Paladin",
        Warrior or Marauder => "Warrior",
        DarkKnight => "Dark Knight",
        Gunbreaker => "Gunbreaker",

        // Melee DPS
        Monk or Pugilist => "Monk",
        Dragoon or Lancer => "Dragoon",
        Ninja or Rogue => "Ninja",
        Samurai => "Samurai",
        Reaper => "Reaper",
        Viper => "Viper",

        // Ranged Physical DPS
        Bard or Archer => "Bard",
        Machinist => "Machinist",
        Dancer => "Dancer",

        // Casters
        BlackMage or Thaumaturge => "Black Mage",
        Summoner => "Summoner",
        RedMage => "Red Mage",
        Pictomancer => "Pictomancer",
        BlueMage => "Blue Mage",
        Beastmaster => "Beastmaster",

        _ => "Unknown"
    };
}

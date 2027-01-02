using Daedalus.Data;
using Daedalus.Rotation.Common;
using Daedalus.Services.Positional;

namespace Daedalus.Rotation.KratosCore.Context;

public sealed class KratosDebugState : IEnemyPackDebug
{
    public string DamageState { get; set; } = "";
    public string BuffState { get; set; } = "";
    /// <summary>Perfect Balance decision, kept apart because BuffState is overwritten by other buffs.</summary>
    public string PerfectBalanceState { get; set; } = "";

    public string PlannedAction { get; set; } = "";
    public string PlanningState { get; set; } = "";

    public MonkForm CurrentForm { get; set; }
    public bool HasPerfectBalance { get; set; }
    public int PerfectBalanceStacks { get; set; }
    public bool HasFormlessFist { get; set; }

    public int Chakra { get; set; }
    public string BeastChakraState { get; set; } = "";
    public int BeastChakraCount { get; set; }
    public bool HasLunarNadi { get; set; }
    public bool HasSolarNadi { get; set; }

    public bool HasDisciplinedFist { get; set; }
    public float DisciplinedFistRemaining { get; set; }
    public bool HasLeadenFist { get; set; }
    public bool HasRiddleOfFire { get; set; }
    public float RiddleOfFireRemaining { get; set; }
    public bool HasBrotherhood { get; set; }
    public bool HasRiddleOfWind { get; set; }

    public bool HasRaptorsFury { get; set; }
    public bool HasCoeurlsFury { get; set; }
    public bool HasOpooposFury { get; set; }
    public bool HasFiresRumination { get; set; }
    public bool HasWindsRumination { get; set; }

    public bool HasDemolishOnTarget { get; set; }
    public float DemolishRemaining { get; set; }

    public bool IsAtRear { get; set; }
    public bool IsAtFlank { get; set; }
    public bool HasTrueNorth { get; set; }
    public bool TargetHasPositionalImmunity { get; set; }
    public PositionalType? RequiredPositional { get; set; }
    public string PositionalMovementPhase { get; set; } = "";
    public string PositionalMovementSkipReason { get; set; } = "";

    public string CurrentTarget { get; set; } = "";
    public int EngagedEnemies { get; set; }
    /// <summary>Enemies within the 5y self-centred AoE radius.</summary>
    public int AoeRangeEnemies { get; set; }
    public int NearbyEnemies
    {
        get => AoeRangeEnemies;
        set => AoeRangeEnemies = value;
    }

    public static string FormatBeastChakra(byte c1, byte c2, byte c3)
    {
        static char ChakraChar(byte c) => c switch
        {
            1 => 'O',
            2 => 'R',
            3 => 'C',
            _ => '-'
        };

        return $"[{ChakraChar(c1)}{ChakraChar(c2)}{ChakraChar(c3)}]";
    }
}

namespace Daedalus.Services.Training;

public static class DecisionCategory
{
    public const string Damage = "Damage";
    public const string BurstWindow = "Burst Window";
    public const string ResourceManagement = "Resource Management";
    public const string Utility = "Utility";
    public const string RaidBuff = "Raid Buff";
    public const string Interrupt = "Interrupt";

    public const string Healing = "Healing";
    public const string Defensive = "Defensive";
    public const string Buff = "Buff";

    public const string Mitigation = "Mitigation";
    public const string Invulnerability = "Invulnerability";
    public const string PartyMitigation = "Party Mitigation";
    public const string Enmity = "Enmity";

    public const string DotManagement = "DoT Management";

    public const string MovementOptimization = "Movement Optimization";

    public static string Positional(bool hit) => hit ? "Positional (Hit)" : "Positional (Missed)";

    public static string Combo(int step) => $"Combo Step {step}";

    public static string MeleeCombo(int step) => $"Melee Combo Step {step}";

    public static string Proc(string name) => $"Proc ({name})";

    public static string Song(string name) => $"Song ({name})";

    public static string Phase(string current, string next) => $"Phase ({current} → {next})";

    public static string Summon(string name) => $"Summon ({name})";

    public static string AoE(int count) => $"AoE ({count} targets)";
}

using Daedalus.Data;
using Daedalus.Services.Network;

namespace Daedalus.Services.Party;

/// <summary>
/// The pure half of the fleet limit-break call; <see cref="LimitBreakService"/> casts.
/// </summary>
public static class LimitBreakPolicy
{
    /// <summary>
    /// How long the receiving box keeps retrying, since the LB may be uncastable on the frame the call lands.
    /// </summary>
    public const float ArmWindowSeconds = 6f;

    public const float RetryIntervalSeconds = 0.25f;

    /// <summary>
    /// Wait for the LB bar to drop after the game accepts the cast; acceptance alone does not prove it fired.
    /// </summary>
    public const float CastConfirmSeconds = 6f;

    /// <summary>
    /// How long a box of another role waits for a confirmation before reporting that nobody answered.
    /// </summary>
    public const float AnswerWaitSeconds = ArmWindowSeconds + 2f;

    /// <summary>
    /// Null for jobs with no limit break (crafters, gatherers, unset).
    /// </summary>
    public static LimitBreakRole? RoleFor(uint jobId)
    {
        if (JobRegistry.IsTank(jobId)) return LimitBreakRole.Tank;
        if (JobRegistry.IsHealer(jobId)) return LimitBreakRole.Healer;
        if (JobRegistry.IsMeleeDps(jobId)) return LimitBreakRole.Melee;
        if (JobRegistry.IsRangedPhysicalDps(jobId)) return LimitBreakRole.RangedPhysical;
        if (JobRegistry.IsCasterDps(jobId)) return LimitBreakRole.Caster;
        return null;
    }

    public static bool Answers(LimitBreakRole call, uint jobId) => RoleFor(jobId) == call;

    public static string Label(LimitBreakRole role) => role switch
    {
        LimitBreakRole.Tank => "Tank",
        LimitBreakRole.Healer => "Healer",
        LimitBreakRole.Melee => "Melee",
        LimitBreakRole.RangedPhysical => "Ranged",
        LimitBreakRole.Caster => "Caster",
        _ => role.ToString(),
    };
}

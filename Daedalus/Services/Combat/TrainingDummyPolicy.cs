using System;

namespace Daedalus.Services.Combat;

/// <summary>
/// Whether automation-driven combat may fight a striking dummy. Other automation would wait forever for a dummy kill,
/// but Odysseus targets dummies for job quest steps and moves on when the step is done.
/// </summary>
public static class TrainingDummyPolicy
{
    /// <summary>The source name Odysseus's busy bridge registers.</summary>
    public const string Odysseus = "Odysseus";

    public static bool AutomationMayFight(string? overrideSource) =>
        string.Equals(overrideSource, Odysseus, StringComparison.Ordinal);
}

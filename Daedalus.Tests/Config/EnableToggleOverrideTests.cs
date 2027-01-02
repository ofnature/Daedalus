using Daedalus;
using Xunit;

namespace Daedalus.Tests.Config;

/// <summary>
/// An explicit Disable blocks automation-driven combat until the user re-enables; a never-touched toggle lets
/// automation drive combat.
/// </summary>
[Collection("ExternalCombatOverrideState")]
public class EnableToggleOverrideTests
{
    private static Configuration Fresh()
    {
        // Process-wide static: reset so tests are order-independent.
        ExternalCombatOverrideState.Active = false;
        ExternalCombatOverrideState.Source = "";
        return new Configuration { Enabled = false };
    }

    // The bridge's targeting follows the same switch the rotation does.
    [Fact]
    public void UserDisable_StopsTheQuestionableBridgeTargeting()
    {
        var config = Fresh();
        config.ExternalCombatOverride = true;
        Assert.True(Daedalus.Ipc.QuestionableIpc.MayAcquireKillTarget(true, config.EffectiveEnabled));

        config.SetEnabledByUser(false);
        Assert.False(Daedalus.Ipc.QuestionableIpc.MayAcquireKillTarget(true, config.EffectiveEnabled));
    }

    // Daedalus.IsDisabledByUser (read by Odysseus): a fresh install has the switch off too, but only an explicit
    // Disable counts.
    [Fact]
    public void DisabledByUser_OnlyAfterAnExplicitDisable()
    {
        var config = Fresh();
        Assert.False(Daedalus.Ipc.DaedalusIpc.DisabledByUser(config)); // never touched

        config.SetEnabledByUser(false);
        Assert.True(Daedalus.Ipc.DaedalusIpc.DisabledByUser(config));

        config.SetEnabledByUser(true);
        Assert.False(Daedalus.Ipc.DaedalusIpc.DisabledByUser(config));
    }

    [Fact]
    public void QuestionableBridge_NeverTargetsWhenNotDriving()
        => Assert.False(Daedalus.Ipc.QuestionableIpc.MayAcquireKillTarget(false, true));

    [Fact]
    public void UserDisable_WhileAutomationHoldsOverride_StopsTheRotation()
    {
        var config = Fresh();
        config.ExternalCombatOverride = true; // quest bridge engaged
        Assert.True(config.EffectiveEnabled);

        config.SetEnabledByUser(false);

        Assert.False(config.EffectiveEnabled);
        Assert.False(config.ExternalCombatOverride);
    }

    [Fact]
    public void PerMobReleaseReacquire_StaysBlocked()
    {
        // Questionable drops and re-takes the override per kill.
        var config = Fresh();
        config.SetEnabledByUser(false);

        config.ExternalCombatOverride = true;  // mob 1
        Assert.False(config.EffectiveEnabled);
        config.ExternalCombatOverride = false; // "combat done."
        config.ExternalCombatOverride = true;  // mob 2

        Assert.False(config.EffectiveEnabled);
    }

    [Fact]
    public void DisableBeforeAutomationStarts_StillBlocks()
    {
        var config = Fresh();
        config.SetEnabledByUser(false);       // disabled while idle

        config.ExternalCombatOverride = true; // quest starts later

        Assert.False(config.EffectiveEnabled);
    }

    [Fact]
    public void UserReEnable_AutomationWorksAgain()
    {
        var config = Fresh();
        config.SetEnabledByUser(false);
        config.SetEnabledByUser(true);

        config.ExternalCombatOverride = true;

        Assert.True(config.EffectiveEnabled);
        Assert.True(config.ExternalCombatOverride);
    }

    [Fact]
    public void NeverTouchedToggle_ZeroSetupAutomationStillWorks()
    {
        var config = Fresh();                 // fresh install: Enabled false, never toggled

        config.ExternalCombatOverride = true;

        Assert.True(config.EffectiveEnabled);
    }

    [Fact]
    public void Suppression_IsPersistedConfigState()
    {
        // Survives restarts: the flag rides the saved config, not transient statics.
        var config = Fresh();
        config.SetEnabledByUser(false);

        Assert.True(config.AutomationSuppressedByDisable);

        var reloaded = new Configuration
        {
            Enabled = config.Enabled,
            AutomationSuppressedByDisable = config.AutomationSuppressedByDisable,
        };
        reloaded.ExternalCombatOverride = true;

        Assert.False(reloaded.EffectiveEnabled);
    }
}

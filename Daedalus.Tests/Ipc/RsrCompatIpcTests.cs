using Daedalus.Ipc;
using Xunit;

namespace Daedalus.Tests.Ipc;

[Collection("ExternalCombatOverrideState")]
public class RsrCompatIpcTests
{
    // The numeric layout is the IPC wire contract with Questionable and other RSR-driving plugins, which
    // declare their own enum copy; Dalamud converts by value.
    [Fact]
    public void StateCommandType_NumericValues_MatchRsrContract()
    {
        Assert.Equal(0, (byte)RsrCompatIpc.StateCommandType.Off);
        Assert.Equal(1, (byte)RsrCompatIpc.StateCommandType.Auto);
        Assert.Equal(2, (byte)RsrCompatIpc.StateCommandType.TargetOnly);
        Assert.Equal(3, (byte)RsrCompatIpc.StateCommandType.Manual);
        Assert.Equal(4, (byte)RsrCompatIpc.StateCommandType.AutoDuty);
        Assert.Equal(5, (byte)RsrCompatIpc.StateCommandType.Henched);
    }

    [Theory]
    [InlineData(RsrCompatIpc.StateCommandType.Manual)]
    [InlineData(RsrCompatIpc.StateCommandType.Auto)]
    [InlineData(RsrCompatIpc.StateCommandType.AutoDuty)]
    [InlineData(RsrCompatIpc.StateCommandType.Henched)]
    public void MapsToEnabled_ActiveModes_EnableRotation(RsrCompatIpc.StateCommandType mode)
    {
        Assert.True(RsrCompatIpc.MapsToEnabled(mode));
    }

    [Theory]
    [InlineData(RsrCompatIpc.StateCommandType.Off)]
    [InlineData(RsrCompatIpc.StateCommandType.TargetOnly)] // "select targets but perform no actions"
    public void MapsToEnabled_PassiveModes_DisableRotation(RsrCompatIpc.StateCommandType mode)
    {
        Assert.False(RsrCompatIpc.MapsToEnabled(mode));
    }

    // Positional-following movement plugins subscribe to these ActionUpdater gate names by exact string
    // (EzIPC naming: prefix + "." + member).
    [Fact]
    public void ActionUpdaterGateNames_MatchRsrEzIpcContract()
    {
        Assert.Equal("RotationSolverReborn.ActionUpdater.NextGCDActionChanged", RsrCompatIpc.NextGcdActionChangedGate);
        Assert.Equal("RotationSolverReborn.ActionUpdater.NextActionChanged", RsrCompatIpc.NextActionChangedGate);
    }

    [Theory]
    [InlineData(541u)]   // striking dummy
    [InlineData(13078u)] // timeworn striking dummy
    public void IsTrainingDummy_DummyNameIds_True(uint nameId)
    {
        Assert.True(RsrCompatIpc.IsTrainingDummy(nameId));
    }

    [Theory]
    [InlineData(0u)]
    [InlineData(1u)]
    [InlineData(540u)]
    [InlineData(542u)]
    public void IsTrainingDummy_OtherNameIds_False(uint nameId)
    {
        Assert.False(RsrCompatIpc.IsTrainingDummy(nameId));
    }

    [Fact]
    public void EffectiveEnabled_TruthTable()
    {
        var config = new Configuration();

        try
        {
            config.Enabled = false;
            config.ExternalCombatOverride = false;
            Assert.False(config.EffectiveEnabled);

            config.ExternalCombatOverride = true;
            Assert.True(config.EffectiveEnabled);

            config.Enabled = true;
            config.ExternalCombatOverride = false;
            Assert.True(config.EffectiveEnabled);

            config.ExternalCombatOverride = true;
            Assert.True(config.EffectiveEnabled);
        }
        finally
        {
            config.ExternalCombatOverride = false;
        }
    }

    [Fact]
    public void ExternalCombatOverride_DefaultsOff_AndIsNotPersisted()
    {
        var config = new Configuration();
        config.ExternalCombatOverride = false;
        Assert.False(config.ExternalCombatOverride);

        try
        {
            // The override must never be saved: a crash mid-task would leave the rotation enabled on next load.
            config.ExternalCombatOverride = true;
            var json = Newtonsoft.Json.JsonConvert.SerializeObject(config);
            Assert.DoesNotContain(nameof(Configuration.ExternalCombatOverride), json);
            Assert.DoesNotContain(nameof(Configuration.EffectiveEnabled), json);
        }
        finally
        {
            config.ExternalCombatOverride = false;
        }
    }

    [Fact]
    public void ExternalCombatOverride_VisibleThroughRotationConfigCopy()
    {
        // Rotations read DutyConfigurationService's copy, refreshed only on zone or settings changes, so the
        // override is process-wide for the copy to see a bridge's write the same frame.
        var saved = new Configuration();
        var rotationCopy = Daedalus.Config.ConfigurationCopier.CreateRotationCopy(saved);

        try
        {
            saved.ExternalCombatOverride = true;
            Assert.True(rotationCopy.ExternalCombatOverride);
            Assert.True(rotationCopy.EffectiveEnabled);

            saved.ExternalCombatOverride = false;
            Assert.False(rotationCopy.ExternalCombatOverride);
        }
        finally
        {
            saved.ExternalCombatOverride = false;
        }
    }
}

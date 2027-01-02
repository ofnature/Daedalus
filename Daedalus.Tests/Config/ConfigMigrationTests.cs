using Daedalus.Config;
using Xunit;

namespace Daedalus.Tests.Config;

/// <summary>A new default does not reach a saved config, so changing one needs a migration.</summary>
public sealed class ConfigMigrationTests
{
    // A Configuration.Version bump without its migration block in Plugin silently skips it for every existing user.
    [Fact]
    public void CurrentConfigVersion_IsSeven()
    {
        Assert.Equal(7, new Daedalus.Configuration().Version);
    }

    [Fact]
    public void TheV7Migration_TurnsTheSplashGuardOn_ForSavedConfigs()
    {
        var dir = System.AppContext.BaseDirectory;
        while (!System.IO.File.Exists(System.IO.Path.Combine(dir, "Daedalus.sln")))
            dir = System.IO.Path.GetDirectoryName(dir)!;
        var source = System.IO.File.ReadAllText(System.IO.Path.Combine(dir, "Daedalus", "Plugin.cs")).Replace("\r\n", "\n");

        Assert.Contains(
            "if (configuration.Version < 7)\n        {\n            configuration.Targeting.AvoidSplashOnIdleEnemies = true;\n            configuration.Version = 7;",
            source);
    }

    // Phantom nukes hit far above the character's own skills, so holding them for burst leaves damage unspent;
    // with the hold on, a Phantom Red Mage casts only heals.
    [Fact]
    public void SaveDamageForBurst_DefaultsOff()
    {
        Assert.False(new PhantomConfig().SaveDamageForBurst);
    }

    [Fact]
    public void FreshConfig_NeedsNoMigration()
    {
        var config = new Daedalus.Configuration();

        Assert.False(config.Version < 7);
        Assert.False(config.Occult.SaveDamageForBurst);
        Assert.True(config.Targeting.AvoidSplashOnIdleEnemies);
    }
}

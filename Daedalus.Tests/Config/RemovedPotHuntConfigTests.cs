using Newtonsoft.Json;
using Xunit;

namespace Daedalus.Tests.Config;

/// <summary>
/// The pot hunt moved to Mercury, and its calibration lists went with it. Saved configs still hold
/// those lists, with a <c>$type</c> naming a class that no longer exists. Dalamud loads plugin configs
/// with type names on, so this pins that such a config still loads: a config that fails to load is
/// replaced with defaults, which would wipe every setting.
/// </summary>
public sealed class RemovedPotHuntConfigTests
{
    // Dalamud's plugin-config settings.
    private static readonly JsonSerializerSettings DalamudSettings = new()
    {
        TypeNameAssemblyFormatHandling = TypeNameAssemblyFormatHandling.Simple,
        TypeNameHandling = TypeNameHandling.Objects,
    };

    private const string OldConfig = """
        {
          "$type": "Daedalus.Configuration, Daedalus",
          "Version": 7,
          "Occult": {
            "$type": "Daedalus.Config.PhantomConfig, Daedalus",
            "ChemistElixirPartyHpPct": 0.31,
            "PotHuntCalibration": [
              { "$type": "Daedalus.Config.PotHuntCalibrationSample, Daedalus", "Band": "VeryFar", "ActualDistance": 586.021, "AngularErrorRadians": 0.2896967 },
              { "$type": "Daedalus.Config.PotHuntCalibrationSample, Daedalus", "Band": "Within", "ActualDistance": 27.96, "AngularErrorRadians": 0.745 }
            ],
            "ActivationRadiusSamples": [ 0.504, 1.46, 7.41 ],
            "UseTreasuresight": true
          }
        }
        """;

    [Fact]
    public void AConfigWithTheOldCalibration_StillLoads()
    {
        var config = JsonConvert.DeserializeObject<Dalamud.Configuration.IPluginConfiguration>(OldConfig, DalamudSettings);

        Assert.IsType<Daedalus.Configuration>(config);
    }

    [Fact]
    public void TheSettingsAroundTheOldCalibration_AreKept()
    {
        var config = (Daedalus.Configuration)JsonConvert.DeserializeObject<Dalamud.Configuration.IPluginConfiguration>(OldConfig, DalamudSettings)!;

        Assert.Equal(7, config.Version);
        Assert.Equal(0.31f, config.Occult.ChemistElixirPartyHpPct, 3);
        Assert.True(config.Occult.UseTreasuresight);
    }

    [Fact]
    public void ASavedConfig_NoLongerWritesTheCalibration()
    {
        var json = JsonConvert.SerializeObject(new Daedalus.Configuration(), DalamudSettings);

        Assert.DoesNotContain("PotHuntCalibration", json);
        Assert.DoesNotContain("ActivationRadiusSamples", json);
    }
}

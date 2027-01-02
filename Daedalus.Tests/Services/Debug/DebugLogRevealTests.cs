using System.IO;
using Daedalus.Services.Debug;
using Xunit;

namespace Daedalus.Tests.Services.Debug;

/// <summary>Opening the debug log's folder, which sits under the launcher's plugin config folder.</summary>
public class DebugLogRevealTests
{
    /// <summary>A path with a space in it, unquoted, makes Explorer open Documents.</summary>
    [Fact]
    public void ThePathIsQuotedForExplorer()
        => Assert.Equal(
            "/select,\"C:\\games\\sierra\\XIVLauncher\\pluginConfigs\\Daedalus\\daedalus-debug.log\"",
            DebugLogService.RevealArguments("C:\\games\\sierra\\XIVLauncher\\pluginConfigs\\Daedalus\\daedalus-debug.log"));

    [Fact]
    public void WithNoConfigFolderThereIsNothingToOpen()
        => Assert.False(new DebugLogService(configuration: null, logDirectory: null, log: null).RevealFile());

    [Fact]
    public void TheCommandOpensItAndSaysWhereItIs()
    {
        var plugin = File.ReadAllText(Path.Combine(Root(), "Daedalus", "Plugin.cs"));

        Assert.Matches(@"case ""log"":\s*chatGui\.Print\(debugLogService\.RevealFile\(\)", plugin);
        Assert.Contains("toggle | debug | log |", plugin);
    }

    [Fact]
    public void TheDebugLogTabHasTheButton()
    {
        var tab = File.ReadAllText(Path.Combine(Root(), "Daedalus", "Windows", "Debug", "Tabs", "DebugLogTab.cs"));

        Assert.Matches(@"ImGui\.Button\(""Open folder""\)\)\s*service\.RevealFile\(\);", tab);
    }

    private static string Root()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Daedalus.sln")))
            dir = dir.Parent;
        return dir!.FullName;
    }
}

using Huxy;

namespace Chrono.Core.Test;

/// <summary>
/// Without a valid version Chrono must fail instead of silently using 0.0.0.
/// </summary>
public class VersionInfoMissingVersionTest : IDisposable
{
    private const string Config = "default:\n  versionSchema: '{major}.{minor}.{patch}'\n  release:\n    newBranchSchema: 'release/v{major}'\n    newTagSchema: 'v{major}'\n";

    private readonly string _dir = Directory.CreateTempSubdirectory("chrono-missing-version").FullName;
    private string VersionFilePath => Path.Combine(_dir, "version.yml");

    public void Dispose()
    {
        Directory.Delete(_dir, true);
        GC.SuppressFinalize(this);
    }

    private VersionInfo Load(string content)
    {
        File.WriteAllText(VersionFilePath, content);
        return new VersionInfo(VersionFilePath, new VersionInfoTest.MockGitInfoProvider(), true);
    }

    [Theory]
    [InlineData("", "No version defined")]
    [InlineData("version:\n", "No version defined")]
    [InlineData("version: ''\n", "No version defined")]
    [InlineData("version: abc\n", "'abc'")]
    [InlineData("version: 1\n", "'1'")]
    [InlineData("version: 1.2.3-beta\n", "'1.2.3-beta'")]
    public void WithoutValidVersion_NothingIsResolved(string versionLine, string expected)
    {
        var content = versionLine + Config;
        var versionInfo = Load(content);

        IResult[] results =
        [
            versionInfo.GetVersion(), versionInfo.GetVersion("{major}"), versionInfo.GetNumericVersion(),
            versionInfo.ResolveSchema("{major}"), versionInfo.GetNewBranchNameFromKey("Default_Release_Config"),
            versionInfo.GetNewTagNameFromKey("Default_Release_Config"), versionInfo.BumpVersion(VersionComponent.Minor),
            versionInfo.SetVersion()
        ];

        Assert.All(results, result =>
        {
            Assert.False(result.Success);
            Assert.Contains(expected, result.Message);
            Assert.Contains(VersionFilePath, result.Message);
        });
        Assert.Equal(content, File.ReadAllText(VersionFilePath));
    }

    [Theory]
    [InlineData("0.0.0", "0.0.0")]
    [InlineData("1.2.3.4", "1.2.3")]
    public void ExplicitVersion_IsUsed(string version, string expected)
    {
        Assert.Equal(expected, Load($"version: {version}\n" + Config).GetVersion().Data);
    }

    [Fact]
    public void SetVersion_ReplacesAnInvalidVersion()
    {
        var versionInfo = Load("version: 1.2.3-beta\n" + Config);

        Assert.True(versionInfo.SetVersion("2.0.0").Success);
        Assert.Equal("2.0.0", versionInfo.GetVersion().Data);
        Assert.Equal("version: 2.0.0\n" + Config, File.ReadAllText(VersionFilePath));
    }

    [Fact]
    public void SetVersion_WithoutVersion_FailsWithClearMessage()
    {
        var result = Load(Config).SetVersion("2.0.0");

        Assert.False(result.Success);
        Assert.Contains("No version defined", result.Message);
        Assert.Equal(Config, File.ReadAllText(VersionFilePath));
    }

    [Fact]
    public void InheritedVersion_IsUsedButNotChanged()
    {
        File.WriteAllText(Path.Combine(_dir, "base.yml"), "version: 4.5.6\n" + Config);
        var versionInfo = Load("default:\n  inheritFrom: file://base.yml\n");

        Assert.Equal("4.5.6", versionInfo.GetVersion().Data);
        var result = versionInfo.SetVersion("5.0.0");
        Assert.False(result.Success);
        Assert.Contains("No version defined", result.Message);
    }
}

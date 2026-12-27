namespace Chrono.Core.Test;

/// <summary>
/// An incomplete version file must fail with a message that says what is missing.
/// </summary>
public class VersionInfoMissingConfigTest : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("chrono-missing-config").FullName;

    public void Dispose()
    {
        Directory.Delete(_dir, true);
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("version: 1.0.0\n")]
    [InlineData("version: 1.0.0\ndefault:\n")]
    [InlineData("version: 1.0.0\nbranches:\n")]
    [InlineData("version: 1.0.0\ndefault:\n  precision: Minor\n")]
    public void GetVersion_WithoutVersionSchema_NamesWhatIsMissing(string content)
    {
        var path = Path.Combine(_dir, "version.yml");
        File.WriteAllText(path, content);
        var versionInfo = new VersionInfo(path, new VersionInfoTest.MockGitInfoProvider(), true);

        foreach (var result in new[] { versionInfo.GetVersion(), versionInfo.GetNumericVersion() })
        {
            Assert.False(result.Success);
            Assert.Contains("No versionSchema configured", result.Message);
            Assert.Contains(path, result.Message);
        }
    }

    [Fact]
    public void ReleaseNames_WithoutReleaseSection_NameWhatIsMissing()
    {
        var path = Path.Combine(_dir, "version.yml");
        File.WriteAllText(path, "version: 1.0.0\ndefault:\n  versionSchema: '{major}'\nbranches:\n  develop:\n");
        var versionInfo = new VersionInfo(path, new VersionInfoTest.MockGitInfoProvider(), true);

        var branch = versionInfo.GetNewBranchNameFromKey("Default_Release_Config");
        var tag = versionInfo.GetNewTagNameFromKey("Default_Release_Config");
        var emptySection = versionInfo.GetNewBranchNameFromKey("develop");

        Assert.False(branch.Success);
        Assert.Contains($"No release config defined in {path}", branch.Message);
        Assert.Contains("newBranchSchema", branch.Message);
        Assert.False(tag.Success);
        Assert.Contains("newTagSchema", tag.Message);
        Assert.False(emptySection.Success);
        Assert.Contains("No config for branch develop found", emptySection.Message);
    }
}

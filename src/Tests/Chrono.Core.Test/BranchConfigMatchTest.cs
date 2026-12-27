using Chrono.Core.GitInfo;

namespace Chrono.Core.Test;

/// <summary>
/// Which branch config is used for a branch or a tag.
/// </summary>
[Collection("EnvVars")]
public class BranchConfigMatchTest : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose()
    {
        File.Delete(_path);
        GC.SuppressFinalize(this);
    }

    private class RefProvider(string branch, string tag) : IGitInfoProvider
    {
        public string BranchName => branch;
        public string TagName => tag;
        public string CommitHash => "0123456789abcdef";
        public string CommitShortHash => "0123456";
        public Huxy.Result LoadGitInfo(bool allowDirtyRepo, string dirtyRepoPlaceholder = "") => Huxy.Result.Ok();
    }

    private string VersionFor(IGitInfoProvider provider, string match)
    {
        File.WriteAllText(_path, "version: 1.0.0\ndefault:\n  versionSchema: 'default'\n  release:\n    versionSchema: 'release'\n" + match);
        return new VersionInfo(_path, provider, true).GetVersion().Data;
    }

    [Theory]
    [InlineData("vnext", "", "default")]
    [InlineData("vnext", null, "default")]
    [InlineData("(no branch)", "v1.0", "release")]
    [InlineData("(no branch)", "other", "default")]
    public void TagPattern_OnlyMatchesTags(string branch, string? tag, string expected)
    {
        Assert.Equal(expected, VersionFor(new RefProvider(branch, tag!), "    match:\n      - tag::^v.*\n"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("    match:\n")]
    [InlineData("    match: []\n")]
    public void ConfigWithoutMatch_NeverMatches(string match)
    {
        Assert.Equal("default", VersionFor(new RefProvider("main", ""), match));
    }

    [Theory]
    [InlineData("refs/heads/vnext", "default")]
    [InlineData("refs/tags/vnext", "release")]
    public void TagPattern_AzureDevOps_TellsTagsFromBranches(string sourceBranch, string expected)
    {
        Environment.SetEnvironmentVariable("BUILD_SOURCEBRANCH", sourceBranch);
        Environment.SetEnvironmentVariable("BUILD_SOURCEBRANCHNAME", "vnext");
        Environment.SetEnvironmentVariable("BUILD_SOURCEVERSION", "0123456789abcdef");
        try
        {
            Assert.Equal(expected, VersionFor(new AzureDevOpsProvider(), "    match:\n      - tag::^v.*\n"));
        }
        finally
        {
            foreach (var name in new[] { "BUILD_SOURCEBRANCH", "BUILD_SOURCEBRANCHNAME", "BUILD_SOURCEVERSION" })
                Environment.SetEnvironmentVariable(name, null);
        }
    }
}

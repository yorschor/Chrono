using Chrono.Core.GitInfo;

namespace Chrono.Core.Test;

/// <summary>
/// Detection of the CI system and the values read from its environment variables.
/// </summary>
[Collection("EnvVars")]
public class CiProviderTest : IDisposable
{
    private static readonly string[] CiVars =
    [
        "CHRONO_CI", "GITHUB_REPOSITORY", "GITLAB_CI", "CIRCLECI", "TRAVIS", "TF_BUILD", "BITBUCKET_BUILD_NUMBER", "APPVEYOR", "DRONE",
        "BUILDKITE"
    ];

    // The tests run on a CI system themselves, so its variables are cleared first and restored afterwards.
    private readonly Dictionary<string, string?> _original =
        CiVars.Concat(["GITHUB_REF", "BUILD_SOURCEBRANCH", "BUILD_SOURCEBRANCHNAME"])
            .ToDictionary(name => name, Environment.GetEnvironmentVariable);

    public CiProviderTest()
    {
        foreach (var name in _original.Keys) Environment.SetEnvironmentVariable(name, null);
    }

    public void Dispose()
    {
        foreach (var (name, value) in _original) Environment.SetEnvironmentVariable(name, value);
        GC.SuppressFinalize(this);
    }

    [Theory]
    [InlineData("CHRONO_CI", typeof(GenericEnvProvider))]
    [InlineData("GITHUB_REPOSITORY", typeof(GitHubProvider))]
    [InlineData("GITLAB_CI", typeof(GitLabProvider))]
    [InlineData("CIRCLECI", typeof(CircleCiProvider))]
    [InlineData("TRAVIS", typeof(TravisCiProvider))]
    [InlineData("TF_BUILD", typeof(AzureDevOpsProvider))]
    [InlineData("BITBUCKET_BUILD_NUMBER", typeof(BitbucketProvider))]
    [InlineData("APPVEYOR", typeof(AppVeyorProvider))]
    [InlineData("DRONE", typeof(DroneCiProvider))]
    [InlineData("BUILDKITE", typeof(BuildkiteProvider))]
    public void Get_ReturnsTheProviderOfTheCiSystem(string variable, Type expected)
    {
        Environment.SetEnvironmentVariable(variable, "1");

        Assert.IsType(expected, GitInfo.GitInfo.Get());
    }

    [Fact]
    public void Get_WithoutCiSystem_ReadsTheRepository() => Assert.IsType<GitRepoProvider>(GitInfo.GitInfo.Get());

    [Fact]
    public void Get_ChronoCiWinsOverADetectedCiSystem()
    {
        foreach (var name in CiVars) Environment.SetEnvironmentVariable(name, "1");

        Assert.IsType<GenericEnvProvider>(GitInfo.GitInfo.Get());
    }

    [Theory]
    [InlineData("refs/heads/main", "main", "")]
    [InlineData("refs/heads/release/v1.0", "release/v1.0", "")]
    [InlineData("refs/tags/v1.0", "v1.0", "v1.0")]
    [InlineData("refs/pull/7/merge", "refs/pull/7/merge", "")]
    [InlineData(null, "", "")]
    public void GitHub_ReturnsNamesWithoutTheRefPrefix(string? gitRef, string branch, string tag)
    {
        Environment.SetEnvironmentVariable("GITHUB_REF", gitRef);
        var provider = new GitHubProvider();

        Assert.Equal(branch, provider.BranchName);
        Assert.Equal(tag, provider.TagName);
    }

    [Theory]
    [InlineData("refs/heads/main", "main", "main", "")]
    [InlineData("refs/heads/release/v1.0", "v1.0", "release/v1.0", "")]
    [InlineData("refs/tags/v1.0", "v1.0", "v1.0", "v1.0")]
    [InlineData("refs/pull/7/merge", "merge", "refs/pull/7/merge", "")]
    [InlineData(null, "main", "main", "")]
    public void AzureDevOps_ReturnsTheFullBranchName(string? sourceBranch, string sourceBranchName, string branch, string tag)
    {
        Environment.SetEnvironmentVariable("BUILD_SOURCEBRANCH", sourceBranch);
        Environment.SetEnvironmentVariable("BUILD_SOURCEBRANCHNAME", sourceBranchName);
        var provider = new AzureDevOpsProvider();

        Assert.Equal(branch, provider.BranchName);
        Assert.Equal(tag, provider.TagName);
    }
}

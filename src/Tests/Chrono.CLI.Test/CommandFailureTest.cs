using LibGit2Sharp;

namespace Chrono.CLI.Test;

/// <summary>
/// Failing commands must return a non-zero exit code and print the real error.
/// </summary>
public class CommandFailureTest
{
    private readonly CliTestHelper _app = new();

    [Theory]
    [InlineData("set", "2.0.0")]
    [InlineData("bump", "minor")]
    [InlineData("tag")]
    [InlineData("branch")]
    [InlineData("release")]
    public void IgnoreDirty_DoesNotHideAMissingVersionFile(params string[] command)
    {
        var (exitCode, output) = _app.Run([.. command, "-i", "-f", "missing.yml"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("missing.yml", output);
    }

    [Theory]
    [InlineData("version: 1.0.0\ndefault:\n  versionSchema: '{major}[-]{branch}'\n  bogus: 1\n", "bogus")]
    [InlineData("version: 1.0.0\nbogus: '[-]'\ndefault:\n  versionSchema: '{major}'\n", "bogus")]
    [InlineData("version: 1.0.0\ndefault:\n  versionSchema: '{major}[-]{branch}\n", "versionSchema")]
    public void YamlError_NextToADelimiterBlock_IsPrinted(string content, string expected)
    {
        File.WriteAllText(Path.Combine(_app.TempDirectory, "version.yml"), content);

        var (exitCode, output) = _app.Run(["get"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("YAML parsing error", output);
        Assert.Contains(expected, output);
        Assert.Contains("Full error message", output);
    }

    [Fact]
    public void Set_InvalidVersionWithBrackets_IsPrinted()
    {
        var (exitCode, output) = _app.Run(["set", "x[y]", "-i"]);

        Assert.Equal(1, exitCode);
        Assert.Contains("x[y] is not a valid version", output);
    }
}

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
}

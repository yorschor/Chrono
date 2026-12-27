using System.Diagnostics;
using Chrono.Core.Test;
using LibGit2Sharp;
using Spectre.Console;
using Spectre.Console.Cli.Testing;
using Spectre.Console.Testing;
[assembly: CollectionBehavior(DisableTestParallelization = true)]
namespace Chrono.CLI.Test;

public class CliTestHelper : CoreTestHelper
{
    private readonly CommandAppTester _fixture;

    #region Setup

    public CliTestHelper()
    {
        _fixture = new CommandAppTester();
        _fixture.Configure(Chrono.GetAppConfigurator());
    }

    #endregion

    /// <summary>Runs a command in the test repository, or in another directory, and returns its exit code and output.</summary>
    public (int ExitCode, string Output) Run(string[] command, string directory = "")
    {
        Directory.SetCurrentDirectory(string.IsNullOrEmpty(directory) ? TempDirectory : directory);
        var console = new TestConsole();
        console.Profile.Width = 500;
        AnsiConsole.Console = console;
        var result = _fixture.Run(command);
        return (result.ExitCode, console.Output);
    }

    public void RunAndAssert(string[] command, string expectedOutput)
    {
        Directory.SetCurrentDirectory(TempDirectory);
        var console = new TestConsole();
        AnsiConsole.Console = console;
        _fixture.Run(command);
        if (!string.IsNullOrEmpty(expectedOutput))
        {
            Assert.Equivalent(expectedOutput, console.Output.Trim());
        }

        Debug.WriteLine($"Match: {string.Join(" ", command)} -> <{expectedOutput}>");
    }

    public void CommitVersion(Repository repo, string message = "")
    {
        repo.Index.Add("version.yml");
        repo.Index.Write();
        repo.Commit(string.IsNullOrEmpty(message) ? "Set version to 5.6.4" : message,
            new Signature("Test User", "test@example.com", DateTimeOffset.Now), new Signature("Test User", "test@example.com", DateTimeOffset.Now));
    }
}
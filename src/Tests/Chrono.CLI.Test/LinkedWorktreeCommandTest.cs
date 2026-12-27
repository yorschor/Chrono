using LibGit2Sharp;

namespace Chrono.CLI.Test;

/// <summary>
/// The writing commands inside a linked worktree (git worktree add).
/// </summary>
public class LinkedWorktreeCommandTest : IDisposable
{
    private readonly CliTestHelper _app = new();
    private readonly string _worktree = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());

    public LinkedWorktreeCommandTest()
    {
        using (var repo = new Repository(_app.TempDirectory))
        {
            repo.Worktrees.Add(repo.Head.Tip.Sha, "chrono-cli-worktree", _worktree, false);
        }

        using var worktree = new Repository(_worktree);
        LibGit2Sharp.Commands.Checkout(worktree, worktree.Head, new CheckoutOptions { CheckoutModifiers = CheckoutModifiers.Force });
    }

    public void Dispose()
    {
        Directory.SetCurrentDirectory(Path.GetTempPath());
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void Set_WritesTheVersionFileOfTheWorktree()
    {
        var (exitCode, output) = _app.Run(["set", "3.0.0"], _worktree);

        Assert.True(exitCode == 0, output);
        Assert.Contains("version: 3.0.0", File.ReadAllText(Path.Combine(_worktree, "version.yml")));
        Assert.Contains("version: 1.0.0", File.ReadAllText(Path.Combine(_app.TempDirectory, "version.yml")));
    }

    [Fact]
    public void ReleaseCommit_CommitsOnTheBranchOfTheWorktree()
    {
        string mainTip;
        using (var repo = new Repository(_app.TempDirectory)) mainTip = repo.Head.Tip.Sha;

        var (exitCode, output) = _app.Run(["release", "-ci"], _worktree);

        Assert.True(exitCode == 0, output);
        using var main = new Repository(_app.TempDirectory);
        using var worktree = new Repository(_worktree);
        Assert.Equal(mainTip, main.Head.Tip.Sha);
        Assert.Contains("Chrono: Set version", worktree.Head.Tip.Message);
        Assert.Equal(mainTip, main.Branches["release/v1.0"].Tip.Sha);
    }
}

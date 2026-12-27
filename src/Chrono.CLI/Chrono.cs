using System.ComponentModel;
using System.Reflection;
using Chrono.Commands.Core;
using Chrono.Commands.Git;
using Chrono.Commands.Miscellaneous;
using Chrono.Core;
using Chrono.Core.Helpers;
using Chrono.Helpers;
using Huxy;
using LibGit2Sharp;
using NLog;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Chrono;

public static class Chrono
{
    public static int Main(string[] args)
    {
        var app = new CommandApp();
        app.Configure(GetAppConfigurator());
        return app.Run(args);
    }

    public static Action<IConfigurator> GetAppConfigurator() => config =>
    {
        NLogHelper.ConfigureNLog();
        config.SetApplicationName("chrono");
        config.UseAssemblyInformationalVersion();

        config.AddCommand<InitCommand>("init")
            .WithDescription("Initializes the current directory with the required files for Chrono to work")
            .WithExample("init");

        config.AddCommand<GetVersionCommand>("get")
            .WithDescription("Gets the current version of the project")
            .WithExample("get");

        config.AddCommand<SetVersionCommand>("set")
            .WithDescription("Sets the current version of the project")
            .WithExample("set");

        config.AddCommand<BumpVersionCommand>("bump")
            .WithDescription("Increments the current version of the project")
            .WithExample("bump");

        config.AddCommand<CreateReleaseBranchCommand>("release")
            .WithDescription("Creates a new release branch");
        config.AddCommand<CreateTagCommand>("tag")
            .WithDescription("Creates a new tag");
        config.AddCommand<CreateBranchCommand>("branch")
            .WithDescription("Creates a new branch");

        config.AddCommand<GetInfoCommand>("info")
            .WithDescription("Gets information about Chrono");
    };
}

public class BaseCommandSettings : CommandSettings
{
    public readonly ILogger Logger = LogManager.GetCurrentClassLogger();

    [CommandOption("-d|--debug")] public bool Debug { get; init; } = false;
    [CommandOption("-t|--trace")] public bool Trace { get; init; } = false;

    [CommandOption("-i|--ignore-dirty")] public bool IgnoreDirty { get; init; } = false;

    [CommandOption("-f|--file")]
    [Description("Name of the version file, or several separated by ',' in order of preference (default: version.yml)")]
    public string VersionFileName { get; init; } = "";

    public Result<Repository> GetRepo(string startDir = "")
    {
        if (string.IsNullOrEmpty(startDir))
        {
            startDir = Directory.GetCurrentDirectory();
        }

        var repoPath = Repository.Discover(startDir);
        Logger.Trace($"Discovered Repo: {repoPath}");
        if (string.IsNullOrEmpty(repoPath))
        {
            return Result.Fail<Repository>($"No Repo found from starting directory {startDir}");
        }

        // Open the discovered git directory itself. In a linked worktree or submodule it is not "<root>/.git".
        return Result.Ok(new Repository(repoPath));
    }

    public bool ContinueIfDirty()
    {
        var repoIsDirty = GetRepo().Data.RetrieveStatus(new StatusOptions()).IsDirty;
        if (!repoIsDirty || IgnoreDirty) return true;
        if (AnsiConsole.Confirm("Working tree isn't clean. Do you want to continue?")) return true;
        AnsiConsole.MarkupLine("Aborting! No changes have bee made!");
        return false;
    }

    /// <param name="replacesVersion">True if the command overwrites the version, so the current one may be invalid.</param>
    internal VersionInfo? ValidateVersionInfo(bool replacesVersion = false)
    {
        var infoGetResult = VersionInfo.Get(IgnoreDirty, versionFileName: VersionFileName);
        if (!infoGetResult)
        {
            infoGetResult.PrintFailures();
            return null;
        }

        var versionInfo = infoGetResult.Data;
        if (!replacesVersion)
        {
            var versionResult = versionInfo.GetVersion();
            if (!versionResult)
            {
                versionResult.PrintFailures();
                return null;
            }
        }

        return ContinueIfDirty() ? versionInfo : null;
    }

    public string AppVersion => Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "Unknown Version";
    
    public void MarkupAndTrace(string message)
    {
        AnsiConsole.MarkupLine(message);
        Logger.Trace(message);
    }
}
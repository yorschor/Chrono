using Chrono.Core;
using Microsoft.Build.Framework;
// ReSharper disable UnusedAutoPropertyAccessor.Global

namespace Chrono.DotnetTasks;

public class StampVersionTask : Microsoft.Build.Utilities.Task
{
    public bool IgnoreDirtyRepo { get; set; }
    
    public bool UseEnvVars { get; set; }

    /// <summary>
    /// Version file name, or several separated by ',' in order of preference. Empty means "version.yml".
    /// Set with the ChronoVersionFile MSBuild property.
    /// </summary>
    public string VersionFileName { get; set; }

    [Output] public string AssemblyVersion { get; private set; }

    [Output] public string FileVersion { get; private set; }

    [Output] public string InformationalVersion { get; private set; }

    [Output] public string PackageVersion { get; private set; }

    public override bool Execute()
    {
        try
        {
            var infoGetResult = VersionInfo.Get(IgnoreDirtyRepo, UseEnvVars, versionFileName: VersionFileName ?? "");
            if (!infoGetResult)
            {
                Log.LogError(infoGetResult.Message);
                return false;
            }

            var parseFullVersionResult = infoGetResult.Data.GetVersion();
            if (!parseFullVersionResult)
            {
                Log.LogError(parseFullVersionResult.Message);
                return false;
            }

            InformationalVersion = parseFullVersionResult.Data;
            PackageVersion = parseFullVersionResult.Data;

            Log.LogMessage("Chrono -> Resolving full version to " + parseFullVersionResult.Data);
            var parseNumericVersionResult = infoGetResult.Data.GetNumericVersion();
            if (!parseNumericVersionResult)
            {
                Log.LogError(parseNumericVersionResult.Message);
                return false;
            }

            AssemblyVersion = parseNumericVersionResult.Data;
            FileVersion = parseNumericVersionResult.Data;

            Log.LogMessage("Chrono -> Resolving numeric version to " + parseNumericVersionResult.Data);

            return true;
        }
        catch (Exception ex)
        {
            Log.LogErrorFromException(ex);
            return false;
        }
    }
}
using Chrono.Core.Helpers;

namespace Chrono.Core.Test;

/// <summary>
/// An explicitly named file and a filesystem root as stop directory.
/// </summary>
public class DirectoryHelperExplicitTargetTest : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("chrono-explicit-target").FullName;

    public void Dispose()
    {
        Directory.Delete(_root, true);
        GC.SuppressFinalize(this);
    }

    private string Touch(params string[] relativePath)
    {
        var path = Path.Combine([_root, .. relativePath]);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "version: 1.0.0");
        return path;
    }

    [Theory]
    [InlineData("version.yaml")]
    [InlineData("version.yml")]
    public void Find_StartNamesAVersionFile_ThatFileWinsOverItsAlias(string named)
    {
        var yml = Touch("svc", "version.yml");
        var yaml = Touch("svc", "version.yaml");
        var expected = named == "version.yml" ? yml : yaml;

        var result = DirectoryHelper.Find(expected, _root, ["version.yml"]);

        Assert.True(result.Success, result.Message);
        Assert.Equal(expected, result.Data);
    }

    [Fact]
    public void Find_StartNamesAFileWithAnotherName_SearchesFromItsDirectory()
    {
        var version = Touch("svc", "version.yml");
        var other = Touch("svc", "notes.txt");

        var result = DirectoryHelper.Find(other, _root, ["version.yml"]);

        Assert.True(result.Success, result.Message);
        Assert.Equal(version, result.Data);
    }

    [Fact]
    public void Find_StartNamesAVersionFileOutsideStop_Fails()
    {
        var outside = Directory.CreateTempSubdirectory("chrono-outside").FullName;
        try
        {
            var file = Path.Combine(outside, "version.yml");
            File.WriteAllText(file, "version: 1.0.0");
            Touch("version.yml");

            var result = DirectoryHelper.Find(file, _root, ["version.yml"]);

            Assert.False(result.Success);
            Assert.Contains("is not inside", result.Message);
        }
        finally
        {
            Directory.Delete(outside, true);
        }
    }

    [Fact]
    public void Find_StopIsTheFilesystemRoot_StillFindsTheFileBelow()
    {
        var version = Touch("version.yml");
        var start = Path.Combine(_root, "a", "b");
        Directory.CreateDirectory(start);

        var result = DirectoryHelper.Find(start, Path.GetPathRoot(_root)!, ["version.yml"]);

        Assert.True(result.Success, result.Message);
        Assert.Equal(version, result.Data);
    }
}

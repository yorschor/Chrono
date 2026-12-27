namespace Chrono.Core.Test;

/// <summary>
/// inheritFrom with a file:// path is relative to the directory of the inheriting file, whatever that file is called.
/// </summary>
public class VersionFileInheritFromTest : IDisposable
{
    private readonly string _dir = Directory.CreateTempSubdirectory("chrono-inherit").FullName;

    public void Dispose()
    {
        Directory.Delete(_dir, true);
        GC.SuppressFinalize(this);
    }

    private string Write(string relativePath, string content)
    {
        var path = Path.Combine(_dir, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, content);
        return path;
    }

    private string WriteSchema(string relativePath, string schema) =>
        Write(relativePath, $"version: 1.0.0\ndefault:\n  versionSchema: '{schema}'\n");

    [Theory]
    [InlineData("version.yml")]
    [InlineData("version.yaml")]
    [InlineData("Version.yml")]
    [InlineData("component.yml")]
    [InlineData("my-version.yml")]
    public void From_RelativePath_IsResolvedFromTheDirectoryOfTheInheritingFile(string fileName)
    {
        WriteSchema("version.yml", "root");
        var path = Write(Path.Combine("svc", fileName), "version: 2.0.0\ndefault:\n  inheritFrom: file://../version.yml\n");

        var result = VersionFile.From(path);

        Assert.True(result.Success, result.Message);
        Assert.Equal("root", result.Data.Default.VersionSchema);
        Assert.Equal("2.0.0", result.Data.Version);
    }

    [Fact]
    public void From_CustomName_DoesNotInheritTheVersionFileNextToIt()
    {
        WriteSchema("version.yml", "root");
        WriteSchema(Path.Combine("svc", "version.yml"), "svc");
        var path = Write(Path.Combine("svc", "component.yml"), "version: 2.0.0\ndefault:\n  inheritFrom: file://../version.yml\n");

        Assert.Equal("root", VersionFile.From(path).Data.Default.VersionSchema);
    }

    [Theory]
    [InlineData("file://../base.yml")]
    [InlineData("file://../shared/base.yml")]
    public void From_InheritedFileWithAnotherName_IsFound(string inheritFrom)
    {
        WriteSchema("base.yml", "base");
        WriteSchema(Path.Combine("shared", "base.yml"), "base");
        var path = Write(Path.Combine("svc", "version.yml"), $"version: 2.0.0\ndefault:\n  inheritFrom: {inheritFrom}\n");

        var result = VersionFile.From(path);

        Assert.True(result.Success, result.Message);
        Assert.Equal("base", result.Data.Default.VersionSchema);
    }

    [Theory]
    [InlineData("version.yml", "file://../")]
    [InlineData("version.yml", "file://..")]
    [InlineData("version.yaml", "file://../")]
    public void From_InheritedDirectory_UsesTheVersionFileInIt(string rootFile, string inheritFrom)
    {
        WriteSchema(rootFile, "root");
        var path = Write(Path.Combine("svc", "component.yml"), $"version: 2.0.0\ndefault:\n  inheritFrom: {inheritFrom}\n");

        var result = VersionFile.From(path);

        Assert.True(result.Success, result.Message);
        Assert.Equal("root", result.Data.Default.VersionSchema);
    }

    [Fact]
    public void From_AbsolutePath_IsUsedAsIs()
    {
        var target = WriteSchema(Path.Combine("shared", "base.yml"), "base");
        var path = Write(Path.Combine("svc", "component.yml"), $"version: 2.0.0\ndefault:\n  inheritFrom: file://{target}\n");

        var result = VersionFile.From(path);

        Assert.True(result.Success, result.Message);
        Assert.Equal("base", result.Data.Default.VersionSchema);
    }

    [Fact]
    public void From_MissingInheritedFile_NamesTheResolvedPath()
    {
        var path = Write(Path.Combine("svc", "component.yml"), "version: 2.0.0\ndefault:\n  inheritFrom: file://../base.yml\n");

        var result = VersionFile.From(path);

        Assert.False(result.Success);
        Assert.Contains(Path.Combine(_dir, "base.yml"), result.Message);
    }
}

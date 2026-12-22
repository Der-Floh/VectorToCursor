using System.IO.Compression;
using VectorToCursor.Desktop;

namespace VectorToCursor.Tests.Desktop;

public sealed class PortablePackageConverterTests : IDisposable
{
    private const string PackageId = "VectorToCursor";

    private readonly TemporaryDirectory _directory = new();

    public void Dispose() => _directory.Dispose();

    [Fact]
    public void Convert_MovesEveryFileToItsPlaceInTheUpdatePackage()
    {
        string portable = CreateZip("Update.exe", "VectorToCursor.exe", ".portable", "current/sq.version", "current/VectorToCursor.Desktop.exe", "current/data/icons.bin");

        Assert.Equal(
            [
                ("VectorToCursor.nuspec", "current/sq.version"),
                ("lib/app/Squirrel.exe", "Update.exe"),
                ("lib/app/VectorToCursor.Desktop.exe", "current/VectorToCursor.Desktop.exe"),
                ("lib/app/VectorToCursor_ExecutionStub.exe", "VectorToCursor.exe"),
                ("lib/app/data/icons.bin", "current/data/icons.bin"),
                ("lib/app/sq.version", "current/sq.version"),
            ],
            ReadZip(Convert(portable)));
    }

    [Fact]
    public void Convert_ZipOfSomethingElse_Throws()
    {
        string other = CreateZip("readme.txt");

        Assert.Throws<InvalidDataException>(() => Convert(other));
    }

    [Theory]
    [InlineData("current/../../evil.exe")]
    [InlineData("/evil.exe")]
    public void Convert_PathOutsideThePackage_Throws(string path)
    {
        string unsafeZip = CreateZip("current/sq.version", path);

        Assert.Throws<InvalidDataException>(() => Convert(unsafeZip));
    }

    private string Convert(string portablePath)
    {
        string packagePath = _directory.PathOf("package.nupkg");
        PortablePackageConverter.ConvertToFullPackage(portablePath, packagePath, PackageId, TestContext.Current.CancellationToken);
        return packagePath;
    }

    /// <summary>Creates a ZIP whose files contain their own path.</summary>
    private string CreateZip(params string[] paths)
    {
        string zipPath = _directory.PathOf("portable.zip");
        using ZipArchive archive = ZipFile.Open(zipPath, ZipArchiveMode.Create);
        foreach (string path in paths)
        {
            using StreamWriter writer = new(archive.CreateEntry(path).Open());
            writer.Write(path);
        }
        return zipPath;
    }

    private static List<(string Path, string Content)> ReadZip(string path)
    {
        using ZipArchive archive = ZipFile.OpenRead(path);
        return [.. archive.Entries.Select(entry => (entry.FullName, ReadText(entry))).OrderBy(entry => entry.FullName, StringComparer.Ordinal)];
    }

    private static string ReadText(ZipArchiveEntry entry)
    {
        using StreamReader reader = new(entry.Open());
        return reader.ReadToEnd();
    }
}

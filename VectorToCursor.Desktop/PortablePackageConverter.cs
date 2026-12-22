using System.IO.Compression;

namespace VectorToCursor.Desktop;

/// <summary>
/// Rebuilds Velopack's full update package from the portable zip of the same release, which holds the same files in another layout.
/// </summary>
internal static class PortablePackageConverter
{
    private const char ZipSeparator = '/';
    private const string PortableContentFolder = "current/";
    private const string PortableManifestPath = PortableContentFolder + "sq.version";
    private const string PortableUpdaterName = "Update.exe";
    private const string PackageContentFolder = "lib/app/";
    private const string PackageUpdaterPath = PackageContentFolder + "Squirrel.exe";
    private const string PackageStubSuffix = "_ExecutionStub.exe";
    private const string ManifestExtension = ".nuspec";
    private const string ExecutableExtension = ".exe";
    private const string ParentFolderSegment = "..";

    public static void ConvertToFullPackage(string portableZipPath, string fullPackagePath, string packageId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrEmpty(portableZipPath);
        ArgumentException.ThrowIfNullOrEmpty(fullPackagePath);
        ArgumentException.ThrowIfNullOrEmpty(packageId);

        using ZipArchive portable = ZipFile.OpenRead(portableZipPath);
        ZipArchiveEntry manifest = portable.GetEntry(PortableManifestPath) ?? throw new InvalidDataException($"The release file isn't a portable app package: it has no {PortableManifestPath}.");

        using FileStream packageFile = File.Create(fullPackagePath);
        using ZipArchive package = new(packageFile, ZipArchiveMode.Create);
        CopyEntry(manifest, package, packageId + ManifestExtension);
        foreach (ZipArchiveEntry entry in portable.Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (GetPackagePath(entry.FullName) is string packagePath)
                CopyEntry(entry, package, packagePath);
        }
    }

    private static string? GetPackagePath(string portablePath)
    {
        string path = portablePath.Replace('\\', ZipSeparator);
        if (path.EndsWith(ZipSeparator))
            return null;

        EnsureStaysInsidePackage(path);
        if (path.StartsWith(PortableContentFolder, StringComparison.OrdinalIgnoreCase))
            return PackageContentFolder + path[PortableContentFolder.Length..];
        if (path.Contains(ZipSeparator) || !path.EndsWith(ExecutableExtension, StringComparison.OrdinalIgnoreCase))
            return null;

        return path.Equals(PortableUpdaterName, StringComparison.OrdinalIgnoreCase)
            ? PackageUpdaterPath
            : PackageContentFolder + Path.GetFileNameWithoutExtension(path) + PackageStubSuffix;
    }

    private static void EnsureStaysInsidePackage(string path)
    {
        if (Path.IsPathRooted(path) || path.Split(ZipSeparator).Contains(ParentFolderSegment, StringComparer.Ordinal))
            throw new InvalidDataException($"The release file contains an unsafe path: {path}");
    }

    private static void CopyEntry(ZipArchiveEntry source, ZipArchive package, string packagePath)
    {
        ZipArchiveEntry entry = package.CreateEntry(packagePath, CompressionLevel.Optimal);
        entry.LastWriteTime = source.LastWriteTime;
        using Stream input = source.Open();
        using Stream output = entry.Open();
        input.CopyTo(output);
    }
}

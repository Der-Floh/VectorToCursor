using System.Runtime.Versioning;
using Microsoft.Extensions.Logging;
using VectorToCursor.Services.Updates;
using Velopack;
using Velopack.Locators;
using Velopack.NuGet;

namespace VectorToCursor.Desktop;

[SupportedOSPlatform("windows")]
internal sealed class VelopackAppInstallation : IAppInstallation
{
    private const string PortablePackageSuffix = "-Portable.zip";
    private const string FullPackageSuffix = "-full.nupkg";
    private const string PackageExtension = ".nupkg";
    private const string PartialExtension = ".partial";

    private readonly IVelopackLocator _locator;
    private readonly ILogger<VelopackAppInstallation> _logger;
    private readonly UpdateLocation? _updateLocation;
    private VelopackAsset? _preparedPackage;

    public VelopackAppInstallation(IVelopackLocator locator, ILogger<VelopackAppInstallation> logger)
    {
        ArgumentNullException.ThrowIfNull(locator);
        ArgumentNullException.ThrowIfNull(logger);

        SemanticVersion installedVersion = locator.CurrentlyInstalledVersion ?? throw new ArgumentException("This copy of the app wasn't installed by Velopack.", nameof(locator));
        _locator = locator;
        _logger = logger;
        _updateLocation = FindUpdateLocation(locator);
        CurrentVersion = ToVersion(installedVersion);
    }

    public bool CanInstallUpdates => _updateLocation is not null;

    public Version CurrentVersion { get; }

    public string? UpdateAssetName => _updateLocation is null ? null : GetAssetName(_updateLocation);

    public string? UpdateDownloadPath => _updateLocation is null ? null : Path.Combine(_updateLocation.PackagesDirectory, GetAssetName(_updateLocation) + PartialExtension);

    public Version? PreparedUpdateVersion => _preparedPackage is null ? null : ToVersion(_preparedPackage.Version);

    public async Task PrepareUpdateAsync(string releaseFilePath, Version version, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(releaseFilePath);
        ArgumentNullException.ThrowIfNull(version);

        UpdateLocation location = _updateLocation ?? throw new InvalidOperationException("This copy of the app can't install updates by itself.");
        _preparedPackage = await Task.Run(() => PreparePackage(location, releaseFilePath, version, cancellationToken), cancellationToken);
    }

    public void InstallPreparedUpdate(bool restart)
    {
        VelopackAsset package = _preparedPackage ?? throw new InvalidOperationException("No update has been downloaded yet.");
        UpdateExe.Apply(_locator, package, silent: !restart, _locator.Process.GetCurrentProcessId(), restart);
    }

    private VelopackAsset PreparePackage(UpdateLocation location, string releaseFilePath, Version version, CancellationToken cancellationToken)
    {
        string packagePath = Path.Combine(location.PackagesDirectory, $"{location.AppId}-{version}{FullPackageSuffix}");
        string partialPath = packagePath + PartialExtension;
        try
        {
            PortablePackageConverter.ConvertToFullPackage(releaseFilePath, partialPath, location.AppId, cancellationToken);
            ZipPackage package = new(partialPath, loadUpdateExe: true);
            EnsureMatchesThisApp(package, location, version);
            File.Move(partialPath, packagePath, overwrite: true);
            ReplaceUpdateExe(package.UpdateExeBytes, location.UpdateExePath);
        }
        finally
        {
            DeleteFile(partialPath);
        }

        DeletePackagesExcept(location.PackagesDirectory, packagePath);
        _logger.LogInformation("Prepared update package {Package}", packagePath);
        return VelopackAsset.FromNupkgNoChecksum(packagePath);
    }

    private static void EnsureMatchesThisApp(PackageManifest package, UpdateLocation location, Version version)
    {
        if (!string.Equals(package.Id, location.AppId, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The release file contains the app '{package.Id}' instead of '{location.AppId}'.");
        if (!string.Equals(package.Channel, location.Channel, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The release file is built for {package.Channel} instead of {location.Channel}.");
        if (package.Version is null || ToVersion(package.Version) != version)
            throw new InvalidDataException($"The release file contains version {package.Version} instead of {version}.");
    }

    private void ReplaceUpdateExe(byte[]? updateExe, string updateExePath)
    {
        if (updateExe is null)
        {
            _logger.LogWarning("The update package has no Update.exe; the installed one applies it");
            return;
        }

        string partialPath = updateExePath + PartialExtension;
        try
        {
            File.WriteAllBytes(partialPath, updateExe);
            File.Move(partialPath, updateExePath, overwrite: true);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't replace {UpdateExe}; the installed one applies the update", updateExePath);
            DeleteFile(partialPath);
        }
    }

    private void DeletePackagesExcept(string packagesDirectory, string packageToKeep)
    {
        foreach (string path in Directory.GetFiles(packagesDirectory).Where(path => IsLeftoverPackage(path, packageToKeep)))
            DeleteFile(path);
    }

    private static bool IsLeftoverPackage(string path, string packageToKeep) =>
        !string.Equals(path, packageToKeep, StringComparison.OrdinalIgnoreCase)
        && (path.EndsWith(PackageExtension, StringComparison.OrdinalIgnoreCase) || path.EndsWith(PartialExtension, StringComparison.OrdinalIgnoreCase));

    private void DeleteFile(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete {Path}", path);
        }
    }

    private static UpdateLocation? FindUpdateLocation(IVelopackLocator locator) =>
        locator is { AppId: string appId, Channel: string channel, RootAppDir: not null, PackagesDir: string packagesDirectory, UpdateExePath: string updateExePath }
            ? new UpdateLocation(appId, channel, packagesDirectory, updateExePath)
            : null;

    private static string GetAssetName(UpdateLocation location) => $"{location.AppId}-{location.Channel}{PortablePackageSuffix}";

    private static Version ToVersion(SemanticVersion version) => new(version.Major, version.Minor, version.Patch);

    private sealed record UpdateLocation(string AppId, string Channel, string PackagesDirectory, string UpdateExePath);
}

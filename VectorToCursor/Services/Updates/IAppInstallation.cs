namespace VectorToCursor.Services.Updates;

/// <summary>
/// The installed copy of this app: its version and, when its installer supports it, the means to replace itself with a newer release.
/// </summary>
internal interface IAppInstallation
{
    bool CanInstallUpdates { get; }

    Version CurrentVersion { get; }

    /// <summary>The name of the release file that updates this copy, or <see langword="null"/> when <see cref="CanInstallUpdates"/> is false.</summary>
    string? UpdateAssetName { get; }

    /// <summary>Where the release file is saved while it downloads, or <see langword="null"/> when <see cref="CanInstallUpdates"/> is false.</summary>
    string? UpdateDownloadPath { get; }

    /// <summary>The version that <see cref="PrepareUpdateAsync"/> made ready to install, or <see langword="null"/>.</summary>
    Version? PreparedUpdateVersion { get; }

    /// <summary>Turns the downloaded <see cref="UpdateAssetName"/>, which must contain <paramref name="version"/>, into an update that is ready to install.</summary>
    Task PrepareUpdateAsync(string releaseFilePath, Version version, CancellationToken cancellationToken = default);

    /// <summary>Starts the installer, which waits for this process to exit before it replaces the app.</summary>
    void InstallPreparedUpdate(bool restart);
}

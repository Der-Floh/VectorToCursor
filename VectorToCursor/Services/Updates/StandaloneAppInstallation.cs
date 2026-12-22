namespace VectorToCursor.Services.Updates;

internal sealed class StandaloneAppInstallation : IAppInstallation
{
    private const string NotInstalledMessage = "This copy of the app wasn't installed by its setup, so it can't update itself.";

    public bool CanInstallUpdates => false;

    public Version CurrentVersion => AppInfo.Version;

    public string? UpdateAssetName => null;

    public string? UpdateDownloadPath => null;

    public Version? PreparedUpdateVersion => null;

    public Task PrepareUpdateAsync(string releaseFilePath, Version version, CancellationToken cancellationToken = default) => throw new NotSupportedException(NotInstalledMessage);

    public void InstallPreparedUpdate(bool restart) => throw new NotSupportedException(NotInstalledMessage);
}

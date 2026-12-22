using System.ComponentModel;
using Microsoft.Extensions.Logging;
using VectorToCursor.Services.Launching;
using VectorToCursor.Services.Lifetime;
using VectorToCursor.Services.Notifications;
using VectorToCursor.Services.Settings;

namespace VectorToCursor.Services.Updates;

internal sealed class UpdateService : IUpdateService
{
    private readonly IGithubService _githubService;
    private readonly IAppInstallation _installation;
    private readonly ISettingsService _settingsService;
    private readonly INotificationService _notificationService;
    private readonly ILauncherService _launcherService;
    private readonly IAppLifetimeService _lifetimeService;
    private readonly ILogger<UpdateService> _logger;
    private readonly SemaphoreSlim _checkGate = new(1, 1);
    private bool _restartAfterInstall;

    public UpdateService(IGithubService githubService, IAppInstallation installation, ISettingsService settingsService, INotificationService notificationService, ILauncherService launcherService, IAppLifetimeService lifetimeService, ILogger<UpdateService> logger)
    {
        _githubService = githubService;
        _installation = installation;
        _settingsService = settingsService;
        _notificationService = notificationService;
        _launcherService = launcherService;
        _lifetimeService = lifetimeService;
        _logger = logger;

        _lifetimeService.Exiting += OnAppExiting;
    }

    public bool IsSupported => OperatingSystem.IsWindows();

    public bool CanInstallUpdates => IsSupported && _installation.CanInstallUpdates;

    public async Task CheckForUpdateAsync(bool reportWhenUpToDate = false, CancellationToken cancellationToken = default)
    {
        if (!IsSupported)
            throw new PlatformNotSupportedException("Update checks are only available in the Windows app.");

        await _checkGate.WaitAsync(cancellationToken);
        try
        {
            await CheckAndPrepareUpdateAsync(reportWhenUpToDate, cancellationToken);
        }
        finally
        {
            _checkGate.Release();
        }
    }

    private async Task CheckAndPrepareUpdateAsync(bool reportWhenUpToDate, CancellationToken cancellationToken)
    {
        AppRelease release = await _githubService.GetLatestReleaseAsync(AppInfo.RepositoryOwner, AppInfo.RepositoryName, cancellationToken);
        if (release.Version <= _installation.CurrentVersion)
        {
            if (reportWhenUpToDate)
                _notificationService.ShowSuccess("You're up to date", $"This is the latest version of {AppInfo.Name}.");
            return;
        }
        if (release.Version == _installation.PreparedUpdateVersion)
        {
            ShowReadyToInstall(release.Version);
            return;
        }
        if (FindInstallableAsset(release) is not ReleaseAsset asset)
        {
            _notificationService.ShowPersistentSuccess("Update available", $"{AppInfo.Name} {release.Version} is available.", CreateViewReleaseAction());
            return;
        }

        await DownloadAndPrepareAsync(release.Version, asset, cancellationToken);
        ShowReadyToInstall(release.Version);
    }

    private ReleaseAsset? FindInstallableAsset(AppRelease release) =>
        _settingsService.Current.InstallUpdatesAutomatically && _installation.UpdateAssetName is string assetName
            ? release.Assets.FirstOrDefault(asset => asset.Sha256 is not null && string.Equals(asset.Name, assetName, StringComparison.OrdinalIgnoreCase))
            : null;

    private async Task DownloadAndPrepareAsync(Version version, ReleaseAsset asset, CancellationToken cancellationToken)
    {
        string downloadPath = _installation.UpdateDownloadPath ?? throw new InvalidOperationException("This copy of the app can't download updates.");
        try
        {
            await _githubService.DownloadAssetAsync(asset, downloadPath, cancellationToken);
            await _installation.PrepareUpdateAsync(downloadPath, version, cancellationToken);
            _logger.LogInformation("Update {Version} is ready to install", version);
        }
        catch (Exception exception) when (exception is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or TimeoutException)
        {
            throw new ActionableException("Couldn't download the update", $"{AppInfo.Name} {version} is available on GitHub. {exception.Message}", CreateViewReleaseAction());
        }
        finally
        {
            DeleteDownload(downloadPath);
        }
    }

    private void DeleteDownload(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Couldn't delete the update download {Path}", path);
        }
    }

    private void ShowReadyToInstall(Version version) =>
        _notificationService.ShowPersistentSuccess("Update ready", $"{AppInfo.Name} {version} will be installed when you close the app.", new NotificationAction("Restart now", RestartToInstall));

    private NotificationAction CreateViewReleaseAction() => new("View release", () => _ = _launcherService.OpenUrlAsync(AppInfo.LatestReleaseUrl));

    private void RestartToInstall()
    {
        _restartAfterInstall = true;
        _lifetimeService.Shutdown();
    }

    private void OnAppExiting(object? sender, EventArgs e)
    {
        if (_installation.PreparedUpdateVersion is not Version version)
            return;

        try
        {
            _installation.InstallPreparedUpdate(_restartAfterInstall);
            _logger.LogInformation("Installing update {Version} after exit, restart={Restart}", version, _restartAfterInstall);
        }
        catch (Exception exception) when (exception is IOException or Win32Exception or InvalidOperationException)
        {
            _logger.LogError(exception, "Couldn't start the installer for update {Version}; it installs on the next start instead", version);
        }
    }
}

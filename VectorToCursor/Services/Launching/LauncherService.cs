using Avalonia.Platform.Storage;
using VectorToCursor.Services.TopLevels;

namespace VectorToCursor.Services.Launching;

internal sealed class LauncherService(ITopLevelProvider topLevelProvider) : ILauncherService
{
    public async Task OpenUrlAsync(string url)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url);

        if (!await topLevelProvider.GetTopLevel().Launcher.LaunchUriAsync(new Uri(url)))
            throw new InvalidOperationException($"Could not open {url}.");
    }

    public async Task OpenFolderAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        if (!await topLevelProvider.GetTopLevel().Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path)))
            throw new InvalidOperationException($"Could not open {path}.");
    }
}

using VectorToCursor.Services.Launching;

namespace VectorToCursor.Tests.App;

internal sealed class FakeLauncherService : ILauncherService
{
    public List<string> OpenedFolders { get; } = [];

    public Task OpenUrlAsync(string url) => Task.CompletedTask;

    public Task OpenFolderAsync(string path)
    {
        OpenedFolders.Add(path);
        return Task.CompletedTask;
    }
}

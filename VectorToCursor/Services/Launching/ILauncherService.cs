namespace VectorToCursor.Services.Launching;

internal interface ILauncherService
{
    Task OpenUrlAsync(string url);

    Task OpenFolderAsync(string path);
}

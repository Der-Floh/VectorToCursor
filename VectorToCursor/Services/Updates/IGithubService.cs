namespace VectorToCursor.Services.Updates;

internal interface IGithubService
{
    Task<AppRelease> GetLatestReleaseAsync(string repositoryOwner, string repositoryName, CancellationToken cancellationToken = default);

    Task DownloadAssetAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default);
}

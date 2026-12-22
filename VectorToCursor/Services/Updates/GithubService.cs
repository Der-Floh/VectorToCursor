using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace VectorToCursor.Services.Updates;

internal sealed class GithubService(ILogger<GithubService> logger) : IGithubService
{
    private const string TagNameProperty = "tag_name";
    private const string AssetsProperty = "assets";
    private const string AssetNameProperty = "name";
    private const string AssetSizeProperty = "size";
    private const string AssetDigestProperty = "digest";
    private const string AssetDownloadUrlProperty = "browser_download_url";
    private const string Sha256DigestPrefix = "sha256:";
    private static readonly TimeSpan ApiTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan DownloadTimeout = TimeSpan.FromMinutes(10);
    private static readonly HttpClient Client = CreateClient();

    public async Task<AppRelease> GetLatestReleaseAsync(string repositoryOwner, string repositoryName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(repositoryOwner);
        ArgumentException.ThrowIfNullOrEmpty(repositoryName);

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ApiTimeout);
        try
        {
            using HttpResponseMessage response = await Client.GetAsync($"https://api.github.com/repos/{repositoryOwner}/{repositoryName}/releases/latest", timeout.Token);
            response.EnsureSuccessStatusCode();
            await using Stream content = await response.Content.ReadAsStreamAsync(timeout.Token);
            using JsonDocument document = await JsonDocument.ParseAsync(content, cancellationToken: timeout.Token);

            AppRelease release = ParseRelease(document.RootElement);
            logger.LogInformation("Latest release of {Owner}/{Repository}: version={Version}, files={FileCount}", repositoryOwner, repositoryName, release.Version, release.Assets.Count);
            return release;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"GitHub didn't answer within {ApiTimeout.TotalSeconds:0} seconds.");
        }
    }

    public async Task DownloadAssetAsync(ReleaseAsset asset, string destinationPath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(asset);
        ArgumentException.ThrowIfNullOrEmpty(destinationPath);

        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(DownloadTimeout);
        logger.LogInformation("Downloading {Asset}: bytes={Size}", asset.Name, asset.Size);
        try
        {
            using HttpResponseMessage response = await Client.GetAsync(asset.DownloadUri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            response.EnsureSuccessStatusCode();
            await using Stream download = await response.Content.ReadAsStreamAsync(timeout.Token);
            await using FileStream file = File.Create(destinationPath);
            await download.CopyToAsync(file, timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException($"The download of {asset.Name} didn't finish within {DownloadTimeout.TotalMinutes:0} minutes.");
        }

        await VerifyDownloadAsync(asset, destinationPath, cancellationToken);
    }

    private static HttpClient CreateClient()
    {
        HttpClient client = new() { Timeout = Timeout.InfiniteTimeSpan };
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(AppInfo.RepositoryName, AppInfo.Version.ToString()));
        return client;
    }

    private static AppRelease ParseRelease(JsonElement release)
    {
        string tag = GetRequiredString(release, TagNameProperty);
        if (!Version.TryParse(tag.TrimStart('v', 'V'), out Version? version))
            throw new InvalidDataException($"The latest release tag '{tag}' isn't a version number.");

        return new AppRelease(AppInfo.ToReleaseVersion(version), [.. release.GetProperty(AssetsProperty).EnumerateArray().Select(ParseAsset)]);
    }

    private static ReleaseAsset ParseAsset(JsonElement asset) => new(
        GetRequiredString(asset, AssetNameProperty),
        new Uri(GetRequiredString(asset, AssetDownloadUrlProperty)),
        asset.GetProperty(AssetSizeProperty).GetInt64(),
        GetSha256Digest(asset));

    private static string GetRequiredString(JsonElement element, string property) =>
        element.GetProperty(property).GetString() ?? throw new InvalidDataException($"GitHub's release information has no '{property}' value.");

    private static string? GetSha256Digest(JsonElement asset) =>
        asset.TryGetProperty(AssetDigestProperty, out JsonElement digest)
        && digest.ValueKind == JsonValueKind.String
        && digest.GetString() is string value
        && value.StartsWith(Sha256DigestPrefix, StringComparison.OrdinalIgnoreCase)
            ? value[Sha256DigestPrefix.Length..]
            : null;

    private static async Task VerifyDownloadAsync(ReleaseAsset asset, string path, CancellationToken cancellationToken)
    {
        long size = new FileInfo(path).Length;
        if (size != asset.Size)
            throw new InvalidDataException($"The download of {asset.Name} is incomplete: {size} of {asset.Size} bytes arrived.");
        if (asset.Sha256 is null)
            return;

        await using FileStream file = File.OpenRead(path);
        string hash = Convert.ToHexStringLower(await SHA256.HashDataAsync(file, cancellationToken));
        if (!string.Equals(hash, asset.Sha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException($"The download of {asset.Name} doesn't match the SHA-256 checksum GitHub lists for it.");
    }
}

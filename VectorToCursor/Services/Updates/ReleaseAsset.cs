namespace VectorToCursor.Services.Updates;

internal sealed record ReleaseAsset(string Name, Uri DownloadUri, long Size, string? Sha256);

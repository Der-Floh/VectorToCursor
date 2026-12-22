namespace VectorToCursor.Services.Updates;

internal sealed record AppRelease(Version Version, IReadOnlyList<ReleaseAsset> Assets);

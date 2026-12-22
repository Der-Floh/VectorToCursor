namespace VectorToCursor;

internal static class AppInfo
{
    public const string Name = "Vector To Cursor";
    public const string RepositoryOwner = "Der-Floh";
    public const string RepositoryName = "VectorToCursor";
    public const string RepositoryUrl = "https://github.com/Der-Floh/VectorToCursor";
    public const string LatestReleaseUrl = RepositoryUrl + "/releases/latest";

    public static Version Version { get; } = ToReleaseVersion(typeof(AppInfo).Assembly.GetName().Version ?? new Version(0, 0));

    public static Version ToReleaseVersion(Version version)
    {
        ArgumentNullException.ThrowIfNull(version);

        return new Version(version.Major, version.Minor, Math.Max(version.Build, 0));
    }
}

namespace VectorToCursor.Desktop.Installation;

/// <summary>
/// Edits a Windows PATH value, a list of folders separated by semicolons. Folders are compared the way Windows resolves
/// them: ignoring case, surrounding quotes, a trailing backslash and environment variables such as %LOCALAPPDATA%.
/// </summary>
internal static class PathEntries
{
    private const char Separator = ';';

    /// <returns><paramref name="path"/> without the entries that name <paramref name="folder"/>; every other entry stays as it is.</returns>
    public static string Remove(string path, string folder)
    {
        ArgumentNullException.ThrowIfNull(path);
        ArgumentException.ThrowIfNullOrWhiteSpace(folder);

        string target = Normalize(folder);
        return string.Join(Separator, path.Split(Separator).Where(entry => !string.Equals(Normalize(entry), target, StringComparison.OrdinalIgnoreCase)));
    }

    private static string Normalize(string entry) => Environment.ExpandEnvironmentVariables(entry.Trim().Trim('"')).TrimEnd('\\', '/');
}

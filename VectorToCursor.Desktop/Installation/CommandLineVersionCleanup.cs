using Velopack;

namespace VectorToCursor.Desktop.Installation;

/// <summary>Version 1 was a command-line tool whose setup added its folder to the user's PATH. This app has nothing to run from there.</summary>
internal static class CommandLineVersionCleanup
{
    public static VelopackApp RemoveCommandLineVersionFromPath(this VelopackApp app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!OperatingSystem.IsWindows())
            return app;

        RegistryUserPathStore store = new();
        // Setup replaces an older version without running its uninstall hook, which would have removed the entry.
        return app.OnAfterInstallFastCallback(_ => RemoveFolder(store, AppContext.BaseDirectory));
    }

    public static void RemoveFolder(IUserPathStore store, string folder)
    {
        ArgumentNullException.ThrowIfNull(store);

        string path = store.Read();
        string cleaned = PathEntries.Remove(path, folder);
        if (cleaned != path)
            store.Write(cleaned);
    }
}

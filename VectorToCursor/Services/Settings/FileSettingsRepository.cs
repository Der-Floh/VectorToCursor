using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace VectorToCursor.Services.Settings;

internal sealed class FileSettingsRepository(ILogger<FileSettingsRepository> logger) : ISettingsRepository
{
    private const string FileName = "settings.json";

    private static readonly string SettingsFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppInfo.Name);
    private static readonly string SettingsPath = Path.Combine(SettingsFolder, FileName);

    public AppSettings Load()
    {
        if (!File.Exists(SettingsPath))
            return new AppSettings();

        try
        {
            return AppSettingsSerializer.Deserialize(File.ReadAllText(SettingsPath));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            logger.LogWarning(exception, "Could not read settings from {Path}, using defaults", SettingsPath);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        try
        {
            Directory.CreateDirectory(SettingsFolder);
            File.WriteAllText(SettingsPath, AppSettingsSerializer.Serialize(settings));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            logger.LogWarning(exception, "Could not save settings to {Path}", SettingsPath);
        }
    }
}

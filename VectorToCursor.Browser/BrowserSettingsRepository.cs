using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using VectorToCursor.Services.Settings;

namespace VectorToCursor.Browser;

internal sealed partial class BrowserSettingsRepository(ILogger<BrowserSettingsRepository> logger) : ISettingsRepository
{
    private const string StorageModule = "settings-storage";
    private const string StorageKey = "vector-to-cursor.settings";

    public AppSettings Load()
    {
        try
        {
            string? json = GetItem(StorageKey);
            return string.IsNullOrWhiteSpace(json) ? new AppSettings() : AppSettingsSerializer.Deserialize(json);
        }
        catch (Exception exception) when (exception is JSException or JsonException)
        {
            logger.LogWarning(exception, "Could not read settings from local storage, using defaults");
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        try
        {
            SetItem(StorageKey, AppSettingsSerializer.Serialize(settings));
        }
        catch (JSException exception)
        {
            logger.LogWarning(exception, "Could not save settings to local storage");
        }
    }

    [JSImport("getItem", StorageModule)]
    private static partial string? GetItem(string key);

    [JSImport("setItem", StorageModule)]
    private static partial void SetItem(string key, string value);
}
